"""Landmark normalization — copied verbatim from D:\\Do_An
(src/extract_word_landmarks.py and src/demo.py). Must stay identical to training."""
import numpy as np

POSE_COUNT = 33
HAND_COUNT = 21
POSE_DIM = POSE_COUNT * 3                       # 99
HAND_DIM = HAND_COUNT * 3                       # 63
FEATURE_SIZE = POSE_DIM + HAND_DIM + HAND_DIM   # 225
SEQUENCE_LENGTH = 30

_SHOULDER_L = 11
_SHOULDER_R = 12


def normalize_hand_landmarks(pts):
    """Wrist-relative + scale-normalized hand landmarks. (21,3) -> (63,) float32.
    Zeros if the hand was not detected (wrist ~ 0,0,0)."""
    if np.allclose(pts[0], 0.0, atol=1e-6):
        return np.zeros(HAND_DIM, dtype=np.float32)
    centered = pts - pts[0:1, :]                  # wrist -> origin
    ref = np.linalg.norm(centered[9]) + 1e-6      # wrist-to-middle-MCP
    return (centered / ref).astype(np.float32).flatten()


def normalize_pose_landmarks(pts):
    """Shoulder-centered + shoulder-width-scaled pose. (33,3) -> (99,) float32.
    Raw values if shoulders were not detected."""
    l_sh = pts[_SHOULDER_L]
    r_sh = pts[_SHOULDER_R]
    shoulder_dist = np.linalg.norm(l_sh - r_sh)
    if shoulder_dist < 1e-6:
        return pts.astype(np.float32).flatten()
    mid = (l_sh + r_sh) / 2.0
    return ((pts - mid) / shoulder_dist).astype(np.float32).flatten()


def normalize_alphabet_hand(pts):
    """demo.py normalize_landmarks: wrist -> origin, scale by wrist-to-middle-MCP. (21,3) -> (21,3)."""
    pts = pts - pts[0]
    scale = np.linalg.norm(pts[9]) + 1e-6
    return pts / scale


def build_word_frame(pose, left_hand, right_hand):
    """demo.py extract_frame_landmarks, from raw (zero-filled if missing) points. -> (225,) float32."""
    return np.concatenate([
        normalize_pose_landmarks(pose),
        normalize_hand_landmarks(left_hand),
        normalize_hand_landmarks(right_hand),
    ]).astype(np.float32)
