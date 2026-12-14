"""
plane_calibrator.py - top-down perspective correction using ArUco reference markers
lying flat on the table, with periodic recalibration.

Each reference marker contributes its 4 corners to a least-squares homography. Four
markers (one per corner of the play area) is the recommended setup; 3 is the minimum.

The markers may be placed in ANY of the four 90-degree orientations: with auto_rotate=True
the calibrator works out each marker's orientation itself (rough guess from the marker
centres, then refined with the corner-based fit), so you don't have to place them upright.

Usage:
    calib = PlaneCalibrator(
        ref_markers={10: (40, 40), 11: (560, 40), 12: (560, 320), 13: (40, 320)},  # id -> centre, mm
        marker_size_mm=50,            # side of the printed BLACK square (measure it after printing!)
        area_mm=(600, 360),           # table area mapped to the output image
        recalibrate_every=2.0,        # seconds; None = calibrate once and keep it
        camera_matrix=K, dist_coeffs=D,   # optional but recommended for wide-angle lenses
    )
    ...
    calib.update(raw)                 # every frame, on the UNWARPED frame
    top_down = calib.warp(raw)        # raw frame until the first calibration succeeds
    xy_mm = calib.to_mm(points_px)    # raw pixel points -> table millimetres

Table coordinates: origin at the top-left of the area, x right, y down (like an image).
Output-image pixels = mm * calib.scale.

Notes on the camera model: a homography is only valid for a plane seen by a pinhole
camera. If the lens has noticeable distortion, pass camera_matrix / dist_coeffs; the frame
is then undistorted internally (update(), warp() and to_table() all expect RAW frames /
RAW pixel coordinates). Also remember that only things lying ON the table plane map
correctly - the top of a tall piece is displaced by parallax.
"""
import time
import cv2
import numpy as np


class PlaneCalibrator:
    AMBIGUITY = 0.5     # best/second-best orientation score must be below this to be trusted

    def __init__(self, ref_markers, marker_size_mm, area_mm,
                 out_width=1280, dict_id=None,
                 recalibrate_every=None,   # seconds between updates (None = only calibrate once)
                 min_markers=4,            # reference markers needed to accept an update (>= 3)
                 smoothing=0.5,            # weight of each NEW fit: 1.0 = jump, lower = blend slowly
                 max_reproj_px=40.0,       # reject a fit whose mean corner error (output px) exceeds this
                 auto_rotate=True,         # figure out each marker's 90-degree orientation
                 camera_matrix=None,       # optional 3x3 intrinsics -> lens undistortion
                 dist_coeffs=None,         # optional distortion coefficients
                 min_spread=0.25,          # used markers must span >= this fraction of the full layout
                 snap_px=20.0,             # if the new fit moved more than this (raw px), don't blend
                 retry_interval=0.0,       # min seconds between attempts while markers are unusable
                 stale_after=None):        # seconds after which the calibration is flagged stale
        if not hasattr(cv2, "aruco"):
            raise ImportError("cv2.aruco not found: install opencv-contrib-python "
                              "(or opencv-python >= 4.7)")
        if ref_markers is None or len(ref_markers) < 3:
            raise ValueError("at least 3 reference markers are required (4 recommended)")
        if marker_size_mm <= 0 or area_mm[0] <= 0 or area_mm[1] <= 0 or out_width <= 0:
            raise ValueError("marker_size_mm, area_mm and out_width must be positive")
        if not 0.0 < smoothing <= 1.0:
            raise ValueError("smoothing must be in (0, 1]")
        if dict_id is None:
            dict_id = cv2.aruco.DICT_4X4_50

        self.out_w = int(out_width)
        self.scale = self.out_w / float(area_mm[0])               # output px per mm
        self.out_h = int(round(area_mm[1] * self.scale))
        self.recalibrate_every = recalibrate_every
        self.min_markers = max(3, min(int(min_markers), len(ref_markers)))
        self.smoothing = smoothing
        self.max_reproj_px = max_reproj_px
        self.auto_rotate = auto_rotate
        self.min_spread = min_spread
        self.snap_px = snap_px
        self.retry_interval = retry_interval
        self.stale_after = stale_after

        # Lens model (optional)
        self.K = None if camera_matrix is None else np.asarray(camera_matrix, np.float64)
        self.dist = None if dist_coeffs is None else np.asarray(dist_coeffs, np.float64)
        self._maps = None
        self._maps_size = None

        # Destination (output-image) corners and centre of every reference marker.
        # Corner order: TL, TR, BR, BL for an upright marker.
        h = marker_size_mm / 2.0
        self.dst = {}
        self.centres = {}
        for mid, (cx, cy) in ref_markers.items():
            corners = np.array([[cx - h, cy - h], [cx + h, cy - h],
                                [cx + h, cy + h], [cx - h, cy + h]], np.float32)
            self.dst[int(mid)] = corners * self.scale
            self.centres[int(mid)] = np.array([cx, cy], np.float32) * self.scale
        self._all_dst = np.concatenate([self.dst[m] for m in sorted(self.dst)]).astype(np.float32)

        self.ref_hull_area = self._hull_area(list(self.dst))
        if self.ref_hull_area < 1e-6 * self.out_w * self.out_h:
            raise ValueError("reference markers are collinear / too close together; "
                             "spread them around the play area")

        aruco_dict = cv2.aruco.getPredefinedDictionary(dict_id)
        n_ids = len(getattr(aruco_dict, "bytesList", []))
        if n_ids and max(self.dst) >= n_ids:
            raise ValueError(f"marker id {max(self.dst)} is not in this dictionary (0..{n_ids - 1})")
        if hasattr(cv2.aruco, "ArucoDetector"):                   # OpenCV >= 4.7
            params = cv2.aruco.DetectorParameters()
            params.cornerRefinementMethod = cv2.aruco.CORNER_REFINE_SUBPIX
            det = cv2.aruco.ArucoDetector(aruco_dict, params)
            self._detect = det.detectMarkers
        else:                                                     # older opencv-contrib
            params = cv2.aruco.DetectorParameters_create()
            params.cornerRefinementMethod = cv2.aruco.CORNER_REFINE_SUBPIX
            self._detect = lambda g: cv2.aruco.detectMarkers(g, aruco_dict, parameters=params)

        self.H = None
        self._now = 0.0
        self._last_ok = 0.0
        self._last_try = float("-inf")
        self.markers_seen = 0          # reference markers detected in the last attempt
        self.markers_used = 0          # ... and actually used in the accepted fit
        self.duplicates = []           # reference ids seen more than once in the last attempt
        self.last_error = None         # mean corner error (output px) of the last attempt
        self.cal_error = None          # mean corner error (output px) of the ACTIVE calibration

    # ------------------------------------------------------------------
    @property
    def calibrated(self):
        return self.H is not None

    @property
    def age(self):
        """Seconds since the last successful (re)calibration (as of the last update() call)."""
        return self._now - self._last_ok if self.H is not None else float("inf")

    @property
    def stale(self):
        return (self.H is not None and self.stale_after is not None
                and self.age > self.stale_after)

    @property
    def error_mm(self):
        """Mean corner error of the active calibration, in millimetres."""
        return None if self.cal_error is None else self.cal_error / self.scale

    @property
    def status(self):
        extra = f" duplicate ids {self.duplicates}" if self.duplicates else ""
        if self.H is None:
            txt = f"calibrating... ({self.markers_seen}/{len(self.dst)} markers seen)"
            if self.last_error is not None and np.isfinite(self.last_error) \
                    and self.last_error > self.max_reproj_px:
                txt += f", fit error {self.last_error:.1f}px > limit {self.max_reproj_px:.1f}px"
            return txt + extra
        txt = (f"calibrated {self.age:.1f}s ago, {self.markers_used} markers, "
               f"err {self.cal_error:.2f}px ({self.error_mm:.2f}mm)")
        if self.stale:
            txt += " [STALE]"
        return txt + extra

    def reset(self):
        self.H = None
        self.cal_error = None
        self.last_error = None
        self._last_try = float("-inf")

    # ------------------------------------------------------------------
    def undistort(self, raw):
        """Remove lens distortion (no-op without camera_matrix). Maps are cached per frame size."""
        if self.K is None:
            return raw
        h, w = raw.shape[:2]
        if self._maps is None or self._maps_size != (w, h):
            self._maps = cv2.initUndistortRectifyMap(self.K, self.dist, None, self.K,
                                                     (w, h), cv2.CV_16SC2)
            self._maps_size = (w, h)
        return cv2.remap(raw, self._maps[0], self._maps[1], cv2.INTER_LINEAR)

    def update(self, raw, timestamp=None):
        """Call every frame with the RAW frame. Recalibrates when due.
        If an update is due but the markers are hidden/unreliable, it keeps retrying (at most
        every `retry_interval` s) and keeps using the previous calibration meanwhile.
        `timestamp` (seconds) can be given for video files / replay; default = wall clock.
        Returns True if the calibration was updated."""
        now = time.monotonic() if timestamp is None else float(timestamp)
        self._now = now
        due = (self.H is None or
               (self.recalibrate_every is not None and now - self._last_ok >= self.recalibrate_every))
        if not due or now - self._last_try < self.retry_interval:
            return False
        self._last_try = now

        H_new = self._compute(self.undistort(raw))
        if H_new is None:
            return False

        if self.H is None or self.smoothing >= 1.0:
            self.H = H_new
        else:
            self.H = self._blend(self.H, H_new)
        self.cal_error = self.last_error
        self._last_ok = now
        return True

    def warp(self, raw):
        """Return the top-down view of the table plane (or the raw frame if not calibrated)."""
        if self.H is None:
            return raw
        return cv2.warpPerspective(self.undistort(raw), self.H, (self.out_w, self.out_h))

    def to_table(self, points):
        """Map Nx2 RAW-image pixel points to output-image pixels."""
        if self.H is None:
            raise RuntimeError("PlaneCalibrator is not calibrated yet (check .calibrated)")
        pts = np.asarray(points, np.float32).reshape(-1, 1, 2)
        if len(pts) == 0:
            return np.empty((0, 2), np.float32)
        if self.K is not None:
            pts = cv2.undistortPoints(pts, self.K, self.dist, P=self.K)
        return cv2.perspectiveTransform(pts, self.H).reshape(-1, 2)

    def to_mm(self, points):
        """Map Nx2 RAW-image pixel points to table millimetres."""
        return self.to_table(points) / self.scale

    # ------------------------------------------------------------------
    @staticmethod
    def _to_gray(img):
        if img.ndim == 2:
            return img
        return cv2.cvtColor(img, cv2.COLOR_BGRA2GRAY if img.shape[2] == 4 else cv2.COLOR_BGR2GRAY)

    def _hull_area(self, ids):
        pts = np.array([self.centres[m] for m in ids], np.float32)
        return float(cv2.contourArea(cv2.convexHull(pts)))

    def _spread_ok(self, ids):
        """The markers used must surround a decent part of the layout, otherwise the plane is
        extrapolated far beyond them (and 3 collinear markers are degenerate)."""
        return len(ids) >= 3 and self._hull_area(ids) >= self.min_spread * self.ref_hull_area

    @staticmethod
    def _valid_H(H):
        return (H is not None and np.isfinite(H).all() and abs(H[2, 2]) > 1e-12
                and np.linalg.cond(H) < 1e9)

    def _detect_refs(self, gray):
        """Detected reference markers {id: 4x2 corners}. A reference id that appears twice
        (stray marker / reflection / game piece reusing the id) is ambiguous and is dropped."""
        corners, ids, _ = self._detect(gray)
        found, dup = {}, set()
        if ids is not None:
            for c, i in zip(corners, ids.flatten()):
                i = int(i)
                if i not in self.dst:
                    continue
                if i in found:
                    dup.add(i)
                else:
                    found[i] = c.reshape(4, 2).astype(np.float32)
        for i in dup:
            found.pop(i, None)
        self.duplicates = sorted(dup)
        return found

    def _fit(self, found, dst_c, ids):
        """Least-squares homography over all corners of `ids`. Returns (H, mean error px)."""
        src = np.concatenate([found[m] for m in ids]).astype(np.float32)
        dst = np.concatenate([dst_c[m] for m in ids]).astype(np.float32)
        H, _ = cv2.findHomography(src, dst, 0)
        if not self._valid_H(H):
            return None, float("inf")
        H = H / H[2, 2]
        proj = cv2.perspectiveTransform(src.reshape(-1, 1, 2), H).reshape(-1, 2)
        return H, float(np.linalg.norm(proj - dst, axis=1).mean())

    def _shift(self, mid, corners, M):
        """Best cyclic shift of marker `mid`'s target corners given a mapping M (image ->
        output px), and how clear-cut that choice is (best/second-best distance; small = clear)."""
        proj = cv2.perspectiveTransform(corners.reshape(-1, 1, 2), M).reshape(-1, 2)
        d = [np.linalg.norm(np.roll(self.dst[mid], k, axis=0) - proj) for k in range(4)]
        order = np.argsort(d)
        return int(order[0]), d[order[0]] / (d[order[1]] + 1e-9)

    def _rough_map(self, found, ids):
        """Centres-only mapping, used just to guess marker orientations."""
        if not self._spread_ok(ids):
            return None
        img_c = np.array([found[m].mean(axis=0) for m in ids], np.float32)
        tab_c = np.array([self.centres[m] for m in ids], np.float32)
        if len(ids) == 3:
            M = np.vstack([cv2.getAffineTransform(img_c, tab_c), [0.0, 0.0, 1.0]])
        else:
            M, _ = cv2.findHomography(img_c, tab_c, 0)
        return M if self._valid_H(M) else None

    def _orient_all(self, found, ids, M):
        out = {}
        for m in ids:
            k, ratio = self._shift(m, found[m], M)
            if ratio <= self.AMBIGUITY:                   # skip markers whose orientation is unclear
                out[m] = np.roll(self.dst[m], k, axis=0)
        return out

    def _assign_orientations(self, found, ids):
        """{id: target corners rolled to match the detected corner order}. Markers whose
        orientation can't be determined unambiguously are left out."""
        if not self.auto_rotate:
            return {m: self.dst[m] for m in ids}
        M = self._rough_map(found, ids)
        if M is None:
            return {}
        out = self._orient_all(found, ids, M)
        # Refine: re-decide each orientation with the (much more accurate) corner-based fit.
        for _ in range(3):
            use = [m for m in ids if m in out]
            if len(use) < 3:
                break
            H, _ = self._fit(found, out, use)
            if H is None:
                break
            new = self._orient_all(found, ids, H)
            if set(new) == set(out) and all(np.array_equal(new[m], out[m]) for m in new):
                break
            out = new
        return out

    def _compute(self, frame):
        found = self._detect_refs(self._to_gray(frame))
        self.markers_seen = len(found)
        if len(found) < self.min_markers:
            return None

        ids = sorted(found)
        dst_c = self._assign_orientations(found, ids)
        ids = [m for m in ids if m in dst_c]
        if len(ids) < self.min_markers or not self._spread_ok(ids):
            return None

        while True:
            H, err = self._fit(found, dst_c, ids)
            self.last_error = err
            if H is not None and err <= self.max_reproj_px:
                self.markers_used = len(ids)
                return H
            # Poor fit: probably one marker is occluded/misread/misplaced. Try leaving each out
            # and carry on with the best subset, as long as enough markers remain.
            if len(ids) <= self.min_markers:
                return None
            best = None
            for m in ids:
                sub = [k for k in ids if k != m]
                if not self._spread_ok(sub):
                    continue
                Hs, es = self._fit(found, dst_c, sub)
                if Hs is not None and (best is None or es < best[0]):
                    best = (es, sub)
            if best is None:
                return None
            ids = best[1]

    def _blend(self, H_old, H_new):
        """Blend two calibrations geometrically: interpolate where the reference corners are
        in the RAW image under each one, then refit. (Averaging matrix entries is not
        meaningful.) A large jump - camera bumped/moved - is accepted immediately."""
        try:
            p_old = cv2.perspectiveTransform(self._all_dst.reshape(-1, 1, 2),
                                             np.linalg.inv(H_old)).reshape(-1, 2)
            p_new = cv2.perspectiveTransform(self._all_dst.reshape(-1, 1, 2),
                                             np.linalg.inv(H_new)).reshape(-1, 2)
        except np.linalg.LinAlgError:
            return H_new
        if not np.isfinite(p_old).all() or \
                np.linalg.norm(p_new - p_old, axis=1).max() > self.snap_px:
            return H_new
        p = ((1.0 - self.smoothing) * p_old + self.smoothing * p_new).astype(np.float32)
        H, _ = cv2.findHomography(p, self._all_dst, 0)
        return H / H[2, 2] if self._valid_H(H) else H_new