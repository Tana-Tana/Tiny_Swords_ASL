"""Copied from D:\\Do_An (commit 22ab122) words_v4/data/features.py. Keep identical except the import of landmarks.

Tiền xử lý & đặc trưng (spec §7).

    prep(raw, fps)        bước 1–5: (T, N, 3) pixel → toạ độ chuẩn hoá theo thân (T', N, 3) float32
    feats(P)              bước 6–7: (T', N, 3) → (T', F) float32, NaN → 0
    frame_mask(P)         mask hiện diện mỗi frame {LH, RH, POSE, FACE}

Augmentation (§8) chạy giữa prep() và feats() để đặc trưng phái sinh tính lại từ toạ độ đã augment.
"""
import hashlib
import json
import warnings

import numpy as np

from . import landmarks as L

# clip thiếu tay/vai hoàn toàn là bình thường → NaN được xử lý tường minh, không cần cảnh báo
warnings.filterwarnings("ignore", message="All-NaN slice", category=RuntimeWarning)
warnings.filterwarnings("ignore", message="Degrees of freedom", category=RuntimeWarning)
warnings.filterwarnings("ignore", message="Mean of empty slice", category=RuntimeWarning)

MAX_T = 64
TARGET_FPS = 30.0
MAX_GAP = 3

# Chiều đặc trưng (đọc từ landmarks, không hard-code N)
N_HAND = 21
DIMS = {"G": 2 * L.N, "HZ": 2 * N_HAND, "HL": 2 * N_HAND * 3, "D": 2 * 6, "V": 2 * L.N, "A": 2 * L.N, "M": 4}
F = sum(DIMS.values())


def config_hash() -> str:
    cfg = {"MAX_T": MAX_T, "fps": TARGET_FPS, "gap": MAX_GAP, "N": L.N, "F": F, "v": 1}
    return hashlib.sha1(json.dumps(cfg, sort_keys=True).encode()).hexdigest()[:10]


def _present(x, sl):
    return ~np.isnan(x[:, sl, 0]).all(1)


def flip(x: np.ndarray) -> np.ndarray:
    """Lật trái/phải: x ← −x và hoán vị điểm đối xứng."""
    y = x[:, L.FLIP_PERM].copy()
    y[..., 0] = -y[..., 0]
    return y


def _interp_gaps(x, sl, max_gap):
    """Nội suy tuyến tính gap NaN ≤ max_gap frame cho một tay (nằm giữa hai frame có tay)."""
    pres = _present(x, sl)
    idx = np.flatnonzero(pres)
    if len(idx) < 2:
        return
    for a, b in zip(idx[:-1], idx[1:]):
        gap = b - a - 1
        if 0 < gap <= max_gap:
            w = (np.arange(1, gap + 1) / (gap + 1))[:, None, None]
            x[a + 1:b, sl] = x[a, sl] * (1 - w) + x[b, sl] * w


def resample(x: np.ndarray, t_new: int) -> np.ndarray:
    """Nội suy tuyến tính theo thời gian; NaN lan theo frame lân cận (frame thiếu vẫn thiếu)."""
    t = x.shape[0]
    if t == t_new or t == 0:
        return x
    pos = np.linspace(0, t - 1, t_new)
    lo = np.floor(pos).astype(int)
    hi = np.minimum(lo + 1, t - 1)
    w = (pos - lo)[:, None, None]
    return x[lo] * (1 - w) + x[hi] * w


def prep(raw: np.ndarray, fps=None) -> np.ndarray:
    x = np.asarray(raw, np.float32).copy()
    if x.shape[0] == 0:
        return np.full((1, L.N, 3), np.nan, np.float32)
    # 1. tay thuận về khối RH
    if _present(x, L.LH).sum() > _present(x, L.RH).sum():
        x = flip(x)
    # 2. cắt frame đầu/cuối không có tay
    anyhand = _present(x, L.LH) | _present(x, L.RH)
    if anyhand.any():
        i = np.flatnonzero(anyhand)
        x = x[i[0]:i[-1] + 1]
    # 3. nội suy gap ngắn mỗi tay
    _interp_gaps(x, L.LH, MAX_GAP)
    _interp_gaps(x, L.RH, MAX_GAP)
    # 4. thời gian
    if fps and fps > 0 and abs(fps - TARGET_FPS) > 0.5:
        x = resample(x, max(1, round(x.shape[0] * TARGET_FPS / fps)))
    if x.shape[0] > MAX_T:
        x = resample(x, MAX_T)
    # 5. chuẩn hoá theo thân (median theo thời gian của trung điểm/khoảng cách hai vai)
    ls, rs = x[:, L.L_SHOULDER, :2], x[:, L.R_SHOULDER, :2]
    mid = np.nanmedian((ls + rs) / 2, 0) if not np.isnan(ls).all() else None
    s = np.nanmedian(np.linalg.norm(ls - rs, axis=1)) if mid is not None else np.nan
    if mid is None or not np.isfinite(s) or s < 1e-6:
        # dự phòng: không có vai → dùng tâm & độ trải của mọi điểm có mặt
        mid = np.nanmedian(x[..., :2].reshape(-1, 2), 0)
        s = np.nanstd(x[..., :2]) * 2 if np.isfinite(np.nanstd(x[..., :2])) else 1.0
        mid = np.where(np.isfinite(mid), mid, 0)
        s = s if s > 1e-6 else 1.0
    x[..., :2] = (x[..., :2] - mid) / s
    x[..., 2] = x[..., 2] / s
    return x


def frame_mask(P: np.ndarray) -> np.ndarray:
    return np.stack([_present(P, L.LH), _present(P, L.RH), _present(P, L.POSE_S), _present(P, L.FACE_S)],
                    1).astype(np.float32)


def feats(P: np.ndarray) -> np.ndarray:
    T = P.shape[0]
    G = P[..., :2]                                                  # (T, N, 2)
    hands = np.concatenate([P[:, L.LH], P[:, L.RH]], 1)             # (T, 42, 3)
    HZ = hands[..., 2]
    HL = []
    for sl in (L.LH, L.RH):
        h = P[:, sl] - P[:, sl][:, :1]                              # trừ cổ tay
        m = np.nanmax(np.linalg.norm(h, axis=-1), axis=1, keepdims=True) if T else None
        with np.errstate(invalid="ignore", divide="ignore"):
            HL.append(h / np.where(m > 1e-6, m, np.nan)[..., None])
    HL = np.concatenate(HL, 1)                                      # (T, 42, 3)
    # D: đầu ngón trỏ(8)/ngón cái(4) tay thuận tới 6 điểm neo
    rh = P[:, L.RH, :2]
    mouth = (G[:, L.MOUTH_UP] + G[:, L.MOUTH_DOWN]) / 2
    shoulder = (G[:, L.L_SHOULDER] + G[:, L.R_SHOULDER]) / 2
    other_wrist = P[:, L.LH, :2][:, 0]
    targets = np.stack([G[:, L.CHIN], mouth, G[:, L.FOREHEAD], G[:, L.NOSE], shoulder, other_wrist], 1)
    D = np.concatenate([np.linalg.norm(rh[:, k][:, None] - targets, axis=-1) for k in (8, 4)], 1)  # (T, 12)
    Gf = G.reshape(T, -1)
    V = np.diff(Gf, axis=0, prepend=Gf[:1])
    A = np.diff(V, axis=0, prepend=V[:1])
    out = np.concatenate([Gf, HZ.reshape(T, -1), HL.reshape(T, -1), D, V, A, frame_mask(P)], 1)
    assert out.shape[1] == F
    return np.nan_to_num(out, nan=0.0, posinf=0.0, neginf=0.0).astype(np.float32)


def raw_to_feats(raw, fps=None):
    P = prep(raw, fps)
    return feats(P)


# ---- Tiền xử lý kiểu v3 (chỉ dùng cho ablation #1, spec §12.3) ------------------------------
V3_LEN = 30
F_V3 = (L.POSE_S.stop - L.POSE_S.start) * 3 + 2 * N_HAND * 3


def feats_v3(raw: np.ndarray) -> np.ndarray:
    """Giống src/extract_word_landmarks.py trên layout hiện có: pose (7 điểm) tâm vai / bề rộng vai,
    mỗi tay trừ cổ tay / ‖cổ tay→MCP giữa (9)‖, thiếu = 0, lấy đều 30 frame (không cắt, không lật tay)."""
    x = np.asarray(raw, np.float32)
    if x.shape[0] == 0:
        x = np.full((1, L.N, 3), np.nan, np.float32)
    pose = x[:, L.POSE_S]
    ls, rs = x[:, L.L_SHOULDER], x[:, L.R_SHOULDER]
    sd = np.linalg.norm(ls - rs, axis=1, keepdims=True)
    pose = (pose - ((ls + rs) / 2)[:, None]) / np.where(sd > 1e-6, sd, np.nan)[..., None]
    hands = []
    for sl in (L.LH, L.RH):
        h = x[:, sl] - x[:, sl][:, :1]
        ref = np.linalg.norm(h[:, 9], axis=1)
        hands.append(h / np.where(ref > 1e-6, ref, np.nan)[:, None, None])
    f = np.concatenate([pose.reshape(len(x), -1)] + [h.reshape(len(x), -1) for h in hands], 1)
    f = np.nan_to_num(f, nan=0.0, posinf=0.0, neginf=0.0)
    if len(f) >= V3_LEN:
        f = f[np.linspace(0, len(f) - 1, V3_LEN).astype(int)]
    return f.astype(np.float32)
