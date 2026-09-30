"""ASL recognition server for Unity. Mirrors the pipeline of D:\\Do_An\\src\\demo.py."""
import os

# Models were trained/saved with the torch backend; must be set before keras is imported.
os.environ.setdefault("KERAS_BACKEND", "torch")
