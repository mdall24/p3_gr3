import socket, json, math, time

sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
t = 0
while True:
    x = 0.5 + 0.3 * math.cos(t)
    y = 0.5 + 0.3 * math.sin(t)
    msg = {"objects": [{"id": 0, "color": "purple", "x": x, "y": y, "w": 0.1, "h": 0.1}]}
    sock.sendto(json.dumps(msg).encode(), ("127.0.0.1", 5066))
    t += 0.05
    time.sleep(1 / 30)