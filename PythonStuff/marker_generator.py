import cv2

d = cv2.aruco.getPredefinedDictionary(cv2.aruco.DICT_4X4_50)   # must match dict_id in PlaneCalibrator
for mid in (10, 11, 12, 13):
    img = cv2.aruco.generateImageMarker(d, mid, 600)            # OpenCV < 4.7: cv2.aruco.drawMarker(d, mid, 600)
    img = cv2.copyMakeBorder(img, 100, 100, 100, 100, cv2.BORDER_CONSTANT, value=255)  # white margin
    cv2.imwrite(f"ref_{mid}.png", img)