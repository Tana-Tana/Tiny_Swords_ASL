"""Game-side additions to the copied words_v4 SignSegmenter (which stays verbatim)."""
import numpy as np

from .words_v4 import landmarks as L
from .words_v4.segmenter import SignSegmenter

# Lowered hands for this many frames end a segment (same count as rise_frames for starting one).
LOWER_FRAMES = 3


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
        super().__init__(cfg)

    def reset(self):
        super().reset()
        self.lowered = 0

    @staticmethod
    def _lowered(pts, hip_y):
        """True only if the body position is known and no wrist is raised (unknown counts as not lowered)."""
        shoulders = pts[[L.L_SHOULDER, L.R_SHOULDER], 1]
        wrists = pts[[L.L_WRIST_POSE, L.R_WRIST_POSE, L.LH.start, L.RH.start], 1]
        if np.isnan(shoulders).any() or not np.isfinite(hip_y) or not np.isfinite(wrists).any():
            return False
        return not SignSegmenter._raised(pts, hip_y)

    def push(self, pts, hip_y):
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
