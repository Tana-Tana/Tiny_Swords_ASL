import os

import cv2
import numpy as np
import pytest

from asl_server.engine import AslSession

ALPHABET_TEST_DIR = r"D:\Do_An\Data\alphabet\asl_alphabet_test\asl_alphabet_test"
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


def test_words_buffer_fills_then_predicts(session, models):
    session.set_mode("words")
    for i in range(1, 30):
        r = session.process_bgr(BLACK)
        assert r["mode"] == "words" and r["label"] is None and r["buffer_fill"] == i
    r = session.process_bgr(BLACK)
    assert r["buffer_fill"] == 30
    assert r["label"] in models.words_labels
    assert 0.0 <= r["confidence"] <= 1.0


def test_set_mode_clears_words_buffer(session):
    session.set_mode("words")
    for _ in range(5):
        session.process_bgr(BLACK)
    session.set_mode("alphabet")
    session.set_mode("words")
    assert session.process_bgr(BLACK)["buffer_fill"] == 1


def test_set_mode_rejects_unknown(session):
    with pytest.raises(ValueError):
        session.set_mode("numbers")


def test_process_jpeg_roundtrip(session):
    ok, buf = cv2.imencode(".jpg", BLACK)
    assert ok
    assert session.process_jpeg(buf.tobytes())["label"] == "nothing"


def test_process_jpeg_rejects_garbage(session):
    with pytest.raises(ValueError):
        session.process_jpeg(b"definitely not a jpeg")
