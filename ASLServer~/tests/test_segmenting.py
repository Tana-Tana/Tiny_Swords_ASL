import os

import numpy as np
import pytest

from asl_server.segmenting import GameSegmenter
from asl_server.words_v4 import landmarks as L

FIXTURE = os.path.join(os.path.dirname(__file__), "fixtures", "words_v4_golden.npz")
HIP_Y = 420.0   # shoulders at y=250 -> raised means a wrist above y=335


def _frame(wrist_y, hands=True, shoulders=True, t=0):
    p = np.full((L.N, 3), np.nan, np.float32)
    if shoulders:
        p[L.L_SHOULDER] = [400, 250, 0]
        p[L.R_SHOULDER] = [240, 250, 0]
    wrist = np.array([300 + 6 * t, wrist_y, 0], np.float32)
    p[L.R_WRIST_POSE] = wrist
    if hands:
        p[L.RH] = wrist + np.linspace(0, 20, 21)[:, None]
    return p


def _push_all(seg, frames):
    return [seg.push(p, HIP_Y) for p in frames]


def test_without_lowering_rule_matches_original():
    with np.load(FIXTURE) as g:
        seg = GameSegmenter(lower_frames=None)
        emitted = [i for i, p in enumerate(g["stream"]) if seg.push(p, g["hip_y"][i]) is not None]
        assert emitted == g["emit_at"].tolist()


def test_lowering_hands_ends_segment():
    seg = GameSegmenter(lower_frames=3)
    signing = [_frame(200, t=t) for t in range(15)]
    lowered = [_frame(400, t=15 + t) for t in range(3)]
    out = _push_all(seg, signing + lowered)
    assert all(o is None for o in out[:-1])
    assert out[-1] is not None
    # Active from the 3rd raised frame on; the lowered frames stay in the segment (the clips end that way too).
    assert len(out[-1]) == 15 - 2 + 3
    assert seg.state == "IDLE"


def test_brief_dip_does_not_end_segment():
    seg = GameSegmenter(lower_frames=3)
    frames = [_frame(200, t=t) for t in range(12)] + [_frame(400, t=12 + t) for t in range(2)] + \
             [_frame(200, t=14 + t) for t in range(4)]
    assert all(o is None for o in _push_all(seg, frames))
    assert seg.state == "ACTIVE"


def test_unknown_body_position_does_not_count_as_lowered():
    seg = GameSegmenter(lower_frames=3)
    frames = [_frame(200, t=t) for t in range(12)] + [_frame(400, shoulders=False, t=12 + t) for t in range(5)]
    assert all(o is None for o in _push_all(seg, frames))
    assert seg.state == "ACTIVE"


def test_short_segment_ended_by_lowering_is_dropped():
    seg = GameSegmenter(lower_frames=3)
    frames = [_frame(200, t=t) for t in range(5)] + [_frame(400, t=5 + t) for t in range(3)]
    assert all(o is None for o in _push_all(seg, frames))
    assert seg.state == "IDLE"


@pytest.mark.parametrize("lower_frames", [0, -1])
def test_invalid_lower_frames(lower_frames):
    with pytest.raises(ValueError):
        GameSegmenter(lower_frames=lower_frames)


def test_small_sign_held_then_lowered_is_emitted():
    # STUCK-like: a small move up to the throat, held still longer than still_frames, then lowered. The hold must
    # not cut the segment (motion < min_motion), and lowering must emit it despite the small motion.
    seg = GameSegmenter(lower_frames=3)
    moving = [_frame(200 - 2 * t, t=0) for t in range(10)]
    held = [_frame(182, t=0)] * 12
    lowered = [_frame(400, t=0) for _ in range(3)]
    out = _push_all(seg, moving + held + lowered)
    assert all(o is None for o in out[:-1])
    assert out[-1] is not None and len(out[-1]) == 10 - 2 + 12 + 3
