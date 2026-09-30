import threading

import keras
import numpy as np

from . import layers  # noqa: F401  (registers custom layers before loading)
from .features import FEATURE_SIZE, SEQUENCE_LENGTH
from .resources import load_labels, resource_path


class AslModels:
    """Loaded Keras models, shared by all sessions. Thread-safe predict."""

    def __init__(self, alphabet_model, words_model, alphabet_labels, words_labels):
        self._alphabet = alphabet_model
        self._words = words_model
        self.alphabet_labels = alphabet_labels
        self.words_labels = words_labels
        self._lock = threading.Lock()

    @classmethod
    def load(cls):
        models = cls(
            keras.models.load_model(resource_path("models", "alphabet_cnn.keras")),
            keras.models.load_model(resource_path("models", "words_cnn.keras")),
            load_labels("alphabet"),
            load_labels("words"),
        )
        models._warmup()
        return models

    def predict_alphabet(self, pts):
        return self._run(self._alphabet, np.asarray(pts, dtype=np.float32).reshape(1, 21, 3))

    def predict_words(self, seq):
        x = np.asarray(seq, dtype=np.float32).reshape(1, SEQUENCE_LENGTH, FEATURE_SIZE)
        return self._run(self._words, x)

    def _run(self, model, x):
        # Direct call is much faster than model.predict() for single samples.
        with self._lock:
            out = model(x, training=False)
        return keras.ops.convert_to_numpy(out)[0]

    def _warmup(self):
        self.predict_alphabet(np.zeros((21, 3), dtype=np.float32))
        self.predict_words(np.zeros((SEQUENCE_LENGTH, FEATURE_SIZE), dtype=np.float32))
