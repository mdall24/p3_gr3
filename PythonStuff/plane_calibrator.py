"""
plane_calibrator.py - top-down perspective correction using ArUco reference markers
lying flat on the table, with periodic recalibration.

Each reference marker contributes its 4 corners to a least-squares homography. Four
markers (one per corner of the play area) is the recommended setup; any number >= 3 works well.

The markers may be placed in ANY of the four 90-degree orientations: with auto_rotate=True
the calibrator works out each marker's orientation itself (using the marker centres as a
rough guide), so you don't have to place them perfectly upright.

Usage:
    calib = PlaneCalibrator(
        ref_markers={10: (40, 40), 11: (560, 40), 12: (560, 320), 13: (40, 320)},  # id -> centre, mm
        marker_size_mm=50,            # printed black-square side length
        area_mm=(600, 360),           # table area mapped to the output image
        recalibrate_every=2.0,        # seconds; None = calibrate once and keep it
    )
    ...
    calib.update(raw)                 # every frame, on the UNWARPED frame
    top_down = calib.warp(raw)        # unchanged until the first calibration succeeds

Table coordinates: origin at the top-left of the area, x right, y down (like an image).
"""
import time
import cv2
import numpy as np


class PlaneCalibrator:
    def __init__(self, ref_markers, marker_size_mm, area_mm,
                 out_width=1280, dict_id=cv2.aruco.DICT_4X4_50,
                 recalibrate_every=2.0,    # seconds between updates (None = only calibrate once)
                 min_markers=3,            # reference markers that must be visible to accept an update
                 smoothing=0.5,            # 1.0 = jump to each new fit, lower = blend gradually
                 max_reproj_px=8.0,       # reject a fit whose mean corner error (output px) exceeds this
                 auto_rotate=True):        # figure out each marker's 90-degree orientation automatically
        self.out_w = int(out_width)
        self.scale = self.out_w / float(area_mm[0])               # output px per mm
        self.out_h = int(round(area_mm[1] * self.scale))
        self.recalibrate_every = recalibrate_every
        self.min_markers = min(min_markers, len(ref_markers))
        self.smoothing = smoothing
        self.max_reproj_px = max_reproj_px
        self.auto_rotate = auto_rotate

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

        aruco_dict = cv2.aruco.getPredefinedDictionary(dict_id)
        if hasattr(cv2.aruco, "ArucoDetector"):                   # OpenCV >= 4.7
            params = cv2.aruco.DetectorParameters()
            params.cornerRefinementMethod = cv2.aruco.CORNER_REFINE_SUBPIX
            det = cv2.aruco.ArucoDetector(aruco_dict, params)
            self._detect = lambda g: det.detectMarkers(g)
        else:                                                     # older opencv-contrib
            params = cv2.aruco.DetectorParameters_create()
            self._detect = lambda g: cv2.aruco.detectMarkers(g, aruco_dict, parameters=params)

        self.H = None
        self._last_ok = 0.0
        self.markers_seen = 0          # reference markers seen in the last attempt
        self.last_error = None         # mean corner error (output px) of the last attempt

    # ------------------------------------------------------------------
    @property
    def calibrated(self):
        return self.H is not None

    @property
    def age(self):
        """Seconds since the last successful (re)calibration."""
        return time.monotonic() - self._last_ok if self.H is not None else float("inf")

    @property
    def status(self):
        if self.H is None:
            txt = f"calibrating... ({self.markers_seen}/{len(self.dst)} markers)"
            if self.last_error is not None and self.last_error > self.max_reproj_px:
                txt += f" fit error {self.last_error:.1f}px > limit {self.max_reproj_px:.1f}px"
            return txt
        return f"calibrated {self.age:.1f}s ago, err {self.last_error:.2f}px"

    def reset(self):
        self.H = None

    # ------------------------------------------------------------------
    def update(self, raw):
        """Call every frame with the UNWARPED frame. Recalibrates when due.
        If an update is due but the markers are hidden/unreliable, it keeps retrying every
        frame and keeps using the previous calibration meanwhile. Returns True if it updated."""
        due = (self.H is None or
               (self.recalibrate_every is not None and self.age >= self.recalibrate_every))
        if not due:
            return False

        H_new = self._compute(raw)
        if H_new is None:
            return False

        H_new = H_new / H_new[2, 2]
        if self.H is None or self.smoothing >= 1.0:
            self.H = H_new
        else:
            self.H = (1.0 - self.smoothing) * self.H + self.smoothing * H_new
        self._last_ok = time.monotonic()
        return True

    def warp(self, raw):
        """Return the top-down view of the table plane (or the raw frame if not calibrated)."""
        if self.H is None:
            return raw
        return cv2.warpPerspective(raw, self.H, (self.out_w, self.out_h))

    def to_table(self, points):
        """Map Nx2 raw-image pixel points to output-image pixels (if you'd rather transform
        detections than warp the whole frame)."""
        pts = np.asarray(points, np.float32).reshape(-1, 1, 2)
        return cv2.perspectiveTransform(pts, self.H).reshape(-1, 2)

    # ------------------------------------------------------------------
    def _compute(self, raw):
        gray = cv2.cvtColor(raw, cv2.COLOR_BGR2GRAY)
        corners, ids, _ = self._detect(gray)

        found = {}
        if ids is not None:
            found = {int(i): c.reshape(4, 2) for c, i in zip(corners, ids.flatten())
                     if int(i) in self.dst}
        self.markers_seen = len(found)
        if len(found) < self.min_markers:
            return None

        order = list(found.keys())
        dst_corners = self._match_orientations(found, order) if self.auto_rotate \
            else {m: self.dst[m] for m in order}

        src = np.concatenate([found[m] for m in order]).astype(np.float32)
        dst = np.concatenate([dst_corners[m] for m in order]).astype(np.float32)
        H, _ = cv2.findHomography(src, dst, 0)                   # least squares over all corners
        if H is None:
            return None

        # Sanity check: how well does this fit its own marker corners?
        proj = cv2.perspectiveTransform(src.reshape(-1, 1, 2), H).reshape(-1, 2)
        err = float(np.linalg.norm(proj - dst, axis=1).mean())
        self.last_error = err
        if err > self.max_reproj_px:
            return None
        return H

    def _match_orientations(self, found, order):
        """For each marker, pick the cyclic shift of its target corners that best matches where
        the marker's detected corners land under a rough centres-only mapping."""
        default = {m: self.dst[m] for m in order}
        img_c = np.array([found[m].mean(axis=0) for m in order], np.float32)
        tab_c = np.array([self.centres[m] for m in order], np.float32)

        if len(order) >= 4:
            M, _ = cv2.findHomography(img_c, tab_c, 0)
        elif len(order) == 3:
            M = np.vstack([cv2.getAffineTransform(img_c, tab_c), [0.0, 0.0, 1.0]])
        else:
            return default
        if M is None:
            return default

        out = {}
        for m in order:
            proj = cv2.perspectiveTransform(
                found[m].reshape(-1, 1, 2).astype(np.float32), M).reshape(-1, 2)
            best = min(range(4),
                       key=lambda k: np.linalg.norm(np.roll(self.dst[m], k, axis=0) - proj))
            out[m] = np.roll(self.dst[m], best, axis=0)
        return out