import glob
import os
import threading

# onnxruntime first: on Windows it can clash with DLLs loaded by other packages (see D:\Do_An words_v4/README.md).
from .words_v4.ensemble import WordsEnsemble  # isort: skip
import numpy as np
import onnxruntime as ort

from .alphabet_v2 import features as alphabet_features
from .resources import load_labels, resource_path
from .words_v4.features import F as WORDS_FEATURES


def _alphabet_session(path):
    options = ort.SessionOptions()
    options.intra_op_num_threads = 1  # small MLP, one sample per frame
    return ort.InferenceSession(path, options, providers=["CPUExecutionProvider"])


class AslModels:
    """Loaded models, shared by all sessions. Thread-safe predict.
    Alphabet: alphabet_v2 MLP ensemble (Game_ASL alphabet_v2/train.py) on hand-geometry features.
    Words: words_v4 ONNX ensemble."""

    def __init__(self, alphabet_models, alphabet_labels, words):
        self._alphabet = list(alphabet_models)
        self.alphabet_labels = alphabet_labels
        self.words = words
        self.words_labels = words.labels
        self._lock = threading.Lock()

    @classmethod
    def load(cls):
        paths = sorted(glob.glob(os.path.join(resource_path("models", "alphabet_v2"), "*.onnx")))
        if not paths:
            raise FileNotFoundError("no models/alphabet_v2/*.onnx")
        models = cls(
            [_alphabet_session(p) for p in paths],
            load_labels("alphabet"),
            WordsEnsemble(resource_path("models", "words_v4")),
        )
        models._warmup()
        return models

    def predict_alphabet(self, pts):
        """pts (21, 3): hand landmarks in pixels of the selfie frame, 'Left' hands already mirrored
        (alphabet_v2.game_points) -> probabilities (29,), mean over the ensemble."""
        x = alphabet_features(pts)
        with self._lock:
            return np.mean([s.run(None, {s.get_inputs()[0].name: x})[0][0] for s in self._alphabet], axis=0)

    def predict_words(self, feats):
        """feats (T, 808) from words_v4.features.raw_to_feats -> temperature-scaled logits (101,)."""
        with self._lock:
            return self.words.logits(feats)

    def _warmup(self):
        hand = np.random.default_rng(0).random((21, 3)).astype(np.float32) * 100
        self.predict_alphabet(hand)
        self.predict_words(np.zeros((30, WORDS_FEATURES), dtype=np.float32))
