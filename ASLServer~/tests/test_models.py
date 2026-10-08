import numpy as np

from asl_server.words_v4.features import F


def test_alphabet_output_matches_labels(models):
    probs = models.predict_alphabet(np.zeros((21, 3), dtype=np.float32))
    assert probs.shape == (len(models.alphabet_labels),) == (29,)
    np.testing.assert_allclose(probs.sum(), 1.0, atol=1e-3)


def test_words_logits_match_labels(models):
    logits = models.predict_words(np.zeros((30, F), dtype=np.float32))
    assert logits.shape == (len(models.words_labels),) == (101,)
    assert np.isfinite(logits).all()
    assert models.words.none_label == "NONE"
