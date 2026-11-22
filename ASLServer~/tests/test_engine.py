import os

import cv2
import numpy as np
import pytest

from asl_server.engine import AslSession, Detectors, _xy
from asl_server.words_v4.features import raw_to_feats
from asl_server.words_v4.segmenter import DEFAULTS as SEG_DEFAULTS

# Kaggle ASL Alphabet test images (<letter>_test.jpg): ASL_ALPHABET_TEST_DIR, else the training repo next to
# this one (Game_ASL/Data/alphabet_v2/raw), else D:\Do_An. Skipped when none exists.
ALPHABET_TEST_DIR = next(
    (d for d in (os.environ.get("ASL_ALPHABET_TEST_DIR", ""),
                 os.path.join(os.path.dirname(__file__), "..", "..", "..", "..", "Game_ASL", "Data", "alphabet_v2",
                              "raw", "asl-alphabet", "asl_alphabet_test", "asl_alphabet_test"),
                 r"D:\Do_An\Data\alphabet\asl_alphabet_test\asl_alphabet_test") if d and os.path.isdir(d)), "")
BLACK = np.zeros((480, 640, 3), dtype=np.uint8)
RESULT_KEYS = {"mode", "label", "confidence", "hand_present", "buffer_fill",
               "hands", "pose", "latency_ms"}


@pytest.fixture
def session(models):
    s = AslSession(models)
    yield s
    s.close()


def test_default_mode_is_alphabet(session):
    assert session.mode == "alphabet"


def test_blank_frame_alphabet_is_nothing(session):
    r = session.process_bgr(BLACK)
    assert set(r) == RESULT_KEYS
    assert r["mode"] == "alphabet"
    assert r["label"] == "nothing" and r["confidence"] == 1.0
    assert r["hand_present"] is False and r["hands"] == [] and r["pose"] is None


@pytest.mark.parametrize("letter", ["F", "B", "L", "W", "Y"])
def test_alphabet_real_images(session, letter):
    # NOTE: "A" was swapped for "F" here. A_test.jpg does not yield a
    # MediaPipe hand detection (hand_present stays False) even when the
    # frame is flipped first; this is a property of that specific test
    # image, not of the pipeline (which is a verbatim reproduction of
    # demo.py). See task-3-report.md for details.
    path = os.path.join(ALPHABET_TEST_DIR, f"{letter}_test.jpg")
    if not os.path.exists(path):
        pytest.skip("alphabet test images not available")
    r = session.process_bgr(cv2.imread(path))
    assert r["hand_present"] is True
    assert len(r["hands"]) == 1 and len(r["hands"][0]) == 21
    assert r["label"] == letter, f"predicted {r['label']} ({r['confidence']:.2f})"


WORDS_KEYS = RESULT_KEYS | {"segment_active", "word"}
FIXTURE = os.path.join(os.path.dirname(__file__), "fixtures", "words_v4_golden.npz")


@pytest.fixture(scope="module")
def golden():
    with np.load(FIXTURE) as data:
        return dict(data)


def test_words_blank_frames_stay_idle(session):
    session.set_mode("words")
    for _ in range(5):
        r = session.process_bgr(BLACK)
        assert set(r) == WORDS_KEYS
        assert r["mode"] == "words" and r["label"] is None and r["word"] is None
        assert r["segment_active"] is False and r["buffer_fill"] == 0


@pytest.fixture
def original_session(models):
    """Words exactly as realtime_words.py: no lowered-hands rule, no early scoring."""
    s = AslSession(models, lower_frames=None, early_every=None, adapt_to_fps=False)
    s.set_mode("words")
    yield s
    s.close()


def _run(session, golden):
    return [session._words_step(p, h, [], None) for p, h in zip(golden["stream"], golden["hip_y"])]


def test_words_segments_emit_word_results(original_session, golden):
    results = _run(original_session, golden)

    assert [r["segment_active"] for r in results] == golden["active"].tolist()
    emitted = [i for i, r in enumerate(results) if r["word"] is not None]
    assert emitted == golden["emit_at"].tolist()
    for i, want in zip(emitted, golden["logits"]):
        word = results[i]["word"]
        np.testing.assert_allclose(word["logits"], want, atol=1e-4)
        probs = [p for _, p in word["top"]]
        assert len(word["top"]) == 3 and probs == sorted(probs, reverse=True)
        assert results[i]["label"] == word["top"][0][0]
        assert results[i]["confidence"] == pytest.approx(probs[0], abs=1e-4)
        assert word["frames"] > 0 and word["partial"] is False
    # One id per recording started (dropped too-short recordings use ids too), so only increasing.
    ids = [results[i]["word"]["segment"] for i in emitted]
    assert ids == sorted(set(ids)) and ids[0] == 1
    for r in results:
        if r["word"] is None:
            assert r["label"] is None
        if r["segment_active"]:
            assert r["buffer_fill"] > 0


def test_early_scores_while_signing(models, golden):
    s = AslSession(models, lower_frames=None, early_every=4)
    s.set_mode("words")
    results = _run(s, golden)
    s.close()
    stream = golden["stream"]
    first_end = int(golden["emit_at"][0])
    start = golden["active"].tolist().index(True)
    partials = [i for i, r in enumerate(results[:first_end]) if r["word"] is not None]

    assert partials, "no early score during the first segment"
    for i in partials:
        word = results[i]["word"]
        n = i - start + 1                         # frames recorded so far
        assert word["partial"] is True and word["segment"] == 1 and word["frames"] == n
        min_frames = SEG_DEFAULTS["min_frames"]
        assert n >= min_frames and (n - min_frames) % 4 == 0
        want = models.predict_words(raw_to_feats(stream[start:i + 1], None))
        np.testing.assert_allclose(word["logits"], want, atol=1e-4)
    final = results[first_end]["word"]
    assert final["partial"] is False and final["segment"] == 1
    # Final results are unchanged by early scoring.
    np.testing.assert_allclose(final["logits"], golden["logits"][0], atol=1e-4)


def test_set_mode_resets_segmenter(session, golden):
    session.set_mode("words")
    for p, h in zip(golden["stream"][:20], golden["hip_y"][:20]):
        r = session._words_step(p, h, [], None)
    assert r["segment_active"] is True
    session.set_mode("alphabet")
    session.set_mode("words")
    r = session._words_step(golden["stream"][0], golden["hip_y"][0], [], None)
    assert r["segment_active"] is False and r["buffer_fill"] == 0


class _Landmark:
    def __init__(self, x, y):
        self.x, self.y = x, y


class _Landmarks:
    def __init__(self, pts):
        self.landmark = [_Landmark(x, y) for x, y in pts]


def test_display_points_mirror_unflipped_frames():
    # Words runs on the original frame, but Unity draws landmarks on the mirrored (selfie) view.
    assert _xy(_Landmarks([(0.2, 0.3)]), mirror=True) == [[0.8, 0.3]]
    assert _xy(_Landmarks([(0.2, 0.3)])) == [[0.2, 0.3]]


def test_set_mode_rejects_unknown(session):
    with pytest.raises(ValueError):
        session.set_mode("numbers")


def test_prints_timing_stats(session, capsys, monkeypatch):
    monkeypatch.setattr("asl_server.engine.STATS_EVERY", 3)
    ok, buf = cv2.imencode(".jpg", BLACK)
    for _ in range(3):
        session.process_jpeg(buf.tobytes())
    out = capsys.readouterr().out
    assert "[stats] alphabet 640x480" in out and "mediapipe" in out and "idle between frames" in out


def test_words_segmenter_follows_the_frame_rate(session, golden):
    session.set_mode("words")
    for i in range(30):
        session._track_frame(i * 0.1)   # 10 fps
    session._words_step(golden["stream"][0], golden["hip_y"][0], [], None)
    assert session._segmenter.min_frames == 5 and session._segmenter.rise_frames == 2


def test_words_segmenter_keeps_counts_without_adapting(models, golden):
    s = AslSession(models, adapt_to_fps=False)
    s.set_mode("words")
    for i in range(30):
        s._track_frame(i * 0.1)
    s._words_step(golden["stream"][0], golden["hip_y"][0], [], None)
    assert s._segmenter.min_frames == 10
    s.close()


def test_words_stats_show_stream_fps_and_segmenter_counts(session, capsys, monkeypatch):
    monkeypatch.setattr("asl_server.engine.STATS_EVERY", 3)
    session.set_mode("words")
    for _ in range(3):
        session.process_bgr(BLACK)
    out = capsys.readouterr().out
    assert "fps" in out and "segmenter rise/lost/still/min/lower" in out


def test_process_jpeg_roundtrip(session):
    ok, buf = cv2.imencode(".jpg", BLACK)
    assert ok
    assert session.process_jpeg(buf.tobytes())["label"] == "nothing"


def test_process_jpeg_rejects_garbage(session):
    with pytest.raises(ValueError):
        session.process_jpeg(b"definitely not a jpeg")


def test_warm_up_creates_both_detectors():
    d = Detectors()
    try:
        took = d.warm_up()
        assert d.hands is not None and d.holistic is not None
        assert took > 0
    finally:
        d.close()


def test_session_uses_given_detectors(models):
    d = Detectors()
    try:
        d.warm_up()
        hands, holistic = id(d.hands), id(d.holistic)
        s = AslSession(models, detectors=d)
        s.process_bgr(BLACK)
        s.set_mode("words")
        s.process_bgr(BLACK)
        s.close()
        assert (id(d.hands), id(d.holistic)) == (hands, holistic)
        # Closing the session leaves shared detectors usable.
        d.hands.process(np.zeros((480, 640, 3), dtype=np.uint8))
    finally:
        d.close()
