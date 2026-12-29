"""Copied from D:\\Do_An (commit 22ab122) words_v4/landmarks.py. Keep identical.

Layout landmark thống nhất (spec §6.1). Mọi chỗ khác chỉ import từ đây."""
import numpy as np

HAND = list(range(21))
POSE = [0, 11, 12, 13, 14, 15, 16]
LIPS = [61, 185, 40, 39, 37, 0, 267, 269, 270, 409, 291, 146, 91, 181, 84, 17, 314, 405, 321, 375,
        78, 191, 80, 81, 82, 13, 312, 311, 310, 415, 95, 88, 178, 87, 14, 317, 402, 318, 324, 308]
FACE_ANCHORS = [33, 133, 362, 263,               # khoé mắt
                70, 105, 107, 336, 334, 300,     # lông mày
                1, 152, 10,                      # mũi, cằm, trán
                234, 454]                        # gò má
FACE = LIPS + FACE_ANCHORS

# (khối, chỉ số MediaPipe) theo đúng thứ tự layout
LAYOUT = ([("left_hand", i) for i in HAND] + [("right_hand", i) for i in HAND] +
          [("pose", i) for i in POSE] + [("face", i) for i in FACE])
N = len(LAYOUT)


def _slice(start, n):
    return slice(start, start + n)


LH = _slice(0, 21)
RH = _slice(21, 21)
POSE_S = _slice(42, len(POSE))
LIPS_S = _slice(POSE_S.stop, len(LIPS))
ANCHORS_S = _slice(LIPS_S.stop, len(FACE_ANCHORS))
FACE_S = slice(LIPS_S.start, ANCHORS_S.stop)
assert ANCHORS_S.stop == N


def idx(kind: str, mp_index: int) -> int:
    return LAYOUT.index((kind, mp_index))


# Điểm neo cho §7
NOSE = idx("face", 1)
CHIN = idx("face", 152)
FOREHEAD = idx("face", 10)
MOUTH_UP = idx("face", 13)
MOUTH_DOWN = idx("face", 14)
L_SHOULDER = idx("pose", 11)
R_SHOULDER = idx("pose", 12)
L_WRIST_POSE = idx("pose", 15)
R_WRIST_POSE = idx("pose", 16)

# Cặp đối xứng trái/phải (FaceMesh + pose); điểm nằm trên trục giữa ánh xạ về chính nó
_FACE_MIRROR = {61: 291, 185: 409, 40: 270, 39: 269, 37: 267, 146: 375, 91: 321, 181: 405, 84: 314,
                78: 308, 191: 415, 80: 310, 81: 311, 82: 312, 95: 324, 88: 318, 178: 402, 87: 317,
                33: 263, 133: 362, 70: 300, 105: 334, 107: 336, 234: 454}
_FACE_MIRROR.update({v: k for k, v in list(_FACE_MIRROR.items())})
_POSE_MIRROR = {11: 12, 12: 11, 13: 14, 14: 13, 15: 16, 16: 15}
_HAND_SWAP = {"left_hand": "right_hand", "right_hand": "left_hand"}


def _mirror(kind, i):
    if kind in _HAND_SWAP:
        return _HAND_SWAP[kind], i
    if kind == "pose":
        return kind, _POSE_MIRROR.get(i, i)
    return kind, _FACE_MIRROR.get(i, i)


FLIP_PERM = np.array([LAYOUT.index(_mirror(k, i)) for k, i in LAYOUT])
assert sorted(FLIP_PERM) == list(range(N)) and (FLIP_PERM[FLIP_PERM] == np.arange(N)).all()

# Ánh xạ sang 543 điểm GISLR (face 468 | left_hand 21 | pose 33 | right_hand 21)
GISLR_OFFSET = {"face": 0, "left_hand": 468, "pose": 489, "right_hand": 522}
GISLR_TOTAL = 543
GISLR_IDX = np.array([GISLR_OFFSET[k] + i for k, i in LAYOUT])
