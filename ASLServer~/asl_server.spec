# -*- mode: python ; coding: utf-8 -*-
from PyInstaller.utils.hooks import collect_data_files

# Only the ONNX models (the old alphabet_cnn.keras/.onnx are no longer used).
datas = collect_data_files("mediapipe") + [
    ("models/alphabet_v2", "models/alphabet_v2"),  # ONNX ensemble from Game_ASL alphabet_v2/train.py
    ("models/words_v4", "models/words_v4"),     # ONNX ensemble + labels.json + calibration.json
    ("labels", "labels"),
]

a = Analysis(
    ["run_server.py"],
    pathex=["."],
    datas=datas,
    # Installed in the dev env but not used at runtime (both models run on onnxruntime).
    excludes=["keras", "torch", "h5py", "tensorflow", "tensorboard", "tf_keras", "jax", "jaxlib",
              "pandas", "sklearn", "seaborn", "IPython", "jupyter", "pytest", "tkinter"],
    noarchive=False,
)
pyz = PYZ(a.pure)
exe = EXE(pyz, a.scripts, [], exclude_binaries=True, name="asl_server", console=True)
coll = COLLECT(exe, a.binaries, a.datas, name="asl_server")
