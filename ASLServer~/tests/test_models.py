import numpy as np


def test_alphabet_output_matches_labels(models):
    probs = models.predict_alphabet(np.zeros((21, 3), dtype=np.float32))
    assert probs.shape == (len(models.alphabet_labels),) == (29,)
    np.testing.assert_allclose(probs.sum(), 1.0, atol=1e-3)


def test_words_output_matches_labels(models):
    probs = models.predict_words(np.zeros((30, 225), dtype=np.float32))
    assert probs.shape == (len(models.words_labels),) == (120,)
    np.testing.assert_allclose(probs.sum(), 1.0, atol=1e-3)


def test_custom_layers_registered_with_training_names():
    import keras
    from asl_server import layers  # noqa: F401
    for name in ("NormalizeInput", "DeltaFeatures", "TemporalAttention"):
        assert keras.saving.get_registered_object(f"Custom>{name}") is not None
