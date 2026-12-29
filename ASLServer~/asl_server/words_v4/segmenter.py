"""Copied from D:\\Do_An (commit 2afd073) words_v4/infer/segmenter.py. Keep identical except the import of landmarks.

SignSegmenter (spec §14.2) — cắt chuỗi frame webcam thành từng ký hiệu.

Đầu vào mỗi frame (toạ độ pixel):
  pts   (N, 3)  theo layout landmarks.py (NaN nếu không thấy)
  hip_y float   tung độ trung điểm hai hông (pose 23/24 của Holistic; không nằm trong layout N điểm)

IDLE → ACTIVE: cổ tay (pose 15 hoặc 16, hoặc cổ tay bàn tay) cao hơn đường giữa vai–hông liên tục
               `rise_frames` frame. Dùng tay nào cao hơn → không cần biết người ký thuận tay nào.
ACTIVE → phát segment khi: mất cả hai tay `lost_frames` frame liên tiếp; HOẶC tổng vận tốc tay
               (chuẩn hoá theo bề rộng vai) < `still_eps` trong `still_frames` frame; HOẶC đủ `max_frames`.
Bỏ segment ngắn hơn `min_frames`. Ngưỡng chuyển động tuỳ cách kết thúc:
  - hạ tay (mất tay): chỉ cần >= `min_motion_lost` — hạ tay là tín hiệu kết thúc có chủ ý, nên ký hiệu biên độ
    nhỏ (STUCK, HUNGRY: tổng chuyển động 0,2–0,5) vẫn được phát;
  - đứng yên / chạm trần: cần >= `min_motion` — tránh phát lại liên tục khi người dùng giữ tay đứng yên.
    Đứng yên khi chuyển động chưa đủ (vd. tay dừng ở cổ khi ký STUCK) → KHÔNG cắt, chờ hạ tay hoặc chạm trần.
"""
from collections import deque

import numpy as np

from . import landmarks as L

DEFAULTS = {"rise_frames": 3, "lost_frames": 6, "still_frames": 10, "still_eps": 0.02, "max_frames": 64,
            "min_frames": 8, "min_motion": 0.5, "min_motion_lost": 0.1}


class SignSegmenter:
    def __init__(self, cfg=None):
        c = {**DEFAULTS, **(cfg or {})}
        self.__dict__.update(c)
        self.reset()

    def reset(self):
        self.state = "IDLE"
        self.frames, self.rise, self.lost = [], 0, 0
        self.vel = deque(maxlen=self.still_frames)
        self.motion = 0.0
        self.prev = None

    @staticmethod
    def _raised(pts, hip_y):
        sh = pts[[L.L_SHOULDER, L.R_SHOULDER], 1]
        if np.isnan(sh).any() or not np.isfinite(hip_y):
            return False
        line = (np.nanmean(sh) + hip_y) / 2
        wr = np.array([pts[L.L_WRIST_POSE, 1], pts[L.R_WRIST_POSE, 1], pts[L.LH.start, 1], pts[L.RH.start, 1]])
        return bool(np.nanmin(wr) < line) if np.isfinite(wr).any() else False   # y ảnh hướng xuống

    @staticmethod
    def _hands(pts):
        return not (np.isnan(pts[L.LH, 0]).all() and np.isnan(pts[L.RH, 0]).all())

    def _speed(self, pts):
        s = np.linalg.norm(pts[L.L_SHOULDER, :2] - pts[L.R_SHOULDER, :2])
        hand = np.concatenate([pts[L.LH, :2], pts[L.RH, :2]])
        v = 0.0
        if self.prev is not None and np.isfinite(s) and s > 1e-6:
            d = np.linalg.norm(hand - self.prev, axis=1) / s
            v = float(np.nanmean(d)) if np.isfinite(d).any() else 0.0
        self.prev = hand
        return v

    def push(self, pts, hip_y):
        """Trả về segment (np.ndarray (T, N, 3)) khi phát, ngược lại None."""
        if self.state == "IDLE":
            self.rise = self.rise + 1 if self._raised(pts, hip_y) else 0
            if self.rise >= self.rise_frames:
                self.state = "ACTIVE"
                self.frames, self.lost, self.motion = [], 0, 0.0
                self.vel.clear()
                self.prev = None
            else:
                return None
        self.frames.append(pts)
        self.lost = 0 if self._hands(pts) else self.lost + 1
        v = self._speed(pts)
        self.vel.append(v)
        self.motion += v
        still = len(self.frames) >= self.still_frames and len(self.vel) == self.still_frames \
            and sum(self.vel) < self.still_eps and self.motion >= self.min_motion
        lost = self.lost >= self.lost_frames
        if lost or still or len(self.frames) >= self.max_frames:
            seg = self.frames[:len(self.frames) - self.lost] if lost else self.frames
            motion = self.motion
            self.state, self.rise = "IDLE", 0
            self.frames = []
            if len(seg) < self.min_frames or motion < (self.min_motion_lost if lost else self.min_motion):
                return None
            return np.stack(seg)
        return None
