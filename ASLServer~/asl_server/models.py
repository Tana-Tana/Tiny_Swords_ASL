import threading

# onnxruntime first: on Windows it can clash with DLLs loaded by other packages (see D:\Do_An words_v4/README.md).
from .words_v4.ensemble import WordsEnsemble  # isort: skip
import keras
import numpy as np

from .resources import load_labels, resource_path
from .words_v4.features import F as WORDS_FEATURES


class AslModels:
    """Loaded models, shared by all sessions. Thread-safe predict.
    Alphabet: Keras CNN (torch backend). Words: words_v4 ONNX ensemble."""

    def __init__(self, alphabet_model, alphabet_labels, words):
        self._alphabet = alphabet_model
        self.alphabet_labels = alphabet_labels
        self.words = words
        self.words_labels = words.labels
        self._lock = threading.Lock()

    @classmethod
    def load(cls):
        models = cls(
            keras.models.load_model(resource_path("models", "alphabet_cnn.keras")),
            load_labels("alphabet"),
            WordsEnsemble(resource_path("models", "words_v4")),
        )
        models._warmup()
        return models

    def predict_alphabet(self, pts):
        x = np.asarray(pts, dtype=np.float32).reshape(1, 21, 3)
        # Direct call is much faster than model.predict() for single samples.
        with self._lock:
            out = self._alphabet(x, training=False)
        return keras.ops.convert_to_numpy(out)[0]

    def predict_words(self, feats):
        """feats (T, 808) from words_v4.features.raw_to_feats -> temperature-scaled logits (101,)."""
        with self._lock:
            return self.words.logits(feats)

    def _warmup(self):
        self.predict_alphabet(np.zeros((21, 3), dtype=np.float32))
        self.predict_words(np.zeros((30, WORDS_FEATURES), dtype=np.float32))
