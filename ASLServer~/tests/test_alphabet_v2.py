"""alphabet_v2: the copied features + ONNX ensemble must reproduce Game_ASL exactly.
Golden values (64 real hands from 4 datasets) come from Game_ASL alphabet_v2/features.py + models/alphabet_v2."""
import os

import numpy as np

from asl_server.alphabet_v2 import F, features, game_points

FIXTURE = os.path.join(os.path.dirname(__file__), "fixtures", "alphabet_v2_golden.npz")


def test_features_match_training_repo():
    with np.load(FIXTURE) as g:
        np.testing.assert_allclose(features(g["pts"]), g["feats"], atol=1e-5)
        assert g["feats"].shape[1] == F


def test_ensemble_matches_training_repo(models):
    with np.load(FIXTURE) as g:
        got = np.stack([models.predict_alphabet(p) for p in g["pts"]])
        np.testing.assert_allclose(got, g["probs"], atol=1e-4)
        assert got.shape[1] == len(models.alphabet_labels) == 29


def test_game_points_mirrors_left_hand_and_scales_to_pixels():
    pts = np.full((21, 3), 0.25, np.float32)
    out = game_points(pts, True, (640, 480))
    np.testing.assert_allclose(out[0], [0.75 * 640, 0.25 * 480, 0.25 * 640])
    np.testing.assert_allclose(game_points(pts, False, (640, 480))[0], [0.25 * 640, 0.25 * 480, 0.25 * 640])


def test_features_ignore_hand_position_and_size():
    with np.load(FIXTURE) as g:
        p = g["pts"][:8]
        np.testing.assert_allclose(features(p * 1.7 + 50.0), features(p), atol=1e-4)
