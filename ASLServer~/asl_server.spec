# -*- mode: python ; coding: utf-8 -*-
from PyInstaller.utils.hooks import collect_data_files, collect_submodules

datas = collect_data_files("mediapipe") + [("models", "models"), ("labels", "labels")]
# models/ includes words_v4/ (ONNX ensemble + labels.json + calibration.json).
hiddenimports = collect_submodules("keras")

a = Analysis(
    ["run_server.py"],
    pathex=["."],
    datas=datas,
    hiddenimports=hiddenimports,
    # tensorflow is installed in this env but not needed at runtime (keras uses torch).
    # jax/jaxlib/pyarrow/transformers/nltk/av/yt_dlp/mutagen/brotli/curl_cffi/secretstorage/Cryptodome
    # are pulled in transitively by collect_submodules("keras") but are not used by the
    # torch backend at runtime; excluding them trims ~600MB of bloat from the shipped exe.
    excludes=["tensorflow", "tensorboard", "pandas", "sklearn", "seaborn",
              "IPython", "jupyter", "pytest", "tkinter",
              "jax", "jaxlib", "pyarrow", "transformers", "nltk", "av",
              "yt_dlp", "mutagen", "brotli", "curl_cffi", "secretstorage", "Cryptodome"],
    noarchive=False,
)
pyz = PYZ(a.pure)
exe = EXE(pyz, a.scripts, [], exclude_binaries=True, name="asl_server", console=True)
coll = COLLECT(exe, a.binaries, a.datas, name="asl_server")
