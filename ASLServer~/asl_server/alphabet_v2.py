"""Copied from Game_ASL (commit 2afd073+) alphabet_v2/features.py. Keep identical.

Đặc trưng hình học bàn tay cho model chữ cái v2 (chỉ numpy — chép nguyên sang server game).

Đầu vào (N, 21, 3): landmark MediaPipe Hands của khung đã lật selfie (như server), qua game_points() (tay 'Left'
lật x = 1 - x, đổi về pixel). Chỉ tỉ lệ giữa các trục quan trọng — mọi thứ được chia cho cỡ lòng bàn tay.
Đầu ra (N, F) float32:
  P  63  toạ độ trừ cổ tay, chia |cổ tay→MCP giữa| (giữ hướng tay trong ảnh: tách H/U, G/Q, K/P)
  C  63  toạ độ trong HỆ BÀN TAY (gốc cổ tay; trục x: MCP trỏ→MCP út, y: cổ tay→MCP giữa, z: pháp tuyến lòng tay)
         → không phụ thuộc tay xoay; đầu ngón cái nằm giữa trỏ–giữa (T) hay cạnh ngón trỏ (A) hiện rõ ở đây
  D 120  khoảng cách 3D giữa 16 khớp chính (đầu ngón, PIP, MCP, cổ tay) / cỡ lòng bàn tay
         → ngón trỏ chạm ngón cái (F) vs duỗi (B, W)
  A  15  cos góc gập tại 3 khớp mỗi ngón
  O   6  pháp tuyến lòng bàn tay và hướng cổ tay→MCP giữa trong hệ camera
"""
import numpy as np

KEY = [0, 2, 3, 4, 5, 6, 8, 9, 10, 12, 13, 14, 16, 17, 18, 20]
_I, _J = np.triu_indices(len(KEY), 1)
FINGERS = [[1, 2, 3, 4], [5, 6, 7, 8], [9, 10, 11, 12], [13, 14, 15, 16], [17, 18, 19, 20]]
F = 63 + 63 + len(_I) + 15 + 6


def _unit(v):
    return v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-6)


def features(pts):
    p = np.asarray(pts, np.float32)
    if p.ndim == 2:
        p = p[None]
    p = p - p[:, :1]
    palm = np.linalg.norm(p[:, 9], axis=-1)[:, None, None] + 1e-6
    p = p / palm
    y = _unit(p[:, 9])
    x = p[:, 17] - p[:, 5]
    x = _unit(x - (x * y).sum(-1, keepdims=True) * y)
    z = np.cross(x, y)
    C = np.einsum("nkd,ned->nke", p, np.stack([x, y, z], 1))
    k = p[:, KEY]
    D = np.linalg.norm(k[:, _I] - k[:, _J], axis=-1)
    A = []
    for f in FINGERS:
        chain = [0] + f
        for a, b, c in zip(chain, chain[1:], chain[2:]):
            A.append((_unit(p[:, a] - p[:, b]) * _unit(p[:, c] - p[:, b])).sum(-1))
    A = np.stack(A, 1)
    O = np.concatenate([z, y], 1)
    out = np.concatenate([p.reshape(len(p), -1), C.reshape(len(p), -1), D, A, O], 1)
    return np.nan_to_num(out).astype(np.float32)


def game_points(pts, left, wh):
    """Như server: tay 'Left' lật x = 1 - x; rồi đổi toạ độ chuẩn hoá về pixel (x·W, y·H, z·W) để hình bàn
    tay không méo theo tỉ lệ khung (ảnh train vuông, webcam 4:3)."""
    p = np.array(pts, np.float32, copy=True)
    left = np.asarray(left, bool)
    wh = np.asarray(wh, np.float32)
    if p.ndim == 2:
        if left:
            p[:, 0] = 1.0 - p[:, 0]
        return p * np.array([wh[0], wh[1], wh[0]], np.float32)
    p[left, :, 0] = 1.0 - p[left, :, 0]
    return p * np.stack([wh[:, 0], wh[:, 1], wh[:, 0]], 1)[:, None, :]
