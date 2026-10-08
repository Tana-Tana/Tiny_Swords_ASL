"""Alphabet landmark normalization — copied verbatim from D:\\Do_An src/demo.py.
Must stay identical to training. (Words features live in words_v4/features.py.)"""
import numpy as np


def normalize_alphabet_hand(pts):
    """demo.py normalize_landmarks: wrist -> origin, scale by wrist-to-middle-MCP. (21,3) -> (21,3)."""
    pts = pts - pts[0]
    scale = np.linalg.norm(pts[9]) + 1e-6
    return pts / scale
