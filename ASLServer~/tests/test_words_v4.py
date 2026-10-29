"""The copied words_v4 pipeline must reproduce the training repo exactly.
Golden outputs come from tools/make_words_v4_fixture.py (run against D:\\Do_An)."""
import os

import numpy as np
import pytest

from asl_server.resources import resource_path
from asl_server.words_v4.ensemble import WordsEnsemble
from asl_server.words_v4.features import raw_to_feats
from asl_server.words_v4.layout import to_layout
from asl_server.words_v4.segmenter import SignSegmenter

FIXTURE = os.path.join(os.path.dirname(__file__), "fixtures", "words_v4_golden.npz")
BLOCKS = (("left_hand_landmarks", 21), ("right_hand_landmarks", 21), ("pose_landmarks", 33),
          ("face_landmarks", 468))


@pytest.fixture(scope="module")
def golden():
    with np.load(FIXTURE) as data:
        return dict(data)


@pytest.fixture(scope="module")
def ensemble():
    return WordsEnsemble(resource_path("models", "words_v4"))


def _split(flat, lengths):
    return np.split(flat, np.cumsum(lengths)[:-1])


def test_segmenter_matches_original(golden):
    seg = SignSegmenter()
    emitted, active = [], []
    for i, (pts, hip) in enumerate(zip(golden["stream"], golden["hip_y"])):
        out = seg.push(pts, hip)
        active.append(seg.state == "ACTIVE")
        if out is not None:
            emitted.append((i, out))
    assert [i for i, _ in emitted] == golden["emit_at"].tolist()
    assert active == golden["active"].tolist()
    expected = _split(golden["segments"], golden["seg_lengths"])[:int(golden["n_segments"])]
    for (_, got), want in zip(emitted, expected):
        np.testing.assert_array_equal(got, want)


def test_features_match_original(golden):
    segments = _split(golden["segments"], golden["seg_lengths"])
    expected = _split(golden["feats"], golden["feat_lengths"])
    for seg, want in zip(segments, expected):
        np.testing.assert_allclose(raw_to_feats(seg, None), want, atol=1e-6)


def test_ensemble_matches_original(golden, ensemble):
    feats = _split(golden["feats"], golden["feat_lengths"])
    for f, want in zip(feats, golden["logits"]):
        np.testing.assert_allclose(ensemble.logits(f), want, atol=1e-4)


class _Landmark:
    def __init__(self, x, y, z):
        self.x, self.y, self.z = x, y, z


class _Landmarks:
    def __init__(self, arr):
        self.landmark = [_Landmark(*map(float, row)) for row in arr]


def test_layout_matches_original(golden):
    for k, flags in enumerate(golden["layout_present"]):
        res = type("Res", (), {})()
        for (name, _), on in zip(BLOCKS, flags):
            setattr(res, name, _Landmarks(golden[f"layout_{name}"][k]) if on else None)
        pts, hip = to_layout(res, 640, 480)
        np.testing.assert_allclose(pts, golden["layout_pts"][k], atol=1e-4, equal_nan=True)
        np.testing.assert_allclose(hip, golden["layout_hip"][k], atol=1e-4, equal_nan=True)


def test_labels_and_calibration(ensemble):
    labels = ensemble.labels
    assert len(labels) == 101
    assert labels[ensemble.none_index] == "NONE" == ensemble.none_label
    assert labels[0] == "HELLO"
    assert set(ensemble.thresholds) <= set(labels)
    for word, confusers in ensemble.confusers.items():
        assert word in labels and set(confusers) <= set(labels)
    assert ensemble.labels_version == 3


def test_logits_shape_for_any_length(ensemble):
    for t in (1, 10, 64):
        z = ensemble.logits(np.zeros((t, 808), np.float32))
        assert z.shape == (101,) and np.isfinite(z).all()
