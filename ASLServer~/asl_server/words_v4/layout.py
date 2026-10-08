"""Copied from D:\\Do_An (commit 22ab122) words_v4/infer/realtime_words.py (_ROWS, to_layout).
Keep identical: MediaPipe Holistic result -> the 104-point layout in pixel coordinates."""
import numpy as np

from . import landmarks as L

_ROWS = {}
for _j, (_k, _i) in enumerate(L.LAYOUT):
    _ROWS.setdefault(_k, ([], []))[0].append(_j)
    _ROWS[_k][1].append(_i)


def to_layout(res, W, H):
    p = np.full((L.N, 3), np.nan, np.float32)
    for kind, lm in (("left_hand", res.left_hand_landmarks), ("right_hand", res.right_hand_landmarks),
                     ("pose", res.pose_landmarks), ("face", res.face_landmarks)):
        if lm is not None:
            dst, src = _ROWS[kind]
            p[dst] = [(lm.landmark[i].x, lm.landmark[i].y, lm.landmark[i].z) for i in src]
    p *= np.array([W, H, W], np.float32)
    hip_y = np.nan
    if res.pose_landmarks is not None:
        hip_y = (res.pose_landmarks.landmark[23].y + res.pose_landmarks.landmark[24].y) / 2 * H
    return p, hip_y
