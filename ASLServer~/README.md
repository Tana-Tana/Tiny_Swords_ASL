# ASL Server

Python WebSocket server that runs the ASL (American Sign Language) recognition
models (alphabet + words) for the Unity game. It receives JPEG frames over a
local WebSocket connection, runs landmark extraction (MediaPipe) and the models,
and streams back predictions. Only binds to `127.0.0.1` — it is never exposed
to the network.

- **Alphabet**: `models/alphabet_cnn.onnx` (onnxruntime), per frame. Exported once
  from `models/alphabet_cnn.keras` (the trained model, kept as the export source;
  not bundled) — see *Updating the Alphabet model* below.
- **Words v4**: `models/words_v4/` — 6 ONNX models (onnxruntime) + `labels.json`
  (100 words + `NONE`) + `calibration.json` (temperature, per-word thresholds,
  confusers). Holistic landmarks → `SignSegmenter` cuts one sign (hands raised →
  lowered/still) → features → ensemble, scored once per segment. Unity verifies a
  target word with that calibration (protocol v2 hello).

## Updating the Alphabet model

The server has no keras/torch. To take a new `alphabet_cnn.keras`, re-export it on a
machine that has keras 3 + torch (the dev machine does):

1. Copy the new model to `models/alphabet_cnn.keras` (labels: `labels/alphabet.json`).
2. Install `onnx` into a separate folder — **not** into the server's environment:
   current onnx wheels upgrade numpy to 2.x, which breaks mediapipe 0.10.14.
   ```powershell
   python -m pip install --no-deps --target $env:TEMP\onnx_pkgs onnx==1.17.0
   $env:PYTHONPATH = "$env:TEMP\onnx_pkgs"; python tools/export_alphabet_onnx.py; Remove-Item Env:PYTHONPATH
   ```
3. `python -m pytest tests/test_alphabet_onnx.py` — compares Keras and ONNX on random
   landmarks and on the sample images in `D:\Do_An\Data\alphabet` (skipped where
   keras is not installed). Then `python -m pytest` and `./build.ps1`.

## Updating Words v4 from the training repo

The words pipeline is copied from `D:\Do_An` (commit noted at the top of each
file in `asl_server/words_v4/`). To take a new version:

1. Copy `D:\Do_An\models\words_v4\{signnet_*.onnx,labels.json,calibration.json}`
   to `models/words_v4/`, and re-copy `landmarks.py`, `data/features.py`,
   `infer/segmenter.py` (and `to_layout` from `infer/realtime_words.py` into
   `words_v4/layout.py`) if they changed. Keep only the `landmarks` import adjusted.
2. `python tools/make_words_v4_fixture.py` — regenerates
   `tests/fixtures/words_v4_golden.npz` from the original code (read-only).
3. `python -m pytest`, then `./build.ps1`.

Setup guide for the whole feature (install, run in Unity, build, troubleshooting):
[`Docs/ASL_SETUP.md`](../Docs/ASL_SETUP.md).

## Dev run

```powershell
python -m pip install -r requirements-dev.txt
python -m pytest
python -m asl_server.server --port 8765
python tools/smoke_client.py ws://127.0.0.1:8765
```

`requirements-dev.txt` installs `requirements.txt` plus `pytest` and
`pyinstaller`. `tools/smoke_client.py` is a manual check: it connects, prints
the `hello` message (protocol version + label counts), sends one blank frame,
and prints the result.

## Packaging

```powershell
./build.ps1
```

This runs PyInstaller (`asl_server.spec`) and produces the onedir build at
`dist/asl_server/` (including `asl_server.exe`), roughly **400 MB**. The
Unity build hook copies that folder into `<Game>_Data/StreamingAssets/ASLServer`
so the packaged game can launch it without a Python install.

## Unity launch modes

`AslServerLauncher` (`Assets/_GAME/ASLRecognition/Runtime/AslServerLauncher.cs`)
starts this server for Unity in one of three modes (`AslSettings`):

- **PythonScript** — runs `python -m asl_server.server` from source. Editor-only
  (fast iteration); falls back to `BundledExe` in players.
- **BundledExe** — runs the PyInstaller output above (Editor or player).
- **External** — assumes a server is already running on a fixed port; Unity
  does not launch or manage the process.

## Notes

- The first launch of the bundled exe can be slow (tens of seconds) while
  antivirus scans the unpacked bundle; the client's connect retry loop
  recovers once the server starts accepting connections — this is expected,
  not a failure.
- The onedir exe may be flagged/quarantined by some antivirus products; add
  an exclusion for `dist/asl_server/` (or the packaged game's
  `StreamingAssets/ASLServer`) if that happens.
- The server only binds `127.0.0.1`; it never listens on an external
  interface.
- Startup prints `Importing libraries...` → `Loading models...` →
  `Warming up detectors...` → `ASL_SERVER_READY port=N`; Unity's launcher
  matches the start of these lines (`AslProtocol.ParseStartupLine`). The
  warm-up creates the MediaPipe Hands and Holistic detectors once (shared by
  every connection, `engine.Detectors`) and runs a blank frame through each,
  so the first switch to the other mode does not stall (~0.3 s at startup).
