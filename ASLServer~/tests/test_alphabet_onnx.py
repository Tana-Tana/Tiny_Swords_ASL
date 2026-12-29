"""models/alphabet_cnn.onnx (tools/export_alphabet_onnx.py) must match the Keras original.
Needs keras + torch, which only the dev machine has; skipped elsewhere."""
import glob
import os

import cv2
import numpy as np
import pytest

from asl_server.features import normalize_alphabet_hand
from asl_server.resources import resource_path

os.environ.setdefault("KERAS_BACKEND", "torch")
keras = pytest.importorskip("keras")
ort = pytest.importorskip("onnxruntime")

ALPHABET_TEST_DIR = r"D:\Do_An\Data\alphabet\asl_alphabet_test\asl_alphabet_test"
ATOL = 1e-5


@pytest.fixture(scope="module")
def keras_model():
    return keras.models.load_model(resource_path("models", "alphabet_cnn.keras"))


@pytest.fixture(scope="module")
def onnx_session():
    return ort.InferenceSession(resource_path("models", "alphabet_cnn.onnx"), providers=["CPUExecutionProvider"])


def _both(keras_model, onnx_session, pts):
    x = np.asarray(pts, np.float32).reshape(1, 21, 3)
    want = keras.ops.convert_to_numpy(keras_model(x, training=False))[0]
    got = onnx_session.run(None, {onnx_session.get_inputs()[0].name: x})[0][0]
    return want, got


def test_onnx_matches_keras_on_random_landmarks(keras_model, onnx_session):
    rng = np.random.default_rng(0)
    for _ in range(300):
        want, got = _both(keras_model, onnx_session, normalize_alphabet_hand(rng.random((21, 3), np.float32)))
        assert got.shape == (29,)
        np.testing.assert_allclose(got, want, atol=ATOL)
        assert got.argmax() == want.argmax()


def test_onnx_matches_keras_on_sample_images(keras_model, onnx_session):
    paths = sorted(glob.glob(os.path.join(ALPHABET_TEST_DIR, "*_test.jpg")))
    if not paths:
        pytest.skip("alphabet test images not available")
    import mediapipe as mp

    compared = 0
    with mp.solutions.hands.Hands(static_image_mode=True, max_num_hands=1, min_detection_confidence=0.5) as hands:
        for path in paths:
            # Same preprocessing as engine._process_alphabet: mirrored frame, RGB.
            res = hands.process(cv2.cvtColor(cv2.flip(cv2.imread(path), 1), cv2.COLOR_BGR2RGB))
            if not res.multi_hand_landmarks:
                continue
            pts = np.array([[p.x, p.y, p.z] for p in res.multi_hand_landmarks[0].landmark], np.float32)
            want, got = _both(keras_model, onnx_session, normalize_alphabet_hand(pts))
            np.testing.assert_allclose(got, want, atol=ATOL, err_msg=os.path.basename(path))
            assert got.argmax() == want.argmax(), os.path.basename(path)
            compared += 1
    # MediaPipe finds a hand in 14 of the 28 sample images (2026-10-09).
    assert compared >= 10, f"only {compared} of {len(paths)} images had a hand"
