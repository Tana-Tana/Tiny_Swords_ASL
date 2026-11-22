"""Game-side additions to the copied words_v4 SignSegmenter (which stays verbatim)."""
from collections import deque

import numpy as np

from .words_v4 import landmarks as L
from .words_v4.segmenter import SignSegmenter

# Lowered hands for this many frames end a segment (same count as rise_frames for starting one).
LOWER_FRAMES = 3
# The segmenter's frame counts were tuned on realtime_words.py, which runs at ~20 fps. set_fps() rescales
# them so they keep the same durations at the stream's real rate (a slow PC gives 6-12 fps).
REFERENCE_FPS = 20.0
FPS_RANGE = (5.0, 30.0)
# Scaled count -> its minimum. max_frames stays: it is the model's input length (and Unity's n/64).
SCALED_MIN = {"rise_frames": 2, "lost_frames": 2, "still_frames": 3, "min_frames": 5, "lower_frames": 2}


class FrameRateMeter:
    """Frames per second of the incoming stream: moving average of the frame interval, as realtime_words.py
    measures it. Gaps longer than `max_gap_sec` (paused webcam, mode switch) are not frame intervals."""

    def __init__(self, smoothing=0.1, max_gap_sec=1.0):
        self._smoothing = smoothing
        self._max_gap = max_gap_sec
        self._last = None
        self._interval = None

    @property
    def fps(self):
        return 1.0 / self._interval if self._interval else None

    def tick(self, t):
        if self._last is not None and 0 < t - self._last <= self._max_gap:
            dt = t - self._last
            self._interval = dt if self._interval is None else self._interval + self._smoothing * (dt - self._interval)
        self._last = t


class GameSegmenter(SignSegmenter):
    """SignSegmenter that also ends a segment as soon as the hands are lowered again.

    The original only ends on hands lost from view, hands held still, or max_frames. Players who lower
    their hands into their lap (still visible) then wait until max_frames (~6 s at 10 fps). Lowered means
    the opposite of the start condition: no wrist above the shoulder-hip midline, for `lower_frames`
    frames in a row. `lower_frames=None` keeps the original behaviour.
    """

    def __init__(self, cfg=None, lower_frames=LOWER_FRAMES):
        if lower_frames is not None and lower_frames < 1:
            raise ValueError("lower_frames must be >= 1 or None")
        self.lower_frames = lower_frames
        self._fps = None
        super().__init__(cfg)
        self._base = {k: getattr(self, k) for k in SCALED_MIN}

    def reset(self):
        super().reset()
        self.lowered = 0

    def set_fps(self, fps):
        """Rate of the frames pushed; the counts follow it from the next segment on. None = as configured."""
        self._fps = fps

    def _apply_fps(self):
        for name, low in SCALED_MIN.items():
            count = self._base[name]
            if count is not None and self._fps:
                count = max(low, int(count * np.clip(self._fps, *FPS_RANGE) / REFERENCE_FPS + 0.5))
            setattr(self, name, count)
        if self.vel.maxlen != self.still_frames:
            self.vel = deque(maxlen=self.still_frames)

    @staticmethod
    def _lowered(pts, hip_y):
        """True only if the body position is known and no wrist is raised (unknown counts as not lowered)."""
        shoulders = pts[[L.L_SHOULDER, L.R_SHOULDER], 1]
        wrists = pts[[L.L_WRIST_POSE, L.R_WRIST_POSE, L.LH.start, L.RH.start], 1]
        if np.isnan(shoulders).any() or not np.isfinite(hip_y) or not np.isfinite(wrists).any():
            return False
        return not SignSegmenter._raised(pts, hip_y)

    def push(self, pts, hip_y):
        if self.state == "IDLE":
            self._apply_fps()
        out = super().push(pts, hip_y)
        if out is not None or self.state != "ACTIVE" or self.lower_frames is None:
            self.lowered = 0
            return out
        self.lowered = self.lowered + 1 if self._lowered(pts, hip_y) else 0
        if self.lowered < self.lower_frames:
            return None
        # Same emit rules as SignSegmenter.push for hands lost from view (min_frames, min_motion_lost): lowering
        # is a deliberate end, so small signs such as STUCK still count; the lowered frames stay in.
        seg, motion = self.frames, self.motion
        self.state, self.rise, self.lowered = "IDLE", 0, 0
        self.frames = []
        if len(seg) < self.min_frames or motion < self.min_motion_lost:
            return None
        return np.stack(seg)
