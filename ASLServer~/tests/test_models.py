import os
import subprocess
import sys

import numpy as np

from asl_server.words_v4.features import F

SERVER_DIR = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))


def test_models_run_without_keras_or_torch():
    """The bundled exe ships without keras, torch and h5py; both models must still load and predict."""
    code = ("import sys\n"
            "for name in ('keras', 'torch', 'h5py'): sys.modules[name] = None\n"
            "from asl_server.models import AslModels\n"
            "print(AslModels.load().predict_alphabet([[0.0, 0.0, 0.0]] * 21).shape)\n")
    proc = subprocess.run([sys.executable, "-c", code], cwd=SERVER_DIR, capture_output=True, text=True, timeout=180)
    assert proc.returncode == 0, proc.stderr
    assert proc.stdout.strip().endswith("(29,)"), proc.stdout


def test_alphabet_output_matches_labels(models):
    probs = models.predict_alphabet(np.zeros((21, 3), dtype=np.float32))
    assert probs.shape == (len(models.alphabet_labels),) == (29,)
    np.testing.assert_allclose(probs.sum(), 1.0, atol=1e-3)


def test_words_logits_match_labels(models):
    logits = models.predict_words(np.zeros((30, F), dtype=np.float32))
    assert logits.shape == (len(models.words_labels),) == (101,)
    assert np.isfinite(logits).all()
    assert models.words.none_label == "NONE"
