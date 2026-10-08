import cv2, json, socket, time
import mediapipe as mp
from mediapipe.tasks import python as mp_python
from mediapipe.tasks.python import vision
import os
import numpy
import asyncio

MODEL_PATH = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'gesture_recognizer.task')

sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
address = ('127.0.0.1', 5066)

cap = cv2.VideoCapture(0)
t0 = time.time()
last_print_time = time.time()

# Color boundaries in HSV
lower_red1 = (0, 140, 20)
lower_red2 = (10, 255, 255)
upper_red1 = (175, 140, 20)
upper_red2 = (180, 255, 255)

green = ([40, 90, 0], [65, 255, 255])
blue = ([100, 150, 0], [140, 255, 255])
orange = ([9, 150, 0], [26, 255, 255])
pink = ([140, 150, 50], [170, 255, 255])

OBJ_ADDRESS = address            # same port as gestures, or use a second socket/port
MIN_AREA = 300
MAX_MATCH_DIST = 0.08            # normalized; how far an object may move between frames
MAX_MISSED = 5                   # frames before a track is dropped

tracks = {}                      # id -> {"color", "x", "y", "w", "h", "missed"}
next_id = 0
kernel = numpy.ones((11, 11), numpy.uint8)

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

options = vision.GestureRecognizerOptions(
    base_options=mp_python.BaseOptions(model_asset_path=MODEL_PATH),
    running_mode=vision.RunningMode.VIDEO,
    num_hands=2,
)
recognizer = vision.GestureRecognizer.create_from_options(options)

MIN_SCORE = 0.6
STABLE_FRAMES = 3          # must see the same gesture this many frames in a row
last_sent = {}             # hand -> gesture last sent
candidate = {}             # hand -> (gesture, count)


while cap.isOpened():
    ok, frame = cap.read()
    if not ok:
        break
    frame = cv2.flip(frame, 1)
    rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
    hsv = cv2.cvtColor(frame, cv2.COLOR_BGR2HSV)
    mp_image = mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb)
    result = recognizer.recognize_for_video(mp_image, int((time.time() - t0) * 1000))

    current = {"Left": "None", "Right": "None"}
    for handed, gestures in zip(result.handedness, result.gestures):
        top = gestures[0]
        if top.score >= MIN_SCORE:
            current[handed[0].category_name] = top.category_name

    for hand, gesture in current.items():
        prev, count = candidate.get(hand, (None, 0))
        count = count + 1 if gesture == prev else 1
        candidate[hand] = (gesture, count)

        # Only send when the gesture is stable and different from the last one sent
        if count >= STABLE_FRAMES and last_sent.get(hand) != gesture:
            last_sent[hand] = gesture
            sock.sendto(json.dumps({"hand": hand, "gesture": gesture}).encode(), address)
    
       # --- Colour masks ---
    def rng(c): return numpy.array(c[0], dtype="uint8"), numpy.array(c[1], dtype="uint8")
    masks = {
        "blue":   cv2.inRange(hsv, *rng(blue)),
        "green":  cv2.inRange(hsv, *rng(green)),
        "orange": cv2.inRange(hsv, *rng(orange)),
        "pink":   cv2.inRange(hsv, *rng(pink)),
        #"red":    cv2.inRange(hsv, lower_red1, lower_red2) | cv2.inRange(hsv, upper_red1, upper_red2),
    }

    fh, fw = frame.shape[:2]
    detections = []
    contour_canvas = numpy.zeros_like(frame)
    for name, mask in masks.items():
        cleaned = cv2.morphologyEx(mask, cv2.MORPH_CLOSE, kernel)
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

    payload = {"objects": [
        {"id": tid, "color": t["color"],
         "x": round(t["x"], 4), "y": round(t["y"], 4),
         "w": round(t["w"], 4), "h": round(t["h"], 4)}
        for tid, t in tracks.items() if t["missed"] == 0
    ]}
    sock.sendto(json.dumps(payload).encode(), address)

    combined_mask = masks["blue"] | masks["green"] | masks["orange"] | masks["pink"]
    cv2.imshow("Smooth Map", contour_canvas)
    cv2.imshow("Masks", combined_mask)

    cv2.imshow("preview", frame)
    if cv2.waitKey(1) & 0xFF == 27:
        break

cap.release()
sock.close()