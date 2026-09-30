import numpy as np

from asl_server.features import (
    FEATURE_SIZE, HAND_DIM, POSE_DIM,
    build_word_frame, normalize_alphabet_hand,
    normalize_hand_landmarks, normalize_pose_landmarks,
)


def _hand():
    pts = np.zeros((21, 3), dtype=np.float32)
    pts[0] = [0.5, 0.5, 0.0]   # wrist
    pts[9] = [0.5, 0.3, 0.0]   # middle MCP, cách wrist 0.2
    pts[4] = [0.6, 0.5, 0.0]
    return pts


def test_hand_missing_returns_zeros():
    out = normalize_hand_landmarks(np.zeros((21, 3), dtype=np.float32))
    assert out.shape == (HAND_DIM,) and out.dtype == np.float32
    assert not out.any()


def test_hand_wrist_relative_and_scaled():
    out = normalize_hand_landmarks(_hand()).reshape(21, 3)
    np.testing.assert_allclose(out[0], 0.0, atol=1e-6)
    np.testing.assert_allclose(np.linalg.norm(out[9]), 1.0, atol=1e-4)
    np.testing.assert_allclose(out[4], [0.5, 0.0, 0.0], atol=1e-4)


def test_pose_without_shoulders_returns_raw():
    pts = np.full((33, 3), 0.25, dtype=np.float32)
    out = normalize_pose_landmarks(pts)
    assert out.shape == (POSE_DIM,)
    np.testing.assert_allclose(out, 0.25)


def test_pose_shoulder_centered_and_scaled():
    pts = np.zeros((33, 3), dtype=np.float32)
    pts[11] = [0.4, 0.5, 0.0]
    pts[12] = [0.6, 0.5, 0.0]
    out = normalize_pose_landmarks(pts).reshape(33, 3)
    np.testing.assert_allclose(out[11], [-0.5, 0.0, 0.0], atol=1e-4)
    np.testing.assert_allclose(out[12], [0.5, 0.0, 0.0], atol=1e-4)


def test_alphabet_hand_matches_demo_normalize():
    pts = _hand().astype(np.float64)
    out = normalize_alphabet_hand(pts)
    assert out.shape == (21, 3)
    np.testing.assert_allclose(out[0], 0.0, atol=1e-9)
    np.testing.assert_allclose(np.linalg.norm(out[9]), 1.0, atol=1e-4)


def test_build_word_frame_layout():
    pose = np.zeros((33, 3), dtype=np.float32)
    frame = build_word_frame(pose, _hand(), np.zeros((21, 3), dtype=np.float32))
    assert frame.shape == (FEATURE_SIZE,) and frame.dtype == np.float32
    np.testing.assert_allclose(frame[POSE_DIM:POSE_DIM + HAND_DIM], normalize_hand_landmarks(_hand()))
    assert not frame[POSE_DIM + HAND_DIM:].any()
