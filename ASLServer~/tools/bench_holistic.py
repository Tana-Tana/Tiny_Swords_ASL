"""Holistic speed on this machine, with a person in front of the webcam (Unity must not be using it).

    python tools/bench_holistic.py

Phases (each ~8 s): A = normal, B = 640x360 input, C = Windows power throttling (EcoQoS) disabled.
Prints the median ms per Holistic call for each phase.
"""
import ctypes
import time

import cv2
import mediapipe as mp
import numpy as np

HOLISTIC = {"model_complexity": 1, "refine_face_landmarks": False, "static_image_mode": False}


def disable_power_throttling():
    class STATE(ctypes.Structure):
        _fields_ = [("Version", ctypes.c_ulong), ("ControlMask", ctypes.c_ulong), ("StateMask", ctypes.c_ulong)]
    PROCESS_POWER_THROTTLING_EXECUTION_SPEED = 0x1
    state = STATE(1, PROCESS_POWER_THROTTLING_EXECUTION_SPEED, 0)
    k32 = ctypes.windll.kernel32
    k32.GetCurrentProcess.restype = ctypes.c_void_p
    ok = k32.SetProcessInformation(ctypes.c_void_p(k32.GetCurrentProcess()), 4,  # ProcessPowerThrottling
                                   ctypes.byref(state), ctypes.sizeof(state))
    return bool(ok)


def run(cap, hol, seconds, size=None):
    times, detected = [], 0
    end = time.time() + seconds
    while time.time() < end:
        ok, img = cap.read()
        if not ok:
            break
        if size:
            img = cv2.resize(img, size)
        rgb = cv2.cvtColor(img, cv2.COLOR_BGR2RGB)
        t = time.perf_counter()
        res = hol.process(rgb)
        times.append((time.perf_counter() - t) * 1000)
        detected += res.pose_landmarks is not None
    return np.median(times[5:]), len(times), detected


cap = cv2.VideoCapture(0, cv2.CAP_DSHOW)
cap.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
cap.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
print("camera", cap.get(cv2.CAP_PROP_FRAME_WIDTH), "x", cap.get(cv2.CAP_PROP_FRAME_HEIGHT), flush=True)
with mp.solutions.holistic.Holistic(**HOLISTIC) as hol:
    run(cap, hol, 2)  # warm-up
    for name, size, throttle_off in (("A 640x480", None, False), ("B 640x360", (640, 360), False),
                                     ("C 640x480 no-throttle", None, True)):
        if throttle_off:
            print("power throttling disabled:", disable_power_throttling(), flush=True)
        ms, n, det = run(cap, hol, 8, size)
        print(f"{name}: {ms:.1f} ms/frame median ({n} frames, person detected in {det})", flush=True)
cap.release()
