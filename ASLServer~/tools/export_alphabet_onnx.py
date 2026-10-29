"""One-off: export models/alphabet_cnn.keras to models/alphabet_cnn.onnx so the server needs no keras/torch.

Needs keras + torch (dev machine) and the `onnx` package for torch.onnx.export. Do not pip install onnx into
the server's environment: current onnx wheels upgrade numpy to 2.x, which breaks mediapipe 0.10.14. Install
it into a separate folder and put that on PYTHONPATH only for this script:

    python -m pip install --no-deps --target <dir> onnx==1.17.0
    $env:PYTHONPATH = "<dir>"; python tools/export_alphabet_onnx.py

Then run `python -m pytest tests/test_alphabet_onnx.py` (Keras/ONNX parity) and `./build.ps1`.
"""
import os
import sys

os.environ["KERAS_BACKEND"] = "torch"   # the model was trained and saved with the torch backend
sys.modules.setdefault("tensorflow", None)  # see asl_server/__init__.py

import keras  # noqa: E402
import numpy as np  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SRC = os.path.join(ROOT, "models", "alphabet_cnn.keras")
DST = os.path.join(ROOT, "models", "alphabet_cnn.onnx")


def main():
    model = keras.models.load_model(SRC)
    model(np.zeros((1, 21, 3), np.float32))  # export needs a model that has been called once
    model.export(DST, format="onnx")
    print(f"Wrote {DST} ({os.path.getsize(DST) / 1024:.0f} KB)")


if __name__ == "__main__":
    main()
