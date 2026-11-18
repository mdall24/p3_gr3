import os
os.environ["OPENCV_VIDEOIO_MSMF_ENABLE_HW_TRANSFORMS"] = "0"
import cv2, json, socket
import numpy

from game_marker import MarkerTracker
from plane_calibrator import PlaneCalibrator

sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
address = ('127.0.0.1', 5066)

cap = cv2.VideoCapture(0, cv2.CAP_DSHOW)
cap.set(cv2.CAP_PROP_FOURCC, cv2.VideoWriter_fourcc(*"MJPG"))  # needed for high res at good fps
cap.set(cv2.CAP_PROP_FRAME_WIDTH, 1280)
cap.set(cv2.CAP_PROP_FRAME_HEIGHT, 720)
cap.set(cv2.CAP_PROP_AUTO_EXPOSURE, 0)
cap.set(cv2.CAP_PROP_EXPOSURE, -5)

# Color boundaries in HSV
lower_red1 = (0, 140, 20)
lower_red2 = (10, 255, 255)
upper_red1 = (175, 140, 20)
upper_red2 = (180, 255, 255)

green = ([40, 90, 0], [65, 255, 255])
blue = ([100, 150, 0], [140, 255, 255])
orange = ([9, 150, 0], [26, 255, 255])
pink = ([140, 150, 50], [170, 255, 255])
purple = ([127, 50, 0], [153, 255, 255])

MIN_AREA = 300
MAX_MATCH_DIST = 0.08            # normalized; how far an object may move between frames
MAX_MISSED = 5                   # frames before a track is dropped

# Game-mode marker (all ArUco logic lives in game_marker.py)
marker_tracker = MarkerTracker(play_id=0, move_id=1, mirror_x=True)

calib = PlaneCalibrator(
    ref_markers={10: (40, 40), 11: (560, 40), 12: (560, 320), 13: (40, 320)},
    marker_size_mm=50,            # side of the black square, measure it after printing
    area_mm=(600, 360),           # play area width x height in mm
    recalibrate_every=2.0,        # seconds; None = calibrate once and keep it
)

tracks = {}                      # id -> {"color", "x", "y", "w", "h", "missed"}
next_id = 0
kernel = numpy.ones((11, 11), numpy.uint8)


def rng(c):
    return numpy.array(c[0], dtype="uint8"), numpy.array(c[1], dtype="uint8")


def update_tracks(detections):
    """Greedy nearest-neighbour matching, same colour only."""
    global next_id
    unmatched = list(range(len(detections)))
    for tid, t in tracks.items():
        best, best_d = None, MAX_MATCH_DIST
        for i in unmatched:
            d = detections[i]
            if d["color"] != t["color"]:
                continue
            dist = ((d["x"] - t["x"])**2 + (d["y"] - t["y"])**2) ** 0.5
            if dist < best_d:
                best, best_d = i, dist
        if best is not None:
            t.update(detections[best], missed=0)
            unmatched.remove(best)
        else:
            t["missed"] += 1
    for i in unmatched:
        tracks[next_id] = {**detections[i], "missed": 0}
        next_id += 1
    for tid in [k for k, t in tracks.items() if t["missed"] > MAX_MISSED]:
        del tracks[tid]


while cap.isOpened():
    ok, raw = cap.read()
    if not ok:
        break

    calib.update(raw)            # needs the UNWARPED frame
    raw = calib.warp(raw)        # unchanged until the first calibration succeeds

    # --- Marker / game mode (needs the raw, unmirrored frame) ---
    mode, marker = marker_tracker.update(raw)

    # --- Colour detection (mirrored frame) ---
    frame = cv2.flip(raw, 1)
    #frame = cv2.blur(frame, (5, 5))
    hsv = cv2.cvtColor(frame, cv2.COLOR_BGR2HSV)

    masks = {
        "purple":   cv2.inRange(hsv, *rng(purple)),
        #"blue":   cv2.inRange(hsv, *rng(blue)),
        #"green":  cv2.inRange(hsv, *rng(green)),
        #"orange": cv2.inRange(hsv, *rng(orange)),
        #"pink":   cv2.inRange(hsv, *rng(pink)),
        #"red":    cv2.inRange(hsv, lower_red1, lower_red2) | cv2.inRange(hsv, upper_red1, upper_red2),
    }

    fh, fw = frame.shape[:2]
    detections = []
    contour_canvas = numpy.zeros_like(frame)
    for name, mask in masks.items():
        #cleaned = cv2.morphologyEx(mask, cv2.MORPH_OPEN, (5,5))
        cleaned = cv2.morphologyEx(mask, cv2.MORPH_CLOSE, (22,22))
        cleaned = mask
        contours, _ = cv2.findContours(cleaned, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
        for c in contours:
            if cv2.contourArea(c) <= MIN_AREA:
                continue
            x, y, w, h = cv2.boundingRect(c)
            detections.append({
                "color": name,
                "x": (x + w / 2) / fw,
                "y": 1.0 - (y + h / 2) / fh,   # flip: Unity's Y goes up
                "w": w / fw,
                "h": h / fh,
            })
            cv2.drawContours(contour_canvas, [c], -1, (255, 0, 0), 2)

    update_tracks(detections)

    marker_out = {"mode": mode, "visible": marker is not None, **(marker or {})}

    payload = {
        "marker": marker_out,
        "objects": [
            {"id": tid, "color": t["color"],
             "x": round(t["x"], 4), "y": round(t["y"], 4),
             "w": round(t["w"], 4), "h": round(t["h"], 4)}
            for tid, t in tracks.items() if t["missed"] == 0
        ],
    }
    if calib.calibrated:         # don't send uncorrected coordinates before the first calibration
        sock.sendto(json.dumps(payload).encode(), address)

    # --- Debug windows ---
    combined_mask = masks["purple"]
    cv2.imshow("Smooth Map", contour_canvas)
    cv2.imshow("Masks", combined_mask)
    preview = marker_tracker.draw_debug(raw.copy())
    cv2.putText(preview, calib.status, (10, 60), cv2.FONT_HERSHEY_SIMPLEX, 0.7, (0, 255, 0), 2)
    cv2.imshow("preview", preview)
    key = cv2.waitKey(1) & 0xFF
    if key == 27:                # Esc quits
        break
    if key == ord('c'):          # force a fresh calibration
        calib.reset()

cap.release()
sock.close()
cv2.destroyAllWindows()