import json
import os
import sys

# Words labels ship with the ONNX ensemble (models/words_v4/labels.json), see words_v4/ensemble.py.
_MODES = ("alphabet",)


def resource_path(*parts):
    """Path to a bundled resource. Works from source and from a PyInstaller bundle."""
    base = getattr(sys, "_MEIPASS", None) or os.path.abspath(
        os.path.join(os.path.dirname(__file__), ".."))
    return os.path.join(base, *parts)


def load_labels(mode):
    if mode not in _MODES:
        raise ValueError(f"unknown mode: {mode}")
    with open(resource_path("labels", f"{mode}.json"), encoding="utf-8") as f:
        return json.load(f)
