"""Manual check: python tools/smoke_client.py ws://127.0.0.1:8765"""
import json
import sys

import cv2
import numpy as np
from websockets.sync.client import connect

url = sys.argv[1] if len(sys.argv) > 1 else "ws://127.0.0.1:8765"
with connect(url, open_timeout=30) as ws:
    hello = json.loads(ws.recv(timeout=10))
    print("hello:", hello["protocol"], len(hello["labels"]["alphabet"]), len(hello["labels"]["words"]))
    _, jpeg = cv2.imencode(".jpg", np.zeros((480, 640, 3), dtype=np.uint8))
    ws.send(jpeg.tobytes())
    print("result:", json.loads(ws.recv(timeout=30)))
