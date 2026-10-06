"""ASL recognition server for Unity. Mirrors the pipeline of D:\\Do_An\\src\\demo.py."""
import os
import sys

# Models were trained/saved with the torch backend; must be set before keras is imported.
os.environ.setdefault("KERAS_BACKEND", "torch")

# mediapipe imports tensorflow whenever it is installed (only for API doc decorators; it falls back
# on ModuleNotFoundError). That pulls in tensorflow, tf-keras and jax and adds seconds to every
# server start. A None entry makes "import tensorflow" raise ModuleNotFoundError. The bundled exe
# excludes tensorflow anyway, so this only matters for PythonScript mode.
sys.modules.setdefault("tensorflow", None)
