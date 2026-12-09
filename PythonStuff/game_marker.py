"""
game_marker.py - double-sided ArUco marker: game mode ("play"/"move") + rotation.

Usage:
    tracker = MarkerTracker()
    mode, marker = tracker.update(raw_frame)      # raw = UNMIRRORED BGR frame
    tracker.draw_debug(preview_image)             # optional overlay
"""
import math
import cv2


class MarkerTracker:
    def __init__(self,
                 dict_id=cv2.aruco.DICT_4X4_50,
                 play_id=0,                # marker ID printed on the "play" side
                 move_id=1,                # marker ID printed on the "move" side
                 confirm_frames=3,         # consecutive frames a new side must be seen before switching
                 angle_smoothing=0.5,      # 1.0 = no smoothing, lower = smoother
                 mirror_x=True):           # output coords in the mirrored space used by the colour pipeline
        self.play_id = play_id
        self.move_id = move_id
        self.confirm_frames = confirm_frames
        self.angle_smoothing = angle_smoothing
        self.mirror_x = mirror_x

        aruco_dict = cv2.aruco.getPredefinedDictionary(dict_id)
        if hasattr(cv2.aruco, "ArucoDetector"):          # OpenCV >= 4.7
            params = cv2.aruco.DetectorParameters()
            params.cornerRefinementMethod = cv2.aruco.CORNER_REFINE_SUBPIX
            detector = cv2.aruco.ArucoDetector(aruco_dict, params)
            self._detect = lambda gray: detector.detectMarkers(gray)
        else:                                            # older opencv-contrib
            params = cv2.aruco.DetectorParameters_create()
            self._detect = lambda gray: cv2.aruco.detectMarkers(gray, aruco_dict, parameters=params)

        self.mode = "none"                # "none" until a marker side has been confirmed
        self.marker = None                # latest marker payload (None if not visible)
        self._cand_mode, self._cand_count = None, 0
        self._sin, self._cos = 0.0, 1.0   # smoothed angle as a vector (no 359 -> 0 wrap problems)
        self._corners, self._ids = None, None

    # ------------------------------------------------------------------
    def update(self, raw):
        """Process one UNMIRRORED frame. Returns (mode, marker_payload_or_None)."""
        fh, fw = raw.shape[:2]
        found = self._find_marker(raw, fw, fh)

        if found is not None:
            seen = "play" if found["id"] == self.play_id else "move"
            if seen == self.mode:
                self._cand_mode, self._cand_count = None, 0
            else:
                if seen == self._cand_mode:
                    self._cand_count += 1
                else:
                    self._cand_mode, self._cand_count = seen, 1
                if self._cand_count >= self.confirm_frames:
                    self.mode = seen
                    self._cand_mode, self._cand_count = None, 0
                    self._sin, self._cos = 0.0, 1.0      # reset smoothing on mode change

        payload = None
        if found is not None:
            payload = {"id": found["id"],
                       "x": round(found["x"], 4),
                       "y": round(found["y"], 4)}
            if self.mode == "play" and found["id"] == self.play_id:
                a = math.radians(found["angle"])
                k = self.angle_smoothing
                self._sin = k * math.sin(a) + (1 - k) * self._sin
                self._cos = k * math.cos(a) + (1 - k) * self._cos
                payload["angle"] = round(math.degrees(math.atan2(self._sin, self._cos)) % 360, 1)

        self.marker = payload
        return self.mode, payload

    # ------------------------------------------------------------------
    def draw_debug(self, img):
        """Draw detected markers + mode/angle label onto img (in place)."""
        if self._ids is not None:
            cv2.aruco.drawDetectedMarkers(img, self._corners, self._ids)
        label = f"mode: {self.mode}"
        if self.marker and "angle" in self.marker:
            label += f"  angle: {self.marker['angle']:.0f}"
        cv2.putText(img, label, (10, 30), cv2.FONT_HERSHEY_SIMPLEX, 0.9, (0, 255, 0), 2)
        return img

    # ------------------------------------------------------------------
    def _find_marker(self, raw, fw, fh):
        gray = cv2.cvtColor(raw, cv2.COLOR_BGR2GRAY)
        corners, ids, _ = self._detect(gray)
        self._corners, self._ids = corners, ids
        if ids is None:
            return None

        best, best_area = None, 0
        for c, mid in zip(corners, ids.flatten()):
            if mid not in (self.play_id, self.move_id):
                continue
            pts = c.reshape(4, 2)                        # TL, TR, BR, BL in marker space
            area = cv2.contourArea(pts)
            if area > best_area:
                best, best_area = (int(mid), pts), area
        if best is None:
            return None

        mid, pts = best
        cx, cy = (float(v) for v in pts.mean(axis=0))

        # "Up" vector: bottom-edge midpoint -> top-edge midpoint (image coords, y down)
        ux, uy = ((pts[0] + pts[1]) / 2 - (pts[3] + pts[2]) / 2)
        vx = -ux if self.mirror_x else ux
        vy = -uy                                         # y up, like Unity
        angle = math.degrees(math.atan2(-vx, vy)) % 360  # 0 = upright, CCW positive

        x = 1.0 - cx / fw        # same as colour pipeline after the 180° flip
        y = cy / fh
        return {"id": mid, "x": x, "y": y, "angle": angle}


if __name__ == "__main__":
    # Standalone test: run just the marker detection on the default camera.
    cap = cv2.VideoCapture(0)
    tracker = MarkerTracker()
    while cap.isOpened():
        ok, frame = cap.read()
        if not ok:
            break
        mode, marker = tracker.update(frame)
        print(mode, marker)
        cv2.imshow("marker test", tracker.draw_debug(frame.copy()))
        if cv2.waitKey(1) & 0xFF == 27:
            break
    cap.release()
    cv2.destroyAllWindows()
