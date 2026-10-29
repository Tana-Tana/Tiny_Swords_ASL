import threading

# onnxruntime first: on Windows it can clash with DLLs loaded by other packages (see D:\Do_An words_v4/README.md).
from .words_v4.ensemble import WordsEnsemble  # isort: skip
import numpy as np
import onnxruntime as ort

from .resources import load_labels, resource_path
from .words_v4.features import F as WORDS_FEATURES


def _alphabet_session(path):
    options = ort.SessionOptions()
    options.intra_op_num_threads = 1  # ~190k parameters, one sample per frame
    return ort.InferenceSession(path, options, providers=["CPUExecutionProvider"])


class AslModels:
    """Loaded models, shared by all sessions. Thread-safe predict.
    Alphabet: CNN exported from alphabet_cnn.keras by tools/export_alphabet_onnx.py. Words: words_v4 ONNX ensemble."""

    def __init__(self, alphabet_model, alphabet_labels, words):
        self._alphabet = alphabet_model
        self.alphabet_labels = alphabet_labels
        self.words = words
        self.words_labels = words.labels
        self._lock = threading.Lock()

    @classmethod
    def load(cls):
        models = cls(
            _alphabet_session(resource_path("models", "alphabet_cnn.onnx")),
            load_labels("alphabet"),
            WordsEnsemble(resource_path("models", "words_v4")),
        )
        models._warmup()
        return models

    def predict_alphabet(self, pts):
        x = np.asarray(pts, dtype=np.float32).reshape(1, 21, 3)
        with self._lock:
            return self._alphabet.run(None, {self._alphabet.get_inputs()[0].name: x})[0][0]

    def predict_words(self, feats):
        """feats (T, 808) from words_v4.features.raw_to_feats -> temperature-scaled logits (101,)."""
        with self._lock:
            return self.words.logits(feats)

    def _warmup(self):
        self.predict_alphabet(np.zeros((21, 3), dtype=np.float32))
        self.predict_words(np.zeros((30, WORDS_FEATURES), dtype=np.float32))
