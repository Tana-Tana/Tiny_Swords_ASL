import os

import numpy as np
import pytest

from asl_server.segmenting import FrameRateMeter, GameSegmenter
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


def _counts(seg):
    return seg.rise_frames, seg.lost_frames, seg.still_frames, seg.min_frames, seg.lower_frames


def test_reference_fps_keeps_the_original_counts():
    seg = GameSegmenter()
    seg.set_fps(20.0)
    seg.push(_frame(400), HIP_Y)
    assert _counts(seg) == (3, 6, 10, 10, 3)


def test_lower_fps_scales_counts_down_to_the_same_durations():
    seg = GameSegmenter()
    seg.set_fps(10.0)
    seg.push(_frame(400), HIP_Y)
    assert _counts(seg) == (2, 3, 5, 5, 2)
    assert seg.vel.maxlen == 5


def test_very_low_fps_keeps_minimum_counts():
    seg = GameSegmenter()
    seg.set_fps(2.0)
    seg.push(_frame(400), HIP_Y)
    assert _counts(seg) == (2, 2, 3, 5, 2)


def test_high_fps_is_clamped_to_30():
    seg = GameSegmenter()
    seg.set_fps(60.0)
    seg.push(_frame(400), HIP_Y)
    assert _counts(seg) == (5, 9, 15, 15, 5)


def test_max_frames_is_not_scaled():
    seg = GameSegmenter()
    seg.set_fps(10.0)
    seg.push(_frame(400), HIP_Y)
    assert seg.max_frames == 64


def test_fps_change_waits_until_the_segment_ends():
    seg = GameSegmenter()
    _push_all(seg, [_frame(200, t=t) for t in range(4)])
    assert seg.state == "ACTIVE"
    seg.set_fps(10.0)
    seg.push(_frame(200, t=4), HIP_Y)
    assert _counts(seg) == (3, 6, 10, 10, 3)
    _push_all(seg, [_frame(400, t=5 + t) for t in range(3)])   # lowered -> segment ends
    assert seg.state == "IDLE"
    seg.push(_frame(400, t=8), HIP_Y)
    assert _counts(seg) == (2, 3, 5, 5, 2)


def test_short_sign_at_low_fps_is_kept():
    # 0.7 s of signing at 10 fps: 7 frames. The 20 fps counts (min_frames 10) would drop it.
    signing = [_frame(200, t=3 * t) for t in range(7)]
    lowered = [_frame(400, t=21 + 3 * t) for t in range(3)]
    assert all(o is None for o in _push_all(GameSegmenter(), signing + lowered))
    seg = GameSegmenter()
    seg.set_fps(10.0)
    out = _push_all(seg, signing + lowered)
    assert out[-2] is not None and len(out[-2]) == 6 + 2


def test_without_fps_counts_stay_as_configured():
    seg = GameSegmenter(lower_frames=None)
    seg.set_fps(None)
    seg.push(_frame(400), HIP_Y)
    assert _counts(seg) == (3, 6, 10, 10, None)


def test_meter_has_no_rate_before_two_frames():
    m = FrameRateMeter()
    assert m.fps is None
    m.tick(0.0)
    assert m.fps is None


def test_meter_measures_the_frame_interval():
    m = FrameRateMeter()
    for i in range(30):
        m.tick(i * 0.1)
    assert m.fps == pytest.approx(10.0)


def test_meter_follows_a_slowdown():
    m = FrameRateMeter()
    t = 0.0
    for _ in range(10):
        m.tick(t)
        t += 0.05
    for _ in range(60):
        m.tick(t)
        t += 0.125
    assert m.fps == pytest.approx(8.0, rel=0.05)


def test_meter_skips_pauses():
    m = FrameRateMeter()
    for i in range(10):
        m.tick(i * 0.1)
    m.tick(0.9 + 5.0)   # webcam paused for 5 s
    assert m.fps == pytest.approx(10.0)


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
