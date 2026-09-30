# ASL Recognizer cho Unity — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Prefab UI `ASLRecognizerUI` trong Unity hiển thị webcam, gửi frame sang server Python (tái hiện pipeline `D:\Do_An\src\demo.py`), và log mỗi kí hiệu ASL ổn định (chữ cái hoặc từ).

**Architecture:** Unity giữ webcam, encode JPEG, gửi qua WebSocket localhost tới một process Python (`ASLServer~/`). Server chạy MediaPipe + Keras rồi trả JSON kết quả. `AslRecognizer` (MonoBehaviour facade) lọc kết quả qua `SignStabilizer` và phát `OnSignRecognized`. Server được đóng gói bằng PyInstaller (onedir); khi build game, một Editor hook copy bản đóng gói vào `StreamingAssets`.

**Tech Stack:** Python 3.11, mediapipe 0.10.14, keras 3.14.1 (backend torch CPU), opencv, websockets ≥14, pytest, PyInstaller 6. Unity 6000.3.7f1, uGUI + TextMeshPro, Newtonsoft.Json 3.2.2, `System.Net.WebSockets.ClientWebSocket`, Unity Test Framework 1.6 (EditMode).

**Spec:** `Docs/superpowers/specs/2026-09-29-asl-unity-recognizer-design.md` — đọc cả **mục 8** (các điều chỉnh ghi đè).

## Global Constraints

- Repo làm việc: `D:\Me\Do_An\Tiny_Swords_ASL` (branch `Quynh`). **Không sửa gì trong `D:\Do_An`** — chỉ đọc/copy.
- Python: `C:\Users\Admin\AppData\Local\Programs\Python\Python311\python.exe` (lệnh `python` trên PATH). Đã có sẵn: mediapipe 0.10.14, keras 3.14.1, torch 2.12 CPU, numpy 1.26.4, opencv 4.11, h5py, pytest 8.3.3.
- Mọi lệnh Python chạy với working dir `D:\Me\Do_An\Tiny_Swords_ASL\ASLServer~`.
- `KERAS_BACKEND=torch` phải được đặt **trước** `import keras` (làm trong `asl_server/__init__.py`).
- Tên đăng ký custom layer phải là `Custom>NormalizeInput`, `Custom>DeltaFeatures`, `Custom>TemporalAttention` (dùng `@keras.saving.register_keras_serializable()` không tham số).
- Nhãn: alphabet 29 = `A..Z, del, nothing, space`; words 120 = đúng thứ tự trong `Docs/words_labels.txt`.
- `SEQUENCE_LENGTH = 30`, `FEATURE_SIZE = 225` (pose 33×3 + tay trái 21×3 + tay phải 21×3).
- Server chỉ bind `127.0.0.1`. Protocol version = `1`.
- Unity code: namespace `AslRecognition`, thư mục `Assets/_GAME/ASLRecognition/`, asmdef runtime `ASL.Runtime`.
- **Chuỗi hiển thị trên UI và log bằng tiếng Anh** (font TMP mặc định không có dấu tiếng Việt).
- Unity Editor: `D:\Downloads\6000.3.7f1\Editor\Unity.exe`.
- **Kiểm tra compile Unity:** nếu Editor đang mở → chuyển sang Unity, chờ compile, Console phải có 0 lỗi. Nếu Editor đóng:
  ```powershell
  & "D:\Downloads\6000.3.7f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath "D:\Me\Do_An\Tiny_Swords_ASL" -logFile "D:\Me\Do_An\Tiny_Swords_ASL\Logs\asl-compile.log"; Select-String -Path "D:\Me\Do_An\Tiny_Swords_ASL\Logs\asl-compile.log" -Pattern "error CS"
  ```
  Expected: không có dòng `error CS` nào.
- **Chạy test Unity:** Editor mở → Window > General > Test Runner > EditMode > Run All. Editor đóng:
  ```powershell
  & "D:\Downloads\6000.3.7f1\Editor\Unity.exe" -batchmode -nographics -projectPath "D:\Me\Do_An\Tiny_Swords_ASL" -runTests -testPlatform EditMode -testFilter "AslRecognition" -testResults "D:\Me\Do_An\Tiny_Swords_ASL\Logs\asl-tests.xml" -logFile "D:\Me\Do_An\Tiny_Swords_ASL\Logs\asl-tests.log"; $LASTEXITCODE
  ```
  Expected: exit code `0` (2 = có test fail; mở `Logs/asl-tests.xml` để xem).
- Commit message kết thúc bằng dòng: `Co-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>`. Hỏi user trước khi commit nếu họ chưa cho phép commit trong phiên.

## File Structure

```
Tiny_Swords_ASL/
├── .gitignore                                  (modify: bỏ qua build output của server)
├── ASLServer~/                                 Python server — Unity bỏ qua thư mục có "~"
│   ├── asl_server/
│   │   ├── __init__.py                         đặt KERAS_BACKEND=torch
│   │   ├── resources.py                        đường dẫn resource (dev + PyInstaller), load nhãn
│   │   ├── features.py                         normalize landmark (copy nguyên văn từ Do_An)
│   │   ├── layers.py                           3 custom Keras layer (copy nguyên văn)
│   │   ├── models.py                           AslModels: load + predict (có lock, warmup)
│   │   ├── engine.py                           AslSession: JPEG → MediaPipe → features → predict
│   │   ├── protocol.py                         encode/decode message WebSocket
│   │   └── server.py                           websockets server, CLI, watchdog parent-pid
│   ├── labels/alphabet.json, labels/words.json
│   ├── models/alphabet_cnn.keras, models/words_cnn.keras
│   ├── tests/ (conftest.py, test_*.py)
│   ├── tools/smoke_client.py                   client test thủ công
│   ├── run_server.py                           entry point cho PyInstaller
│   ├── asl_server.spec                         PyInstaller spec
│   ├── build.ps1
│   ├── pytest.ini, requirements.txt, requirements-dev.txt
└── Assets/_GAME/ASLRecognition/
    ├── ASL.Runtime.asmdef                      bao cả Runtime/ và UI/
    ├── Runtime/
    │   ├── AslMode.cs                          enum + chuyển đổi chuỗi wire
    │   ├── AslConnectionState.cs
    │   ├── AslSign.cs                          kí hiệu ổn định (thứ game dùng)
    │   ├── AslPrediction.cs                    kết quả thô 1 frame
    │   ├── AslHello.cs
    │   ├── AslServerMessage.cs
    │   ├── AslProtocol.cs                      parse/serialize JSON
    │   ├── SignStabilizer.cs                   + StabilizerSettings
    │   ├── AslSettings.cs                      ScriptableObject + ServerLaunchMode
    │   ├── AslServerLauncher.cs                start/stop process
    │   ├── IAslBackend.cs
    │   ├── WebSocketAslBackend.cs
    │   ├── WebcamFeed.cs
    │   └── AslRecognizer.cs                    facade MonoBehaviour
    ├── UI/
    │   ├── AslSignConsoleLogger.cs
    │   ├── LandmarkOverlay.cs
    │   └── AslRecognizerView.cs
    ├── Editor/
    │   ├── ASL.Editor.asmdef
    │   ├── AslPrefabBuilder.cs                 menu Tools/ASL/Build Recognizer Prefab
    │   └── AslServerBuildHook.cs               copy server vào StreamingAssets khi build
    ├── Tests/Editor/
    │   ├── ASL.Tests.Editor.asmdef
    │   ├── AslProtocolTests.cs
    │   └── SignStabilizerTests.cs
    ├── Prefabs/ASLRecognizerUI.prefab          (sinh bởi AslPrefabBuilder)
    └── Settings/AslSettings.asset              (sinh bởi AslPrefabBuilder)
```

---

## Phần A — Server Python

### Task 1: Scaffold server, features, nhãn, model files

**Files:**
- Create: `ASLServer~/asl_server/__init__.py`, `ASLServer~/asl_server/resources.py`, `ASLServer~/asl_server/features.py`
- Create: `ASLServer~/labels/alphabet.json`, `ASLServer~/labels/words.json`
- Create (copy): `ASLServer~/models/alphabet_cnn.keras`, `ASLServer~/models/words_cnn.keras`
- Create: `ASLServer~/pytest.ini`, `ASLServer~/requirements.txt`, `ASLServer~/requirements-dev.txt`
- Modify: `.gitignore`
- Test: `ASLServer~/tests/test_features.py`, `ASLServer~/tests/test_resources.py`

**Interfaces:**
- Produces:
  - `asl_server.features`: hằng `POSE_COUNT=33, HAND_COUNT=21, POSE_DIM=99, HAND_DIM=63, FEATURE_SIZE=225, SEQUENCE_LENGTH=30`; `normalize_hand_landmarks(pts: ndarray(21,3)) -> ndarray(63,) float32`; `normalize_pose_landmarks(pts: ndarray(33,3)) -> ndarray(99,) float32`; `normalize_alphabet_hand(pts: ndarray(21,3)) -> ndarray(21,3)`; `build_word_frame(pose, left_hand, right_hand) -> ndarray(225,) float32`.
  - `asl_server.resources`: `resource_path(*parts: str) -> str`; `load_labels(mode: str) -> list[str]` (`mode` ∈ `"alphabet"`, `"words"`).

- [ ] **Step 1: Tạo thư mục, copy model, cài dependency**

```powershell
$S = "D:\Me\Do_An\Tiny_Swords_ASL\ASLServer~"
New-Item -ItemType Directory -Force "$S\asl_server","$S\labels","$S\models","$S\tests","$S\tools" | Out-Null
Copy-Item "D:\Do_An\models\alphabet_cnn.keras","D:\Do_An\models\words_cnn.keras" "$S\models\"
```

`ASLServer~/requirements.txt`:
```
mediapipe==0.10.14
keras==3.14.1
torch>=2.6.0
numpy==1.26.4
opencv-python>=4.10
h5py>=3.10
websockets>=14,<18
```

`ASLServer~/requirements-dev.txt`:
```
-r requirements.txt
pytest>=8.3
pyinstaller>=6.10
```

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL\ASLServer~"; python -m pip install -r requirements-dev.txt
```
Expected: cài thêm `websockets` và `pyinstaller`, các gói còn lại báo "Requirement already satisfied".

`ASLServer~/pytest.ini`:
```ini
[pytest]
testpaths = tests
pythonpath = .
```

Thêm vào cuối `.gitignore` của repo:
```
# ASL server (Python) build output
/ASLServer~/build/
/ASLServer~/dist/
/ASLServer~/**/__pycache__/
/ASLServer~/.pytest_cache/
```

- [ ] **Step 2: Tạo file nhãn**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL\ASLServer~"
python -c "import json,string; json.dump(list(string.ascii_uppercase)+['del','nothing','space'], open('labels/alphabet.json','w'), indent=0)"
python -c "import json; w=[l.strip() for l in open('../Docs/words_labels.txt', encoding='utf-8-sig') if l.strip()]; assert len(w)==120, len(w); json.dump(w, open('labels/words.json','w'), indent=0)"
```

- [ ] **Step 3: Viết test thất bại**

`ASLServer~/tests/test_resources.py`:
```python
from asl_server.resources import load_labels


def test_alphabet_labels():
    labels = load_labels("alphabet")
    assert len(labels) == 29
    assert labels[:3] == ["A", "B", "C"]
    assert labels[26:] == ["del", "nothing", "space"]


def test_words_labels_match_training_order():
    labels = load_labels("words")
    assert len(labels) == 120
    assert labels == sorted(labels)
    assert labels[0] == "Airplane" and labels[-1] == "Yourself"


def test_unknown_mode_raises():
    import pytest
    with pytest.raises(ValueError):
        load_labels("numbers")
```

`ASLServer~/tests/test_features.py`:
```python
import numpy as np

from asl_server.features import (
    FEATURE_SIZE, HAND_DIM, POSE_DIM,
    build_word_frame, normalize_alphabet_hand,
    normalize_hand_landmarks, normalize_pose_landmarks,
)


def _hand():
    pts = np.zeros((21, 3), dtype=np.float32)
    pts[0] = [0.5, 0.5, 0.0]   # wrist
    pts[9] = [0.5, 0.3, 0.0]   # middle MCP, cách wrist 0.2
    pts[4] = [0.6, 0.5, 0.0]
    return pts


def test_hand_missing_returns_zeros():
    out = normalize_hand_landmarks(np.zeros((21, 3), dtype=np.float32))
    assert out.shape == (HAND_DIM,) and out.dtype == np.float32
    assert not out.any()


def test_hand_wrist_relative_and_scaled():
    out = normalize_hand_landmarks(_hand()).reshape(21, 3)
    np.testing.assert_allclose(out[0], 0.0, atol=1e-6)
    np.testing.assert_allclose(np.linalg.norm(out[9]), 1.0, atol=1e-4)
    np.testing.assert_allclose(out[4], [0.5, 0.0, 0.0], atol=1e-4)


def test_pose_without_shoulders_returns_raw():
    pts = np.full((33, 3), 0.25, dtype=np.float32)
    out = normalize_pose_landmarks(pts)
    assert out.shape == (POSE_DIM,)
    np.testing.assert_allclose(out, 0.25)


def test_pose_shoulder_centered_and_scaled():
    pts = np.zeros((33, 3), dtype=np.float32)
    pts[11] = [0.4, 0.5, 0.0]
    pts[12] = [0.6, 0.5, 0.0]
    out = normalize_pose_landmarks(pts).reshape(33, 3)
    np.testing.assert_allclose(out[11], [-0.5, 0.0, 0.0], atol=1e-4)
    np.testing.assert_allclose(out[12], [0.5, 0.0, 0.0], atol=1e-4)


def test_alphabet_hand_matches_demo_normalize():
    pts = _hand().astype(np.float64)
    out = normalize_alphabet_hand(pts)
    assert out.shape == (21, 3)
    np.testing.assert_allclose(out[0], 0.0, atol=1e-9)
    np.testing.assert_allclose(np.linalg.norm(out[9]), 1.0, atol=1e-4)


def test_build_word_frame_layout():
    pose = np.zeros((33, 3), dtype=np.float32)
    frame = build_word_frame(pose, _hand(), np.zeros((21, 3), dtype=np.float32))
    assert frame.shape == (FEATURE_SIZE,) and frame.dtype == np.float32
    np.testing.assert_allclose(frame[POSE_DIM:POSE_DIM + HAND_DIM], normalize_hand_landmarks(_hand()))
    assert not frame[POSE_DIM + HAND_DIM:].any()
```

- [ ] **Step 4: Chạy test để xác nhận fail**

Run: `cd "D:\Me\Do_An\Tiny_Swords_ASL\ASLServer~"; python -m pytest tests/test_features.py tests/test_resources.py -v`
Expected: FAIL — `ModuleNotFoundError: No module named 'asl_server'`.

- [ ] **Step 5: Implement**

`ASLServer~/asl_server/__init__.py`:
```python
"""ASL recognition server for Unity. Mirrors the pipeline of D:\\Do_An\\src\\demo.py."""
import os

# Models were trained/saved with the torch backend; must be set before keras is imported.
os.environ.setdefault("KERAS_BACKEND", "torch")
```

`ASLServer~/asl_server/resources.py`:
```python
import json
import os
import sys

_MODES = ("alphabet", "words")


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
```

`ASLServer~/asl_server/features.py`:
```python
"""Landmark normalization — copied verbatim from D:\\Do_An
(src/extract_word_landmarks.py and src/demo.py). Must stay identical to training."""
import numpy as np

POSE_COUNT = 33
HAND_COUNT = 21
POSE_DIM = POSE_COUNT * 3                       # 99
HAND_DIM = HAND_COUNT * 3                       # 63
FEATURE_SIZE = POSE_DIM + HAND_DIM + HAND_DIM   # 225
SEQUENCE_LENGTH = 30

_SHOULDER_L = 11
_SHOULDER_R = 12


def normalize_hand_landmarks(pts):
    """Wrist-relative + scale-normalized hand landmarks. (21,3) -> (63,) float32.
    Zeros if the hand was not detected (wrist ~ 0,0,0)."""
    if np.allclose(pts[0], 0.0, atol=1e-6):
        return np.zeros(HAND_DIM, dtype=np.float32)
    centered = pts - pts[0:1, :]                  # wrist -> origin
    ref = np.linalg.norm(centered[9]) + 1e-6      # wrist-to-middle-MCP
    return (centered / ref).astype(np.float32).flatten()


def normalize_pose_landmarks(pts):
    """Shoulder-centered + shoulder-width-scaled pose. (33,3) -> (99,) float32.
    Raw values if shoulders were not detected."""
    l_sh = pts[_SHOULDER_L]
    r_sh = pts[_SHOULDER_R]
    shoulder_dist = np.linalg.norm(l_sh - r_sh)
    if shoulder_dist < 1e-6:
        return pts.astype(np.float32).flatten()
    mid = (l_sh + r_sh) / 2.0
    return ((pts - mid) / shoulder_dist).astype(np.float32).flatten()


def normalize_alphabet_hand(pts):
    """demo.py normalize_landmarks: wrist -> origin, scale by wrist-to-middle-MCP. (21,3) -> (21,3)."""
    pts = pts - pts[0]
    scale = np.linalg.norm(pts[9]) + 1e-6
    return pts / scale


def build_word_frame(pose, left_hand, right_hand):
    """demo.py extract_frame_landmarks, from raw (zero-filled if missing) points. -> (225,) float32."""
    return np.concatenate([
        normalize_pose_landmarks(pose),
        normalize_hand_landmarks(left_hand),
        normalize_hand_landmarks(right_hand),
    ]).astype(np.float32)
```

- [ ] **Step 6: Chạy test để xác nhận pass**

Run: `python -m pytest tests/test_features.py tests/test_resources.py -v`
Expected: 9 passed.

- [ ] **Step 7: Commit**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL"; git add .gitignore "ASLServer~"; git commit -m "feat(asl-server): scaffold server with feature normalization and labels`n`nCo-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```

---

### Task 2: Custom layers + load model

**Files:**
- Create: `ASLServer~/asl_server/layers.py`, `ASLServer~/asl_server/models.py`
- Create: `ASLServer~/tests/conftest.py`
- Test: `ASLServer~/tests/test_models.py`

**Interfaces:**
- Consumes: `resource_path`, `load_labels` (Task 1); `SEQUENCE_LENGTH`, `FEATURE_SIZE`.
- Produces: `class AslModels` với
  - `AslModels.load() -> AslModels` (classmethod, load 2 model + nhãn + warmup)
  - thuộc tính `alphabet_labels: list[str]`, `words_labels: list[str]`
  - `predict_alphabet(pts: ndarray(21,3)) -> ndarray(29,)`
  - `predict_words(seq: ndarray(30,225)) -> ndarray(120,)`
  - pytest fixture `models` (scope session) trong `tests/conftest.py`.

- [ ] **Step 1: Viết test thất bại**

`ASLServer~/tests/conftest.py`:
```python
import pytest


@pytest.fixture(scope="session")
def models():
    from asl_server.models import AslModels
    return AslModels.load()
```

`ASLServer~/tests/test_models.py`:
```python
import numpy as np


def test_alphabet_output_matches_labels(models):
    probs = models.predict_alphabet(np.zeros((21, 3), dtype=np.float32))
    assert probs.shape == (len(models.alphabet_labels),) == (29,)
    np.testing.assert_allclose(probs.sum(), 1.0, atol=1e-3)


def test_words_output_matches_labels(models):
    probs = models.predict_words(np.zeros((30, 225), dtype=np.float32))
    assert probs.shape == (len(models.words_labels),) == (120,)
    np.testing.assert_allclose(probs.sum(), 1.0, atol=1e-3)


def test_custom_layers_registered_with_training_names():
    import keras
    from asl_server import layers  # noqa: F401
    for name in ("NormalizeInput", "DeltaFeatures", "TemporalAttention"):
        assert keras.saving.get_registered_object(f"Custom>{name}") is not None
```

- [ ] **Step 2: Chạy test để xác nhận fail**

Run: `python -m pytest tests/test_models.py -v`
Expected: FAIL — `ModuleNotFoundError: No module named 'asl_server.models'`.

- [ ] **Step 3: Implement**

`ASLServer~/asl_server/layers.py`:
```python
"""Custom layers — copied verbatim from D:\\Do_An\\src\\train_words.py so that
words_cnn.keras loads. Registered names must stay 'Custom>ClassName'."""
import keras


@keras.saving.register_keras_serializable()
class NormalizeInput(keras.layers.Layer):
    """Per-frame z-score normalization — position/scale invariant."""
    def call(self, x):
        mean = keras.ops.mean(x, axis=2, keepdims=True)
        std = keras.ops.std(x, axis=2, keepdims=True) + 1e-6
        return (x - mean) / std

    def get_config(self):
        return super().get_config()


@keras.saving.register_keras_serializable()
class DeltaFeatures(keras.layers.Layer):
    """Append frame-to-frame velocity. (B, T, F) -> (B, T, 2F)"""
    def call(self, x):
        delta = x[:, 1:, :] - x[:, :-1, :]
        pad = keras.ops.zeros_like(x[:, :1, :])
        return keras.ops.concatenate(
            [x, keras.ops.concatenate([pad, delta], axis=1)], axis=-1)

    def get_config(self):
        return super().get_config()


@keras.saving.register_keras_serializable()
class TemporalAttention(keras.layers.Layer):
    """Soft attention over time axis -> fixed-size context vector."""
    def __init__(self, **kwargs):
        super().__init__(**kwargs)
        self.score = keras.layers.Dense(1, use_bias=True)

    def call(self, x):
        w = keras.activations.softmax(self.score(x), axis=1)
        return keras.ops.sum(x * w, axis=1)

    def get_config(self):
        return super().get_config()
```

`ASLServer~/asl_server/models.py`:
```python
import threading

import keras
import numpy as np

from . import layers  # noqa: F401  (registers custom layers before loading)
from .features import FEATURE_SIZE, SEQUENCE_LENGTH
from .resources import load_labels, resource_path


class AslModels:
    """Loaded Keras models, shared by all sessions. Thread-safe predict."""

    def __init__(self, alphabet_model, words_model, alphabet_labels, words_labels):
        self._alphabet = alphabet_model
        self._words = words_model
        self.alphabet_labels = alphabet_labels
        self.words_labels = words_labels
        self._lock = threading.Lock()

    @classmethod
    def load(cls):
        models = cls(
            keras.models.load_model(resource_path("models", "alphabet_cnn.keras")),
            keras.models.load_model(resource_path("models", "words_cnn.keras")),
            load_labels("alphabet"),
            load_labels("words"),
        )
        models._warmup()
        return models

    def predict_alphabet(self, pts):
        return self._run(self._alphabet, np.asarray(pts, dtype=np.float32).reshape(1, 21, 3))

    def predict_words(self, seq):
        x = np.asarray(seq, dtype=np.float32).reshape(1, SEQUENCE_LENGTH, FEATURE_SIZE)
        return self._run(self._words, x)

    def _run(self, model, x):
        # Direct call is much faster than model.predict() for single samples.
        with self._lock:
            out = model(x, training=False)
        return keras.ops.convert_to_numpy(out)[0]

    def _warmup(self):
        self.predict_alphabet(np.zeros((21, 3), dtype=np.float32))
        self.predict_words(np.zeros((SEQUENCE_LENGTH, FEATURE_SIZE), dtype=np.float32))
```

- [ ] **Step 4: Chạy test để xác nhận pass**

Run: `python -m pytest tests/test_models.py -v`
Expected: 3 passed. Nếu load `words_cnn.keras` báo lỗi deserialization thì so lại `layers.py` với `D:\Do_An\src\train_words.py` dòng 27–69.

- [ ] **Step 5: Commit**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL"; git add "ASLServer~"; git commit -m "feat(asl-server): load alphabet and words models with custom layers`n`nCo-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```

---

### Task 3: AslSession — pipeline xử lý frame

**Files:**
- Create: `ASLServer~/asl_server/engine.py`
- Test: `ASLServer~/tests/test_engine.py`

**Interfaces:**
- Consumes: `AslModels` (Task 2); `build_word_frame`, `normalize_alphabet_hand`, `SEQUENCE_LENGTH`, `POSE_COUNT`, `HAND_COUNT` (Task 1).
- Produces:
  - `MODES = ("alphabet", "words")`
  - `class AslSession(models: AslModels)`: property `mode: str`; `set_mode(mode: str) -> None` (ValueError nếu sai; luôn xoá buffer words); `process_jpeg(data: bytes) -> dict` (ValueError nếu JPEG hỏng); `process_bgr(frame: ndarray HxWx3) -> dict`; `close() -> None`.
  - Dict kết quả có đúng các key: `mode: str, label: str|None, confidence: float, hand_present: bool, buffer_fill: int, hands: list[list[[x,y]]], pose: list[[x,y]]|None, latency_ms: float`. Toạ độ chuẩn hoá 0..1 trên frame **đã lật gương**, gốc trên-trái.

- [ ] **Step 1: Viết test thất bại**

`ASLServer~/tests/test_engine.py`:
```python
import os

import cv2
import numpy as np
import pytest

from asl_server.engine import AslSession

ALPHABET_TEST_DIR = r"D:\Do_An\Data\alphabet\asl_alphabet_test\asl_alphabet_test"
BLACK = np.zeros((480, 640, 3), dtype=np.uint8)
RESULT_KEYS = {"mode", "label", "confidence", "hand_present", "buffer_fill",
               "hands", "pose", "latency_ms"}


@pytest.fixture
def session(models):
    s = AslSession(models)
    yield s
    s.close()


def test_default_mode_is_alphabet(session):
    assert session.mode == "alphabet"


def test_blank_frame_alphabet_is_nothing(session):
    r = session.process_bgr(BLACK)
    assert set(r) == RESULT_KEYS
    assert r["mode"] == "alphabet"
    assert r["label"] == "nothing" and r["confidence"] == 1.0
    assert r["hand_present"] is False and r["hands"] == [] and r["pose"] is None


@pytest.mark.parametrize("letter", ["A", "B", "L", "W", "Y"])
def test_alphabet_real_images(session, letter):
    path = os.path.join(ALPHABET_TEST_DIR, f"{letter}_test.jpg")
    if not os.path.exists(path):
        pytest.skip("alphabet test images not available")
    r = session.process_bgr(cv2.imread(path))
    assert r["hand_present"] is True
    assert len(r["hands"]) == 1 and len(r["hands"][0]) == 21
    assert r["label"] == letter, f"predicted {r['label']} ({r['confidence']:.2f})"


def test_words_buffer_fills_then_predicts(session, models):
    session.set_mode("words")
    for i in range(1, 30):
        r = session.process_bgr(BLACK)
        assert r["mode"] == "words" and r["label"] is None and r["buffer_fill"] == i
    r = session.process_bgr(BLACK)
    assert r["buffer_fill"] == 30
    assert r["label"] in models.words_labels
    assert 0.0 <= r["confidence"] <= 1.0


def test_set_mode_clears_words_buffer(session):
    session.set_mode("words")
    for _ in range(5):
        session.process_bgr(BLACK)
    session.set_mode("alphabet")
    session.set_mode("words")
    assert session.process_bgr(BLACK)["buffer_fill"] == 1


def test_set_mode_rejects_unknown(session):
    with pytest.raises(ValueError):
        session.set_mode("numbers")


def test_process_jpeg_roundtrip(session):
    ok, buf = cv2.imencode(".jpg", BLACK)
    assert ok
    assert session.process_jpeg(buf.tobytes())["label"] == "nothing"


def test_process_jpeg_rejects_garbage(session):
    with pytest.raises(ValueError):
        session.process_jpeg(b"definitely not a jpeg")
```

- [ ] **Step 2: Chạy test để xác nhận fail**

Run: `python -m pytest tests/test_engine.py -v`
Expected: FAIL — `ModuleNotFoundError: No module named 'asl_server.engine'`.

- [ ] **Step 3: Implement**

`ASLServer~/asl_server/engine.py`:
```python
"""Per-connection frame pipeline. Reproduces D:\\Do_An\\src\\demo.py exactly,
except that only the detector of the active mode runs."""
import time
from collections import deque

import cv2
import mediapipe as mp
import numpy as np

from .features import (HAND_COUNT, POSE_COUNT, SEQUENCE_LENGTH,
                       build_word_frame, normalize_alphabet_hand)

MODES = ("alphabet", "words")


def _points(landmarks, count):
    if landmarks is None:
        return np.zeros((count, 3), dtype=np.float32)
    return np.array([[lm.x, lm.y, lm.z] for lm in landmarks.landmark], dtype=np.float32)


def _xy(landmarks):
    return [[round(lm.x, 4), round(lm.y, 4)] for lm in landmarks.landmark]


def _result(mode, label, confidence, hand_present, buffer_fill, hands, pose):
    return {
        "mode": mode,
        "label": label,
        "confidence": round(float(confidence), 4),
        "hand_present": hand_present,
        "buffer_fill": buffer_fill,
        "hands": hands,
        "pose": pose,
    }


class AslSession:
    def __init__(self, models):
        self._models = models
        self._mode = "alphabet"
        self._buffer = deque(maxlen=SEQUENCE_LENGTH)
        self._hands = None
        self._holistic = None

    @property
    def mode(self):
        return self._mode

    def set_mode(self, mode):
        if mode not in MODES:
            raise ValueError(f"unknown mode: {mode}")
        self._mode = mode
        self._buffer.clear()

    def process_jpeg(self, data):
        frame = cv2.imdecode(np.frombuffer(data, dtype=np.uint8), cv2.IMREAD_COLOR)
        if frame is None:
            raise ValueError("invalid JPEG frame")
        return self.process_bgr(frame)

    def process_bgr(self, frame):
        start = time.perf_counter()
        frame = cv2.flip(frame, 1)  # demo.py processes the mirrored (selfie) frame
        rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
        if self._mode == "alphabet":
            result = self._process_alphabet(rgb)
        else:
            result = self._process_words(rgb)
        result["latency_ms"] = round((time.perf_counter() - start) * 1000.0, 1)
        return result

    def _process_alphabet(self, rgb):
        if self._hands is None:
            self._hands = mp.solutions.hands.Hands(max_num_hands=1, min_detection_confidence=0.5)
        res = self._hands.process(rgb)
        if not res.multi_hand_landmarks:
            # No hand -> 'nothing' directly, without running the model (as in demo.py)
            return _result("alphabet", "nothing", 1.0, False, 0, [], None)

        hand = res.multi_hand_landmarks[0]
        pts = np.array([[lm.x, lm.y, lm.z] for lm in hand.landmark])
        if res.multi_handedness[0].classification[0].label == "Left":
            pts[:, 0] = 1.0 - pts[:, 0]  # mirror to match right-hand training data
        probs = self._models.predict_alphabet(normalize_alphabet_hand(pts))
        idx = int(np.argmax(probs))
        return _result("alphabet", self._models.alphabet_labels[idx], probs[idx],
                       True, 0, [_xy(hand)], None)

    def _process_words(self, rgb):
        if self._holistic is None:
            self._holistic = mp.solutions.holistic.Holistic(
                min_detection_confidence=0.5, min_tracking_confidence=0.5)
        res = self._holistic.process(rgb)
        self._buffer.append(build_word_frame(
            _points(res.pose_landmarks, POSE_COUNT),
            _points(res.left_hand_landmarks, HAND_COUNT),
            _points(res.right_hand_landmarks, HAND_COUNT),
        ))

        hands = [_xy(h) for h in (res.left_hand_landmarks, res.right_hand_landmarks) if h]
        pose = _xy(res.pose_landmarks) if res.pose_landmarks else None
        fill = len(self._buffer)
        if fill < SEQUENCE_LENGTH:
            return _result("words", None, 0.0, bool(hands), fill, hands, pose)

        probs = self._models.predict_words(np.stack(self._buffer))
        idx = int(np.argmax(probs))
        return _result("words", self._models.words_labels[idx], probs[idx],
                       bool(hands), fill, hands, pose)

    def close(self):
        for detector in (self._hands, self._holistic):
            if detector is not None:
                detector.close()
        self._hands = self._holistic = None
```

- [ ] **Step 4: Chạy test để xác nhận pass**

Run: `python -m pytest tests/test_engine.py -v`
Expected: 12 passed. Nếu một chữ trong `test_alphabet_real_images` sai hoặc không phát hiện được tay: chạy lại chữ đó với `process_bgr(cv2.flip(img, 1))`. Nếu vẫn sai thì thay chữ đó bằng chữ khác đạt (ghi chú lý do trong commit). **Không** sửa pipeline cho khớp ảnh test, vì pipeline phải giống `demo.py`.

- [ ] **Step 5: Commit**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL"; git add "ASLServer~"; git commit -m "feat(asl-server): frame pipeline for alphabet and words modes`n`nCo-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```

---

### Task 4: Protocol + WebSocket server + watchdog

**Files:**
- Create: `ASLServer~/asl_server/protocol.py`, `ASLServer~/asl_server/server.py`, `ASLServer~/run_server.py`, `ASLServer~/tools/smoke_client.py`
- Test: `ASLServer~/tests/test_protocol.py`, `ASLServer~/tests/test_server.py`

**Interfaces:**
- Consumes: `AslModels`, `AslSession`, `MODES`.
- Produces:
  - `protocol.PROTOCOL_VERSION = 1`; `hello_message(models) -> str`; `result_message(result: dict) -> str`; `error_message(message: str) -> str`; `parse_command(text: str) -> dict` (trả `{"type": "set_mode", "mode": ...}`, ValueError nếu không hợp lệ).
  - `server.is_process_alive(pid: int) -> bool`; `async run_server(host, port, models, parent_pid=None, ready_callback=None, stop_event=None)`; `main(argv=None)`.
  - CLI: `python -m asl_server.server --port <p> [--host 127.0.0.1] [--parent-pid <pid>]`, in `ASL_SERVER_READY port=<p>` khi sẵn sàng.

- [ ] **Step 1: Viết test thất bại**

`ASLServer~/tests/test_protocol.py`:
```python
import json

import pytest

from asl_server import protocol


class _FakeModels:
    alphabet_labels = ["A", "B"]
    words_labels = ["Hello"]


def test_hello_message():
    msg = json.loads(protocol.hello_message(_FakeModels()))
    assert msg == {"type": "hello", "protocol": 1,
                   "labels": {"alphabet": ["A", "B"], "words": ["Hello"]},
                   "sequence_length": 30}


def test_result_message_adds_type():
    msg = json.loads(protocol.result_message({"mode": "alphabet", "label": "A"}))
    assert msg == {"type": "result", "mode": "alphabet", "label": "A"}


def test_error_message():
    assert json.loads(protocol.error_message("boom")) == {"type": "error", "message": "boom"}


def test_parse_set_mode():
    assert protocol.parse_command('{"type":"set_mode","mode":"words"}') == \
        {"type": "set_mode", "mode": "words"}


@pytest.mark.parametrize("text", [
    "not json",
    '["set_mode"]',
    '{"type":"reboot"}',
    '{"type":"set_mode","mode":"numbers"}',
    '{"type":"set_mode"}',
])
def test_parse_rejects_invalid(text):
    with pytest.raises(ValueError):
        protocol.parse_command(text)
```

`ASLServer~/tests/test_server.py`:
```python
import asyncio
import json
import os
import subprocess
import sys
import threading

import cv2
import numpy as np
import pytest
from websockets.sync.client import connect

from asl_server.server import is_process_alive, run_server

_, _BLACK_JPEG = cv2.imencode(".jpg", np.zeros((480, 640, 3), dtype=np.uint8))
BLACK_JPEG = _BLACK_JPEG.tobytes()


@pytest.fixture(scope="module")
def server_url(models):
    ready = threading.Event()
    holder = {}
    loop = asyncio.new_event_loop()
    stop = asyncio.Event()

    def on_ready(port):
        holder["port"] = port
        ready.set()

    def run():
        asyncio.set_event_loop(loop)
        loop.run_until_complete(run_server("127.0.0.1", 0, models,
                                           ready_callback=on_ready, stop_event=stop))

    thread = threading.Thread(target=run, daemon=True)
    thread.start()
    assert ready.wait(30), "server did not start"
    yield f"ws://127.0.0.1:{holder['port']}"
    loop.call_soon_threadsafe(stop.set)
    thread.join(10)


def _recv(ws):
    return json.loads(ws.recv(timeout=10))


def test_hello_on_connect(server_url):
    with connect(server_url) as ws:
        hello = _recv(ws)
        assert hello["type"] == "hello" and hello["protocol"] == 1
        assert len(hello["labels"]["alphabet"]) == 29
        assert len(hello["labels"]["words"]) == 120


def test_frame_returns_result(server_url):
    with connect(server_url) as ws:
        _recv(ws)
        ws.send(BLACK_JPEG)
        r = _recv(ws)
        assert r["type"] == "result" and r["mode"] == "alphabet" and r["label"] == "nothing"


def test_set_mode_words(server_url):
    with connect(server_url) as ws:
        _recv(ws)
        ws.send(json.dumps({"type": "set_mode", "mode": "words"}))
        ws.send(BLACK_JPEG)
        r = _recv(ws)
        assert r["mode"] == "words" and r["buffer_fill"] == 1


def test_bad_frame_returns_error_and_keeps_connection(server_url):
    with connect(server_url) as ws:
        _recv(ws)
        ws.send(b"garbage")
        assert _recv(ws)["type"] == "error"
        ws.send(BLACK_JPEG)
        assert _recv(ws)["type"] == "result"


def test_bad_command_returns_error(server_url):
    with connect(server_url) as ws:
        _recv(ws)
        ws.send('{"type":"reboot"}')
        assert _recv(ws)["type"] == "error"


def test_is_process_alive():
    assert is_process_alive(os.getpid())
    child = subprocess.Popen([sys.executable, "-c", "pass"])
    child.wait()
    assert not is_process_alive(child.pid)
```

- [ ] **Step 2: Chạy test để xác nhận fail**

Run: `python -m pytest tests/test_protocol.py tests/test_server.py -v`
Expected: FAIL — `ImportError: cannot import name 'protocol'` / `No module named 'asl_server.server'`.

- [ ] **Step 3: Implement protocol**

`ASLServer~/asl_server/protocol.py`:
```python
import json

from .engine import MODES
from .features import SEQUENCE_LENGTH

PROTOCOL_VERSION = 1


def hello_message(models):
    return json.dumps({
        "type": "hello",
        "protocol": PROTOCOL_VERSION,
        "labels": {"alphabet": list(models.alphabet_labels),
                   "words": list(models.words_labels)},
        "sequence_length": SEQUENCE_LENGTH,
    })


def result_message(result):
    return json.dumps({"type": "result", **result})


def error_message(message):
    return json.dumps({"type": "error", "message": message})


def parse_command(text):
    try:
        msg = json.loads(text)
    except json.JSONDecodeError as e:
        raise ValueError(f"invalid JSON: {e}") from e
    if not isinstance(msg, dict):
        raise ValueError("command must be a JSON object")
    if msg.get("type") != "set_mode":
        raise ValueError(f"unknown command: {msg.get('type')}")
    if msg.get("mode") not in MODES:
        raise ValueError(f"unknown mode: {msg.get('mode')}")
    return {"type": "set_mode", "mode": msg["mode"]}
```

- [ ] **Step 4: Implement server**

`ASLServer~/asl_server/server.py`:
```python
import argparse
import asyncio
import ctypes
import functools
import os
import sys

from websockets.asyncio.server import serve
from websockets.exceptions import ConnectionClosed

from . import protocol
from .engine import AslSession
from .models import AslModels


def is_process_alive(pid):
    if sys.platform != "win32":
        try:
            os.kill(pid, 0)
            return True
        except OSError:
            return False
    PROCESS_QUERY_LIMITED_INFORMATION = 0x1000
    STILL_ACTIVE = 259
    kernel32 = ctypes.windll.kernel32
    handle = kernel32.OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, False, pid)
    if not handle:
        return False
    try:
        code = ctypes.c_ulong()
        if not kernel32.GetExitCodeProcess(handle, ctypes.byref(code)):
            return False
        return code.value == STILL_ACTIVE
    finally:
        kernel32.CloseHandle(handle)


async def _handle(connection, models):
    session = AslSession(models)
    try:
        await connection.send(protocol.hello_message(models))
        # Messages are handled one at a time, so a set_mode never races a frame.
        async for message in connection:
            try:
                if isinstance(message, (bytes, bytearray)):
                    result = await asyncio.to_thread(session.process_jpeg, bytes(message))
                    await connection.send(protocol.result_message(result))
                else:
                    session.set_mode(protocol.parse_command(message)["mode"])
            except ValueError as e:
                await connection.send(protocol.error_message(str(e)))
    except ConnectionClosed:
        pass
    finally:
        session.close()


async def _watch_parent(pid, stop):
    while not stop.is_set():
        if not is_process_alive(pid):
            print(f"Parent process {pid} exited, shutting down.", flush=True)
            stop.set()
            return
        await asyncio.sleep(2)


async def run_server(host, port, models, parent_pid=None, ready_callback=None, stop_event=None):
    stop = stop_event or asyncio.Event()
    handler = functools.partial(_handle, models=models)
    async with serve(handler, host, port, max_size=4 * 1024 * 1024) as server:
        actual_port = next(iter(server.sockets)).getsockname()[1]
        print(f"ASL_SERVER_READY port={actual_port}", flush=True)
        if ready_callback:
            ready_callback(actual_port)
        watchdog = asyncio.create_task(_watch_parent(parent_pid, stop)) if parent_pid else None
        await stop.wait()
        if watchdog:
            watchdog.cancel()


def main(argv=None):
    parser = argparse.ArgumentParser(description="ASL recognition server for Unity")
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", type=int, default=8765)
    parser.add_argument("--parent-pid", type=int, default=None)
    args = parser.parse_args(argv)

    print("Loading models...", flush=True)
    models = AslModels.load()
    try:
        asyncio.run(run_server(args.host, args.port, models, parent_pid=args.parent_pid))
    except KeyboardInterrupt:
        pass


if __name__ == "__main__":
    main()
```

`ASLServer~/run_server.py` (entry point cho PyInstaller):
```python
from asl_server.server import main

if __name__ == "__main__":
    main()
```

`ASLServer~/tools/smoke_client.py`:
```python
"""Manual check: python tools/smoke_client.py ws://127.0.0.1:8765"""
import json
import sys

import cv2
import numpy as np
from websockets.sync.client import connect

url = sys.argv[1] if len(sys.argv) > 1 else "ws://127.0.0.1:8765"
with connect(url, open_timeout=30) as ws:
    hello = json.loads(ws.recv(timeout=10))
    print("hello:", hello["protocol"], len(hello["labels"]["alphabet"]), len(hello["labels"]["words"]))
    _, jpeg = cv2.imencode(".jpg", np.zeros((480, 640, 3), dtype=np.uint8))
    ws.send(jpeg.tobytes())
    print("result:", json.loads(ws.recv(timeout=30)))
```

- [ ] **Step 5: Chạy toàn bộ test**

Run: `python -m pytest -v`
Expected: toàn bộ pass (9 + 3 + 12 + 9 + 6 = 39 passed).

- [ ] **Step 6: Kiểm tra CLI thủ công**

Terminal 1: `python -m asl_server.server --port 8765`. Expected: in `Loading models...` rồi `ASL_SERVER_READY port=8765`.
Terminal 2: `python tools/smoke_client.py`. Expected: `hello: 1 29 120` và `result: {... 'label': 'nothing' ...}`.
Dừng terminal 1 bằng Ctrl+C.

- [ ] **Step 7: Commit**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL"; git add "ASLServer~"; git commit -m "feat(asl-server): websocket server, protocol v1 and parent watchdog`n`nCo-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```

---

### Task 5: Đóng gói server bằng PyInstaller

**Files:**
- Create: `ASLServer~/asl_server.spec`, `ASLServer~/build.ps1`

**Interfaces:**
- Consumes: `run_server.py`, `models/`, `labels/`.
- Produces: `ASLServer~/dist/asl_server/asl_server.exe` (onedir), cùng CLI như `python -m asl_server.server`. Task 13 và Task 14 dùng đúng đường dẫn này.

- [ ] **Step 1: Viết spec PyInstaller**

`ASLServer~/asl_server.spec`:
```python
# -*- mode: python ; coding: utf-8 -*-
from PyInstaller.utils.hooks import collect_data_files, collect_submodules

datas = collect_data_files("mediapipe") + [("models", "models"), ("labels", "labels")]
hiddenimports = collect_submodules("keras") + ["asl_server.layers"]

a = Analysis(
    ["run_server.py"],
    pathex=["."],
    datas=datas,
    hiddenimports=hiddenimports,
    # tensorflow is installed in this env but not needed at runtime (keras uses torch).
    excludes=["tensorflow", "tensorboard", "pandas", "sklearn", "seaborn",
              "IPython", "jupyter", "pytest", "tkinter"],
    noarchive=False,
)
pyz = PYZ(a.pure)
exe = EXE(pyz, a.scripts, [], exclude_binaries=True, name="asl_server", console=True)
coll = COLLECT(exe, a.binaries, a.datas, name="asl_server")
```

(Không exclude `matplotlib`: `mediapipe.solutions.drawing_utils` import nó.)

- [ ] **Step 2: Viết script build**

`ASLServer~/build.ps1`:
```powershell
# Builds ASLServer~/dist/asl_server/asl_server.exe (onedir).
# The Unity build hook copies that folder into <Game>_Data/StreamingAssets/ASLServer.
$ErrorActionPreference = 'Stop'
$python = if ($env:ASL_PYTHON) { $env:ASL_PYTHON } else { 'python' }
Push-Location $PSScriptRoot
try {
    & $python -m PyInstaller --noconfirm --clean asl_server.spec
    if ($LASTEXITCODE -ne 0) { throw "PyInstaller failed with exit code $LASTEXITCODE" }
    $exe = Join-Path $PSScriptRoot 'dist\asl_server\asl_server.exe'
    if (-not (Test-Path $exe)) { throw "Build output missing: $exe" }
    $sizeMb = [math]::Round(((Get-ChildItem (Split-Path $exe) -Recurse | Measure-Object Length -Sum).Sum / 1MB), 0)
    Write-Host "Built $exe ($sizeMb MB)"
} finally {
    Pop-Location
}
```

- [ ] **Step 3: Build**

Run: `powershell -ExecutionPolicy Bypass -File "D:\Me\Do_An\Tiny_Swords_ASL\ASLServer~\build.ps1"` (timeout 10 phút)
Expected: `Built ...\dist\asl_server\asl_server.exe (<N> MB)`.

- [ ] **Step 4: Smoke test bản exe**

Terminal 1: `& "D:\Me\Do_An\Tiny_Swords_ASL\ASLServer~\dist\asl_server\asl_server.exe" --port 8766`
Terminal 2: `cd "D:\Me\Do_An\Tiny_Swords_ASL\ASLServer~"; python tools/smoke_client.py ws://127.0.0.1:8766`
Expected: giống Task 4 Step 6 (`hello: 1 29 120`, result có `'label': 'nothing'`).

Nếu exe crash với `ModuleNotFoundError: X`: thêm `"X"` vào `hiddenimports` rồi build lại. Nếu lỗi thiếu file `.tflite`/`.binarypb` của mediapipe: kiểm tra `collect_data_files("mediapipe")`. Nếu lỗi nhắc tới `tensorflow`: bỏ `"tensorflow"` và `"tensorboard"` khỏi `excludes`. Ghi mọi thay đổi vào commit message.

- [ ] **Step 5: Kiểm tra watchdog với exe**

```powershell
$parent = Start-Process powershell -ArgumentList "-NoProfile","-Command","Start-Sleep 15" -PassThru
$srv = Start-Process "D:\Me\Do_An\Tiny_Swords_ASL\ASLServer~\dist\asl_server\asl_server.exe" -ArgumentList "--port","8767","--parent-pid",$parent.Id -PassThru
Start-Sleep 40; $srv.HasExited
```
Expected: `True` (server tự thoát sau khi process cha kết thúc).

- [ ] **Step 6: Commit**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL"; git add "ASLServer~/asl_server.spec" "ASLServer~/build.ps1"; git commit -m "build(asl-server): PyInstaller onedir packaging`n`nCo-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```

---

## Phần B — Unity

### Task 6: Assembly definitions, kiểu dữ liệu cốt lõi, AslProtocol

**Files:**
- Create: `Assets/_GAME/ASLRecognition/ASL.Runtime.asmdef`
- Create: `Assets/_GAME/ASLRecognition/Runtime/AslMode.cs`, `AslConnectionState.cs`, `AslSign.cs`, `AslPrediction.cs`, `AslHello.cs`, `AslServerMessage.cs`, `AslProtocol.cs`
- Create: `Assets/_GAME/ASLRecognition/Tests/Editor/ASL.Tests.Editor.asmdef`
- Test: `Assets/_GAME/ASLRecognition/Tests/Editor/AslProtocolTests.cs`

**Interfaces:**
- Produces (namespace `AslRecognition`):
  - `enum AslMode { Alphabet, Words }`; `static class AslModeExtensions { string ToWire(this AslMode); bool TryParseWire(string, out AslMode) }`
  - `enum AslConnectionState { Stopped, Starting, Connecting, Connected, Error }`
  - `readonly struct AslSign(string label, float confidence, AslMode mode, float time)` với field `Label, Confidence, Mode, Time`; `ToString()` → `"Alphabet: A (0.97)"`
  - `sealed class AslPrediction`: `Mode, Label (string|null), Confidence, HandPresent, BufferFill, Hands (IReadOnlyList<Vector2[]>, không bao giờ null), Pose (Vector2[]|null), LatencyMs`
  - `sealed class AslHello`: `Protocol, AlphabetLabels, WordsLabels (IReadOnlyList<string>), SequenceLength`
  - `enum AslMessageType { Hello, Result, Error }`; `sealed class AslServerMessage`: `Type, Hello, Prediction, Error`
  - `static class AslProtocol`: `const int Version = 1`; `string SetModeCommand(AslMode)`; `AslServerMessage Parse(string json)` (ném `FormatException` nếu JSON/type/mode không hợp lệ)

- [ ] **Step 1: Tạo asmdef**

`Assets/_GAME/ASLRecognition/ASL.Runtime.asmdef` (bao cả `Runtime/` và `UI/`):
```json
{
    "name": "ASL.Runtime",
    "rootNamespace": "AslRecognition",
    "references": [
        "UnityEngine.UI",
        "Unity.TextMeshPro"
    ],
    "includePlatforms": [],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": true,
    "precompiledReferences": [
        "Newtonsoft.Json.dll"
    ],
    "autoReferenced": true,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
```

`Assets/_GAME/ASLRecognition/Tests/Editor/ASL.Tests.Editor.asmdef`:
```json
{
    "name": "ASL.Tests.Editor",
    "rootNamespace": "AslRecognition.Tests",
    "references": [
        "ASL.Runtime",
        "UnityEngine.TestRunner",
        "UnityEditor.TestRunner"
    ],
    "includePlatforms": [
        "Editor"
    ],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": true,
    "precompiledReferences": [
        "nunit.framework.dll",
        "Newtonsoft.Json.dll"
    ],
    "autoReferenced": false,
    "defineConstraints": [
        "UNITY_INCLUDE_TESTS"
    ],
    "versionDefines": [],
    "noEngineReferences": false
}
```

- [ ] **Step 2: Viết test thất bại**

`Assets/_GAME/ASLRecognition/Tests/Editor/AslProtocolTests.cs`:
```csharp
using System;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace AslRecognition.Tests
{
    public class AslProtocolTests
    {
        [Test]
        public void SetModeCommand_Words()
        {
            var json = JObject.Parse(AslProtocol.SetModeCommand(AslMode.Words));
            Assert.AreEqual("set_mode", (string)json["type"]);
            Assert.AreEqual("words", (string)json["mode"]);
        }

        [Test]
        public void Parse_Hello()
        {
            var msg = AslProtocol.Parse(
                "{\"type\":\"hello\",\"protocol\":1,\"labels\":{\"alphabet\":[\"A\",\"B\"],\"words\":[\"Hello\"]},\"sequence_length\":30}");
            Assert.AreEqual(AslMessageType.Hello, msg.Type);
            Assert.AreEqual(1, msg.Hello.Protocol);
            CollectionAssert.AreEqual(new[] { "A", "B" }, msg.Hello.AlphabetLabels);
            CollectionAssert.AreEqual(new[] { "Hello" }, msg.Hello.WordsLabels);
            Assert.AreEqual(30, msg.Hello.SequenceLength);
        }

        [Test]
        public void Parse_AlphabetResult()
        {
            var msg = AslProtocol.Parse(
                "{\"type\":\"result\",\"mode\":\"alphabet\",\"label\":\"A\",\"confidence\":0.97,\"hand_present\":true," +
                "\"buffer_fill\":0,\"hands\":[[[0.1,0.2],[0.3,0.4]]],\"pose\":null,\"latency_ms\":35.5}");
            Assert.AreEqual(AslMessageType.Result, msg.Type);
            var p = msg.Prediction;
            Assert.AreEqual(AslMode.Alphabet, p.Mode);
            Assert.AreEqual("A", p.Label);
            Assert.AreEqual(0.97f, p.Confidence, 1e-5f);
            Assert.IsTrue(p.HandPresent);
            Assert.AreEqual(1, p.Hands.Count);
            Assert.AreEqual(0.3f, p.Hands[0][1].x, 1e-5f);
            Assert.AreEqual(0.4f, p.Hands[0][1].y, 1e-5f);
            Assert.IsNull(p.Pose);
            Assert.AreEqual(35.5f, p.LatencyMs, 1e-4f);
        }

        [Test]
        public void Parse_WordsResult_NullLabelWithPose()
        {
            var msg = AslProtocol.Parse(
                "{\"type\":\"result\",\"mode\":\"words\",\"label\":null,\"confidence\":0.0,\"hand_present\":false," +
                "\"buffer_fill\":12,\"hands\":[],\"pose\":[[0.5,0.5]],\"latency_ms\":40}");
            var p = msg.Prediction;
            Assert.AreEqual(AslMode.Words, p.Mode);
            Assert.IsNull(p.Label);
            Assert.AreEqual(12, p.BufferFill);
            Assert.AreEqual(0, p.Hands.Count);
            Assert.AreEqual(1, p.Pose.Length);
        }

        [Test]
        public void Parse_ResultWithoutOptionalKeys()
        {
            var p = AslProtocol.Parse(
                "{\"type\":\"result\",\"mode\":\"alphabet\",\"label\":\"B\",\"confidence\":0.5}").Prediction;
            Assert.AreEqual(0, p.Hands.Count);
            Assert.IsNull(p.Pose);
            Assert.IsFalse(p.HandPresent);
        }

        [Test]
        public void Parse_Error()
        {
            var msg = AslProtocol.Parse("{\"type\":\"error\",\"message\":\"invalid JPEG frame\"}");
            Assert.AreEqual(AslMessageType.Error, msg.Type);
            Assert.AreEqual("invalid JPEG frame", msg.Error);
        }

        [TestCase("not json")]
        [TestCase("[1,2]")]
        [TestCase("{\"type\":\"reboot\"}")]
        [TestCase("{\"type\":\"result\",\"mode\":\"numbers\",\"label\":\"A\",\"confidence\":1}")]
        public void Parse_Invalid_Throws(string json)
        {
            Assert.Throws<FormatException>(() => AslProtocol.Parse(json));
        }
    }
}
```

- [ ] **Step 3: Kiểm tra test fail**

Làm theo mục **Kiểm tra compile Unity** trong Global Constraints.
Expected: lỗi compile `CS0103`/`CS0246` (`AslProtocol`, `AslMode`... không tồn tại). Đây là trạng thái "fail" của C#.

- [ ] **Step 4: Implement các kiểu dữ liệu**

`Runtime/AslMode.cs`:
```csharp
namespace AslRecognition
{
    public enum AslMode
    {
        Alphabet,
        Words
    }

    public static class AslModeExtensions
    {
        public static string ToWire(this AslMode mode) => mode == AslMode.Alphabet ? "alphabet" : "words";

        public static bool TryParseWire(string value, out AslMode mode)
        {
            switch (value)
            {
                case "alphabet": mode = AslMode.Alphabet; return true;
                case "words": mode = AslMode.Words; return true;
                default: mode = default; return false;
            }
        }
    }
}
```

`Runtime/AslConnectionState.cs`:
```csharp
namespace AslRecognition
{
    public enum AslConnectionState
    {
        Stopped,
        Starting,
        Connecting,
        Connected,
        Error
    }
}
```

`Runtime/AslSign.cs`:
```csharp
namespace AslRecognition
{
    /// <summary>A stable, recognized sign — what gameplay code should react to.</summary>
    public readonly struct AslSign
    {
        public readonly string Label;
        public readonly float Confidence;
        public readonly AslMode Mode;
        public readonly float Time;

        public AslSign(string label, float confidence, AslMode mode, float time)
        {
            Label = label;
            Confidence = confidence;
            Mode = mode;
            Time = time;
        }

        public override string ToString() => $"{Mode}: {Label} ({Confidence:0.00})";
    }
}
```

`Runtime/AslPrediction.cs`:
```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AslRecognition
{
    /// <summary>Raw per-frame result from the backend. Landmark coordinates are
    /// normalized 0..1 on the mirrored frame, origin top-left.</summary>
    public sealed class AslPrediction
    {
        public AslMode Mode { get; }
        public string Label { get; }
        public float Confidence { get; }
        public bool HandPresent { get; }
        public int BufferFill { get; }
        public IReadOnlyList<Vector2[]> Hands { get; }
        public Vector2[] Pose { get; }
        public float LatencyMs { get; }

        public AslPrediction(AslMode mode, string label, float confidence, bool handPresent, int bufferFill,
            IReadOnlyList<Vector2[]> hands, Vector2[] pose, float latencyMs)
        {
            Mode = mode;
            Label = label;
            Confidence = confidence;
            HandPresent = handPresent;
            BufferFill = bufferFill;
            Hands = hands ?? Array.Empty<Vector2[]>();
            Pose = pose;
            LatencyMs = latencyMs;
        }
    }
}
```

`Runtime/AslHello.cs`:
```csharp
using System.Collections.Generic;

namespace AslRecognition
{
    public sealed class AslHello
    {
        public int Protocol { get; }
        public IReadOnlyList<string> AlphabetLabels { get; }
        public IReadOnlyList<string> WordsLabels { get; }
        public int SequenceLength { get; }

        public AslHello(int protocol, IReadOnlyList<string> alphabetLabels, IReadOnlyList<string> wordsLabels,
            int sequenceLength)
        {
            Protocol = protocol;
            AlphabetLabels = alphabetLabels;
            WordsLabels = wordsLabels;
            SequenceLength = sequenceLength;
        }
    }
}
```

`Runtime/AslServerMessage.cs`:
```csharp
namespace AslRecognition
{
    public enum AslMessageType
    {
        Hello,
        Result,
        Error
    }

    public sealed class AslServerMessage
    {
        public AslMessageType Type { get; }
        public AslHello Hello { get; }
        public AslPrediction Prediction { get; }
        public string Error { get; }

        private AslServerMessage(AslMessageType type, AslHello hello, AslPrediction prediction, string error)
        {
            Type = type;
            Hello = hello;
            Prediction = prediction;
            Error = error;
        }

        public static AslServerMessage ForHello(AslHello hello) =>
            new AslServerMessage(AslMessageType.Hello, hello, null, null);

        public static AslServerMessage ForResult(AslPrediction prediction) =>
            new AslServerMessage(AslMessageType.Result, null, prediction, null);

        public static AslServerMessage ForError(string error) =>
            new AslServerMessage(AslMessageType.Error, null, null, error);
    }
}
```

`Runtime/AslProtocol.cs`:
```csharp
using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace AslRecognition
{
    /// <summary>Wire format v1 shared with ASLServer~/asl_server/protocol.py.</summary>
    public static class AslProtocol
    {
        public const int Version = 1;

        public static string SetModeCommand(AslMode mode) =>
            new JObject { ["type"] = "set_mode", ["mode"] = mode.ToWire() }.ToString(Formatting.None);

        public static AslServerMessage Parse(string json)
        {
            JObject obj;
            try
            {
                obj = JObject.Parse(json);
            }
            catch (JsonReaderException e)
            {
                throw new FormatException($"Invalid server message: {e.Message}", e);
            }

            switch ((string)obj["type"])
            {
                case "hello":
                    var labels = obj["labels"];
                    return AslServerMessage.ForHello(new AslHello(
                        (int)obj["protocol"],
                        labels["alphabet"].Values<string>().ToArray(),
                        labels["words"].Values<string>().ToArray(),
                        (int?)obj["sequence_length"] ?? 30));
                case "result":
                    return AslServerMessage.ForResult(ParsePrediction(obj));
                case "error":
                    return AslServerMessage.ForError((string)obj["message"]);
                default:
                    throw new FormatException($"Unknown server message type: {obj["type"]}");
            }
        }

        private static AslPrediction ParsePrediction(JObject obj)
        {
            if (!AslModeExtensions.TryParseWire((string)obj["mode"], out var mode))
                throw new FormatException($"Unknown mode: {obj["mode"]}");

            var hands = obj["hands"] is JArray handArray
                ? handArray.Select(ParsePoints).ToArray()
                : Array.Empty<Vector2[]>();
            var pose = obj["pose"] is JArray poseArray ? ParsePoints(poseArray) : null;

            return new AslPrediction(
                mode,
                (string)obj["label"],
                (float?)obj["confidence"] ?? 0f,
                (bool?)obj["hand_present"] ?? false,
                (int?)obj["buffer_fill"] ?? 0,
                hands,
                pose,
                (float?)obj["latency_ms"] ?? 0f);
        }

        private static Vector2[] ParsePoints(JToken points) =>
            points.Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
    }
}
```

`JObject.Parse("[1,2]")` ném `JsonReaderException`, nên được chuyển thành `FormatException`.

- [ ] **Step 5: Chạy test để xác nhận pass**

Làm theo mục **Chạy test Unity** trong Global Constraints.
Expected: `AslProtocolTests` 10 passed (6 test + 4 TestCase). Exit code 0.

- [ ] **Step 6: Commit**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL"; git add "Assets/_GAME/ASLRecognition"; git commit -m "feat(asl-unity): core types and protocol v1 parser`n`nCo-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```
(`git add` cả thư mục để lấy luôn các file `.meta` do Unity sinh ra.)

---

### Task 7: SignStabilizer

**Files:**
- Create: `Assets/_GAME/ASLRecognition/Runtime/SignStabilizer.cs`
- Test: `Assets/_GAME/ASLRecognition/Tests/Editor/SignStabilizerTests.cs`

**Interfaces:**
- Produces:
  - `[Serializable] sealed class StabilizerSettings { float minConfidence; int stableFrames; string[] ignoredLabels; static StabilizerSettings AlphabetDefaults(); static StabilizerSettings WordsDefaults(); }`. Mặc định: Alphabet (0.8, 8, `{"nothing"}`), Words (0.6, 6, rỗng).
  - `sealed class SignStabilizer(StabilizerSettings)`: `bool Push(string label, float confidence, bool handPresent, out string stableLabel, out float averageConfidence)`; `void Reset()`.

- [ ] **Step 1: Viết test thất bại**

`Assets/_GAME/ASLRecognition/Tests/Editor/SignStabilizerTests.cs`:
```csharp
using System.Collections.Generic;
using NUnit.Framework;

namespace AslRecognition.Tests
{
    public class SignStabilizerTests
    {
        private static SignStabilizer Create(int stableFrames = 3, float minConfidence = 0.8f) =>
            new SignStabilizer(new StabilizerSettings
            {
                minConfidence = minConfidence,
                stableFrames = stableFrames,
                ignoredLabels = new[] { "nothing" }
            });

        /// <summary>Pushes (label, confidence, handPresent) frames; returns emitted labels in order.</summary>
        private static List<string> Feed(SignStabilizer s, params (string label, float conf, bool hand)[] frames)
        {
            var emitted = new List<string>();
            foreach (var f in frames)
                if (s.Push(f.label, f.conf, f.hand, out var label, out _))
                    emitted.Add(label);
            return emitted;
        }

        private static (string, float, bool)[] Repeat(string label, int count, float conf = 0.9f, bool hand = true)
        {
            var frames = new (string, float, bool)[count];
            for (int i = 0; i < count; i++) frames[i] = (label, conf, hand);
            return frames;
        }

        private static (string, float, bool)[] Concat(params (string, float, bool)[][] parts)
        {
            var all = new List<(string, float, bool)>();
            foreach (var p in parts) all.AddRange(p);
            return all.ToArray();
        }

        [Test]
        public void EmitsOnExactlyTheStableFrame()
        {
            var s = Create();
            Assert.IsFalse(s.Push("A", 0.9f, true, out _, out _));
            Assert.IsFalse(s.Push("A", 0.9f, true, out _, out _));
            Assert.IsTrue(s.Push("A", 0.9f, true, out var label, out var conf));
            Assert.AreEqual("A", label);
            Assert.AreEqual(0.9f, conf, 1e-5f);
        }

        [Test]
        public void AverageConfidenceOverRun()
        {
            var s = Create();
            s.Push("A", 0.8f, true, out _, out _);
            s.Push("A", 0.9f, true, out _, out _);
            Assert.IsTrue(s.Push("A", 1.0f, true, out _, out var conf));
            Assert.AreEqual(0.9f, conf, 1e-5f);
        }

        [Test]
        public void BelowConfidenceNeverEmits() =>
            CollectionAssert.IsEmpty(Feed(Create(), Repeat("A", 10, conf: 0.5f)));

        [Test]
        public void IgnoredLabelNeverEmits() =>
            CollectionAssert.IsEmpty(Feed(Create(), Repeat("nothing", 10, conf: 1f)));

        [Test]
        public void NoHandNeverEmits() =>
            CollectionAssert.IsEmpty(Feed(Create(), Repeat("A", 10, hand: false)));

        [Test]
        public void NullLabelNeverEmits() =>
            CollectionAssert.IsEmpty(Feed(Create(), Repeat(null, 10)));

        [Test]
        public void HeldSignEmitsOnce() =>
            CollectionAssert.AreEqual(new[] { "A" }, Feed(Create(), Repeat("A", 20)));

        [Test]
        public void LoweringHandAllowsSameSignAgain() =>
            CollectionAssert.AreEqual(new[] { "A", "A" },
                Feed(Create(), Concat(Repeat("A", 3), Repeat("A", 1, hand: false), Repeat("A", 3))));

        [Test]
        public void DifferentStableSignUnlocks() =>
            CollectionAssert.AreEqual(new[] { "A", "B", "A" },
                Feed(Create(), Concat(Repeat("A", 3), Repeat("B", 3), Repeat("A", 3))));

        [Test]
        public void SingleFrameFlickerResetsCount() =>
            CollectionAssert.IsEmpty(Feed(Create(), Concat(Repeat("A", 2), Repeat("B", 1), Repeat("A", 2))));

        [Test]
        public void ResetClearsProgressAndLock()
        {
            var s = Create();
            Feed(s, Repeat("A", 3));
            s.Reset();
            CollectionAssert.IsEmpty(Feed(s, Repeat("A", 2)));
            CollectionAssert.AreEqual(new[] { "A" }, Feed(s, Repeat("A", 1)));
        }

        [Test]
        public void Defaults()
        {
            var a = StabilizerSettings.AlphabetDefaults();
            Assert.AreEqual(0.8f, a.minConfidence);
            Assert.AreEqual(8, a.stableFrames);
            CollectionAssert.AreEqual(new[] { "nothing" }, a.ignoredLabels);
            var w = StabilizerSettings.WordsDefaults();
            Assert.AreEqual(0.6f, w.minConfidence);
            Assert.AreEqual(6, w.stableFrames);
            CollectionAssert.IsEmpty(w.ignoredLabels);
        }
    }
}
```

- [ ] **Step 2: Kiểm tra test fail**

Kiểm tra compile Unity. Expected: lỗi `CS0246: The type or namespace name 'SignStabilizer' could not be found`.

- [ ] **Step 3: Implement**

`Runtime/SignStabilizer.cs`:
```csharp
using System;
using UnityEngine;

namespace AslRecognition
{
    [Serializable]
    public sealed class StabilizerSettings
    {
        [Range(0f, 1f)] public float minConfidence = 0.8f;
        [Min(1)] public int stableFrames = 8;
        public string[] ignoredLabels = Array.Empty<string>();

        public static StabilizerSettings AlphabetDefaults() => new StabilizerSettings
        {
            minConfidence = 0.8f, stableFrames = 8, ignoredLabels = new[] { "nothing" }
        };

        public static StabilizerSettings WordsDefaults() => new StabilizerSettings
        {
            minConfidence = 0.6f, stableFrames = 6, ignoredLabels = Array.Empty<string>()
        };
    }

    /// <summary>
    /// Turns a noisy per-frame prediction stream into discrete sign events.
    /// A label is emitted after <c>stableFrames</c> consecutive valid frames, then locked:
    /// holding the sign does not re-emit. The lock is released by an invalid frame
    /// (hand lowered, low confidence, ignored label) or by another label becoming stable.
    /// </summary>
    public sealed class SignStabilizer
    {
        private readonly StabilizerSettings _settings;
        private string _candidate;
        private int _count;
        private float _confidenceSum;
        private string _locked;

        public SignStabilizer(StabilizerSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public bool Push(string label, float confidence, bool handPresent,
            out string stableLabel, out float averageConfidence)
        {
            stableLabel = null;
            averageConfidence = 0f;

            if (!IsValid(label, confidence, handPresent))
            {
                Reset();
                return false;
            }

            if (label != _candidate)
            {
                _candidate = label;
                _count = 0;
                _confidenceSum = 0f;
            }

            _count++;
            _confidenceSum += confidence;

            if (_count < _settings.stableFrames || label == _locked)
                return false;

            _locked = label;
            stableLabel = label;
            averageConfidence = _confidenceSum / _count;
            return true;
        }

        public void Reset()
        {
            _candidate = null;
            _count = 0;
            _confidenceSum = 0f;
            _locked = null;
        }

        private bool IsValid(string label, float confidence, bool handPresent) =>
            handPresent
            && !string.IsNullOrEmpty(label)
            && confidence >= _settings.minConfidence
            && Array.IndexOf(_settings.ignoredLabels, label) < 0;
    }
}
```

- [ ] **Step 4: Chạy test để xác nhận pass**

Chạy test Unity. Expected: `SignStabilizerTests` 12 passed, `AslProtocolTests` vẫn 10 passed. Exit code 0.

- [ ] **Step 5: Commit**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL"; git add "Assets/_GAME/ASLRecognition"; git commit -m "feat(asl-unity): sign stabilizer for stable sign events`n`nCo-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```

---

### Task 8: AslSettings + AslServerLauncher

**Files:**
- Create: `Assets/_GAME/ASLRecognition/Runtime/AslSettings.cs`, `Assets/_GAME/ASLRecognition/Runtime/AslServerLauncher.cs`

**Interfaces:**
- Consumes: `StabilizerSettings` (Task 7).
- Produces:
  - `enum ServerLaunchMode { BundledExe, PythonScript, External }`
  - `sealed class AslSettings : ScriptableObject` với các field public: `editorLaunchMode` (mặc định PythonScript), `playerLaunchMode` (BundledExe), `pythonExecutable` ("python"), `pythonServerDir` ("ASLServer~"), `editorBundledExePath` ("ASLServer~/dist/asl_server/asl_server.exe"), `bundledExeRelativePath` ("ASLServer/asl_server.exe"), `externalPort` (8765), `startupTimeoutSec` (60), `responseTimeoutSec` (5), `cameraDeviceName` (""), `requestedWidth` (640), `requestedHeight` (480), `requestedFps` (30), `targetSendFps` (20), `jpegQuality` (75), `alphabet`, `words` (StabilizerSettings); property `ServerLaunchMode EffectiveLaunchMode`.
  - `sealed class AslServerLauncher : IDisposable`: `int Port`; `bool HasExited` (false ở chế độ External); `void Start(AslSettings settings)` (ném `FileNotFoundException` nếu thiếu exe); `void Stop()`; `Dispose()`.

Task này không có unit test (chỉ bọc `System.Diagnostics.Process`). Việc kiểm chứng nằm ở Task 12 và 13.

- [ ] **Step 1: Implement AslSettings**

`Runtime/AslSettings.cs`:
```csharp
using UnityEngine;

namespace AslRecognition
{
    public enum ServerLaunchMode
    {
        /// <summary>Run the PyInstaller bundle (the only option players have).</summary>
        BundledExe,
        /// <summary>Editor only: run ASLServer~ with a local Python install.</summary>
        PythonScript,
        /// <summary>Do not start anything; connect to a server started by hand on <see cref="AslSettings.externalPort"/>.</summary>
        External
    }

    [CreateAssetMenu(menuName = "ASL/Recognizer Settings", fileName = "AslSettings")]
    public sealed class AslSettings : ScriptableObject
    {
        [Header("Server")]
        public ServerLaunchMode editorLaunchMode = ServerLaunchMode.PythonScript;
        [Tooltip("PythonScript is not available in players and falls back to BundledExe.")]
        public ServerLaunchMode playerLaunchMode = ServerLaunchMode.BundledExe;
        public string pythonExecutable = "python";
        [Tooltip("Relative to the project root.")]
        public string pythonServerDir = "ASLServer~";
        [Tooltip("BundledExe in the Editor. Relative to the project root.")]
        public string editorBundledExePath = "ASLServer~/dist/asl_server/asl_server.exe";
        [Tooltip("BundledExe in players. Relative to StreamingAssets.")]
        public string bundledExeRelativePath = "ASLServer/asl_server.exe";
        public int externalPort = 8765;
        [Min(5f)] public float startupTimeoutSec = 60f;
        [Min(1f)] public float responseTimeoutSec = 5f;

        [Header("Camera")]
        [Tooltip("Empty = first webcam.")]
        public string cameraDeviceName = "";
        public int requestedWidth = 640;
        public int requestedHeight = 480;
        public int requestedFps = 30;
        [Range(1, 30)] public int targetSendFps = 20;
        [Range(30, 100)] public int jpegQuality = 75;

        [Header("Stable sign detection")]
        public StabilizerSettings alphabet = StabilizerSettings.AlphabetDefaults();
        public StabilizerSettings words = StabilizerSettings.WordsDefaults();

        public ServerLaunchMode EffectiveLaunchMode
        {
            get
            {
                if (Application.isEditor) return editorLaunchMode;
                return playerLaunchMode == ServerLaunchMode.PythonScript ? ServerLaunchMode.BundledExe : playerLaunchMode;
            }
        }
    }
}
```

- [ ] **Step 2: Implement AslServerLauncher**

`Runtime/AslServerLauncher.cs`:
```csharp
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace AslRecognition
{
    /// <summary>Starts/stops the Python recognition server process.</summary>
    public sealed class AslServerLauncher : IDisposable
    {
        private Process _process;

        public int Port { get; private set; }

        /// <summary>True once a launched process has died. Always false in External mode.</summary>
        public bool HasExited
        {
            get
            {
                try { return _process != null && _process.HasExited; }
                catch (InvalidOperationException) { return true; }
            }
        }

        public void Start(AslSettings settings)
        {
            Stop();
            var mode = settings.EffectiveLaunchMode;
            if (mode == ServerLaunchMode.External)
            {
                Port = settings.externalPort;
                return;
            }

            Port = FindFreePort();
            string args = $"--port {Port} --parent-pid {Process.GetCurrentProcess().Id}";
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var psi = new ProcessStartInfo
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            if (mode == ServerLaunchMode.PythonScript)
            {
                psi.FileName = settings.pythonExecutable;
                psi.Arguments = "-m asl_server.server " + args;
                psi.WorkingDirectory = Path.Combine(projectRoot, settings.pythonServerDir);
            }
            else
            {
                string exe = Application.isEditor
                    ? Path.Combine(projectRoot, settings.editorBundledExePath)
                    : Path.Combine(Application.streamingAssetsPath, settings.bundledExeRelativePath);
                if (!File.Exists(exe))
                    throw new FileNotFoundException("ASL server executable not found. Run ASLServer~/build.ps1.", exe);
                psi.FileName = exe;
                psi.Arguments = args;
                psi.WorkingDirectory = Path.GetDirectoryName(exe);
            }

            psi.EnvironmentVariables["PYTHONUNBUFFERED"] = "1";
            psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";

            _process = new Process { StartInfo = psi };
            // Debug.Log is thread-safe; these handlers run on thread-pool threads.
            _process.OutputDataReceived += (_, e) => { if (e.Data != null) Debug.Log("[ASLServer] " + e.Data); };
            _process.ErrorDataReceived += (_, e) => { if (e.Data != null) Debug.Log("[ASLServer:stderr] " + e.Data); };
            _process.Start();
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();
            Debug.Log($"[ASL] Started server ({mode}) on port {Port}: {psi.FileName} {psi.Arguments}");
        }

        public void Stop()
        {
            if (_process == null) return;
            try
            {
                if (!_process.HasExited)
                {
                    _process.Kill();
                    _process.WaitForExit(2000);
                }
            }
            catch (InvalidOperationException)
            {
                // Process already gone.
            }
            finally
            {
                _process.Dispose();
                _process = null;
            }
        }

        public void Dispose() => Stop();

        private static int FindFreePort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }
    }
}
```

- [ ] **Step 3: Kiểm tra compile**

Kiểm tra compile Unity. Expected: 0 lỗi. Chạy lại test Unity: 22 passed.

- [ ] **Step 4: Commit**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL"; git add "Assets/_GAME/ASLRecognition"; git commit -m "feat(asl-unity): settings asset and server process launcher`n`nCo-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```

---

### Task 9: IAslBackend + WebSocketAslBackend

**Files:**
- Create: `Assets/_GAME/ASLRecognition/Runtime/IAslBackend.cs`, `Assets/_GAME/ASLRecognition/Runtime/WebSocketAslBackend.cs`

**Interfaces:**
- Consumes: `AslProtocol.Parse`, `AslProtocol.SetModeCommand`, `AslServerMessage`, `AslMessageType`, `AslMode` (Task 6).
- Produces:
  - `interface IAslBackend : IDisposable { bool IsConnected; bool IsAwaitingResult; double SecondsAwaitingResult; string LastError; void SetMode(AslMode); void SendFrame(byte[] jpeg); bool TryDequeue(out AslServerMessage); }`
  - `sealed class WebSocketAslBackend : IAslBackend` + `Task<bool> TryConnectAsync(Uri uri, CancellationToken ct)` (trả false nếu chưa kết nối được, không throw).
  - Hợp đồng: chỉ có tối đa 1 frame đang chờ kết quả; `SendFrame` bị bỏ qua khi `IsAwaitingResult`. Message `result`/`error` xoá trạng thái chờ. `TryDequeue` gọi từ main thread.

Không có unit test (I/O mạng thật). Kiểm chứng end-to-end ở Task 12.

- [ ] **Step 1: Implement interface**

`Runtime/IAslBackend.cs`:
```csharp
using System;

namespace AslRecognition
{
    /// <summary>Recognition backend. The WebSocket/Python one is the only implementation today;
    /// an in-engine (Sentis/ONNX) backend can replace it without touching gameplay or UI.</summary>
    public interface IAslBackend : IDisposable
    {
        bool IsConnected { get; }
        bool IsAwaitingResult { get; }
        double SecondsAwaitingResult { get; }
        string LastError { get; }
        void SetMode(AslMode mode);
        /// <summary>Ignored while a previous frame is still awaiting its result.</summary>
        void SendFrame(byte[] jpeg);
        /// <summary>Main thread only.</summary>
        bool TryDequeue(out AslServerMessage message);
    }
}
```

- [ ] **Step 2: Implement WebSocket backend**

`Runtime/WebSocketAslBackend.cs`:
```csharp
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Debug = UnityEngine.Debug;

namespace AslRecognition
{
    public sealed class WebSocketAslBackend : IAslBackend
    {
        private readonly ConcurrentQueue<AslServerMessage> _inbox = new ConcurrentQueue<AslServerMessage>();
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
        private readonly Stopwatch _sinceSend = new Stopwatch();
        private ClientWebSocket _socket;
        private CancellationTokenSource _cts;
        private volatile bool _awaiting;
        private volatile string _lastError;
        private volatile bool _receiveLoopEnded;

        public bool IsConnected => _socket != null && !_receiveLoopEnded && _socket.State == WebSocketState.Open;
        public bool IsAwaitingResult => _awaiting;
        public double SecondsAwaitingResult => _awaiting ? _sinceSend.Elapsed.TotalSeconds : 0d;
        public string LastError => _lastError;

        /// <summary>Returns false (never throws) if the server is not accepting connections yet.</summary>
        public async Task<bool> TryConnectAsync(Uri uri, CancellationToken ct)
        {
            var socket = new ClientWebSocket();
            try
            {
                await socket.ConnectAsync(uri, ct).ConfigureAwait(false);
            }
            catch (Exception e) when (e is WebSocketException || e is OperationCanceledException || e is IOException)
            {
                socket.Dispose();
                return false;
            }

            _socket = socket;
            _cts = new CancellationTokenSource();
            _ = ReceiveLoopAsync(_cts.Token);
            return true;
        }

        public void SetMode(AslMode mode)
        {
            if (!IsConnected) return;
            var bytes = Encoding.UTF8.GetBytes(AslProtocol.SetModeCommand(mode));
            _ = SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text);
        }

        public void SendFrame(byte[] jpeg)
        {
            if (!IsConnected || _awaiting || jpeg == null) return;
            _awaiting = true;
            _sinceSend.Restart();
            _ = SendAsync(new ArraySegment<byte>(jpeg), WebSocketMessageType.Binary);
        }

        public bool TryDequeue(out AslServerMessage message) => _inbox.TryDequeue(out message);

        private async Task SendAsync(ArraySegment<byte> data, WebSocketMessageType type)
        {
            // ClientWebSocket forbids concurrent SendAsync calls.
            await _sendLock.WaitAsync().ConfigureAwait(false);
            try
            {
                await _socket.SendAsync(data, type, true, _cts.Token).ConfigureAwait(false);
            }
            catch (Exception e) when (e is WebSocketException || e is OperationCanceledException ||
                                      e is ObjectDisposedException || e is IOException)
            {
                _lastError = "Send failed: " + e.Message;
                _awaiting = false;
            }
            finally
            {
                _sendLock.Release();
            }
        }

        private async Task ReceiveLoopAsync(CancellationToken ct)
        {
            var buffer = new byte[64 * 1024];
            var message = new MemoryStream();
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    var result = await _socket.ReceiveAsync(new ArraySegment<byte>(buffer), ct).ConfigureAwait(false);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        _lastError = "Server closed the connection";
                        break;
                    }

                    message.Write(buffer, 0, result.Count);
                    if (!result.EndOfMessage) continue;

                    string json = Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
                    message.SetLength(0);
                    Enqueue(json);
                }
            }
            catch (Exception e) when (e is WebSocketException || e is OperationCanceledException ||
                                      e is ObjectDisposedException || e is IOException)
            {
                if (!ct.IsCancellationRequested) _lastError = "Connection lost: " + e.Message;
            }
            finally
            {
                _receiveLoopEnded = true;
                _awaiting = false;
            }
        }

        private void Enqueue(string json)
        {
            AslServerMessage parsed;
            try
            {
                parsed = AslProtocol.Parse(json);
            }
            catch (FormatException e)
            {
                Debug.LogWarning("[ASL] Ignoring malformed server message: " + e.Message);
                return;
            }

            if (parsed.Type != AslMessageType.Hello) _awaiting = false;
            _inbox.Enqueue(parsed);
        }

        public void Dispose()
        {
            _cts?.Cancel();
            if (_socket != null)
            {
                _socket.Abort();
                _socket.Dispose();
                _socket = null;
            }
            _cts?.Dispose();
            _cts = null;
        }
    }
}
```

- [ ] **Step 3: Kiểm tra compile**

Kiểm tra compile Unity. Expected: 0 lỗi, test Unity vẫn 22 passed.

- [ ] **Step 4: Commit**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL"; git add "Assets/_GAME/ASLRecognition"; git commit -m "feat(asl-unity): websocket backend with single in-flight frame`n`nCo-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```

---

### Task 10: WebcamFeed + AslRecognizer + AslSignConsoleLogger

**Files:**
- Create: `Assets/_GAME/ASLRecognition/Runtime/WebcamFeed.cs`, `Assets/_GAME/ASLRecognition/Runtime/AslRecognizer.cs`
- Create: `Assets/_GAME/ASLRecognition/UI/AslSignConsoleLogger.cs`

**Interfaces:**
- Consumes: `AslSettings`, `AslServerLauncher` (Task 8); `WebSocketAslBackend` (Task 9); `SignStabilizer` (Task 7); các kiểu của Task 6.
- Produces:
  - `sealed class WebcamFeed : IDisposable`: `Texture Texture`; `bool HasFrame`; `bool VerticallyMirrored`; `bool TryStart(string deviceName, int width, int height, int fps, out string error)`; `byte[] EncodeJpeg(int quality)` (null nếu chưa có frame).
  - `sealed class AslRecognizer : MonoBehaviour` — API công khai (Task 11–12 dùng):
    - Properties: `AslMode Mode`, `AslConnectionState State`, `string StatusMessage`, `AslPrediction LatestPrediction`, `AslHello Hello`, `Texture CameraTexture`, `bool CameraVerticallyMirrored`, `float MeasuredFps`.
    - Methods: `SetMode(AslMode)`, `StartRecognition()`, `StopRecognition()`, `Restart()`.
    - Events: `event Action<AslSign> OnSignRecognized`, `event Action<AslPrediction> OnPrediction`, `event Action<AslConnectionState> OnStateChanged`, `event Action<AslMode> OnModeChanged`, `UnityEvent<string> onSignRecognizedLabel`.
    - Serialized fields (tên chính xác, Task 12 gán bằng SerializedObject): `settings`, `initialMode`, `autoStart`.
  - `sealed class AslSignConsoleLogger : MonoBehaviour`, serialized field `recognizer`. Log dạng `[ASL] Alphabet: A (0.97)`.

- [ ] **Step 1: Implement WebcamFeed**

`Runtime/WebcamFeed.cs`:
```csharp
using System;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AslRecognition
{
    /// <summary>Owns the WebCamTexture and encodes upright, un-mirrored JPEG frames for the backend.</summary>
    public sealed class WebcamFeed : IDisposable
    {
        private WebCamTexture _camera;
        private Texture2D _encodeTexture;
        private Color32[] _pixels;

        public Texture Texture => _camera;
        // WebCamTexture reports 16x16 until the first real frame arrives.
        public bool HasFrame => _camera != null && _camera.isPlaying && _camera.width > 16;
        public bool VerticallyMirrored => _camera != null && _camera.videoVerticallyMirrored;

        public bool TryStart(string deviceName, int width, int height, int fps, out string error)
        {
            var devices = WebCamTexture.devices;
            if (devices.Length == 0)
            {
                error = "No webcam found";
                return false;
            }

            string name = string.IsNullOrEmpty(deviceName) ? devices[0].name : deviceName;
            if (devices.All(d => d.name != name))
            {
                error = $"Webcam '{name}' not found";
                return false;
            }

            _camera = new WebCamTexture(name, width, height, fps);
            _camera.Play();
            error = null;
            return true;
        }

        public byte[] EncodeJpeg(int quality)
        {
            if (!HasFrame) return null;
            int w = _camera.width, h = _camera.height;

            if (_encodeTexture == null || _encodeTexture.width != w || _encodeTexture.height != h)
            {
                if (_encodeTexture != null) Object.Destroy(_encodeTexture);
                _encodeTexture = new Texture2D(w, h, TextureFormat.RGB24, false);
                _pixels = new Color32[w * h];
            }

            _camera.GetPixels32(_pixels);
            if (_camera.videoVerticallyMirrored) FlipRows(_pixels, w, h);
            _encodeTexture.SetPixels32(_pixels);
            _encodeTexture.Apply(false);
            return _encodeTexture.EncodeToJPG(quality);
        }

        private static void FlipRows(Color32[] pixels, int width, int height)
        {
            var row = new Color32[width];
            for (int top = 0, bottom = height - 1; top < bottom; top++, bottom--)
            {
                Array.Copy(pixels, top * width, row, 0, width);
                Array.Copy(pixels, bottom * width, pixels, top * width, width);
                Array.Copy(row, 0, pixels, bottom * width, width);
            }
        }

        public void Dispose()
        {
            if (_camera != null)
            {
                _camera.Stop();
                Object.Destroy(_camera);
                _camera = null;
            }
            if (_encodeTexture != null)
            {
                Object.Destroy(_encodeTexture);
                _encodeTexture = null;
            }
            _pixels = null;
        }
    }
}
```

- [ ] **Step 2: Implement AslRecognizer**

`Runtime/AslRecognizer.cs`:
```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;

namespace AslRecognition
{
    /// <summary>
    /// Facade for gameplay code: owns webcam, server process and backend, and raises
    /// <see cref="OnSignRecognized"/> for each stable sign. All events fire on the main thread.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AslRecognizer : MonoBehaviour
    {
        [SerializeField] private AslSettings settings;
        [SerializeField] private AslMode initialMode = AslMode.Alphabet;
        [SerializeField] private bool autoStart = true;

        public UnityEvent<string> onSignRecognizedLabel = new UnityEvent<string>();

        public event Action<AslSign> OnSignRecognized;
        public event Action<AslPrediction> OnPrediction;
        public event Action<AslConnectionState> OnStateChanged;
        public event Action<AslMode> OnModeChanged;

        public AslMode Mode { get; private set; }
        public AslConnectionState State { get; private set; } = AslConnectionState.Stopped;
        public string StatusMessage { get; private set; } = "Stopped";
        public AslPrediction LatestPrediction { get; private set; }
        public AslHello Hello { get; private set; }
        public Texture CameraTexture => _webcam?.Texture;
        public bool CameraVerticallyMirrored => _webcam != null && _webcam.VerticallyMirrored;
        public float MeasuredFps { get; private set; }

        private AslServerLauncher _launcher;
        private WebSocketAslBackend _backend;
        private WebcamFeed _webcam;
        private SignStabilizer _alphabetStabilizer;
        private SignStabilizer _wordsStabilizer;
        private CancellationTokenSource _startCts;
        private float _nextSendTime;
        private int _fpsCount;
        private float _fpsWindowStart;

        private void Awake()
        {
            Mode = initialMode;
        }

        private void OnEnable()
        {
            if (autoStart) StartRecognition();
        }

        private void OnDisable()
        {
            StopRecognition();
        }

        public void SetMode(AslMode mode)
        {
            if (mode == Mode) return;
            Mode = mode;
            _alphabetStabilizer?.Reset();
            _wordsStabilizer?.Reset();
            LatestPrediction = null;
            _backend?.SetMode(mode);
            OnModeChanged?.Invoke(mode);
        }

        public void StartRecognition()
        {
            if (State == AslConnectionState.Starting || State == AslConnectionState.Connecting ||
                State == AslConnectionState.Connected)
                return;
            if (settings == null)
            {
                Fail("AslSettings is not assigned");
                return;
            }

            _alphabetStabilizer = new SignStabilizer(settings.alphabet);
            _wordsStabilizer = new SignStabilizer(settings.words);

            _webcam = new WebcamFeed();
            if (!_webcam.TryStart(settings.cameraDeviceName, settings.requestedWidth, settings.requestedHeight,
                    settings.requestedFps, out var cameraError))
            {
                Fail(cameraError);
                return;
            }

            _startCts = new CancellationTokenSource();
            _ = StartServerAsync(_startCts.Token);
        }

        public void StopRecognition()
        {
            TearDown();
            SetState(AslConnectionState.Stopped, "Stopped");
        }

        public void Restart()
        {
            StopRecognition();
            StartRecognition();
        }

        // Runs on the main thread: awaits resume on Unity's synchronization context.
        private async Task StartServerAsync(CancellationToken ct)
        {
            try
            {
                SetState(AslConnectionState.Starting, "Starting model server...");
                _launcher = new AslServerLauncher();
                _launcher.Start(settings);

                SetState(AslConnectionState.Connecting, "Loading models...");
                var uri = new Uri($"ws://127.0.0.1:{_launcher.Port}/");
                float deadline = Time.realtimeSinceStartup + settings.startupTimeoutSec;

                while (true)
                {
                    ct.ThrowIfCancellationRequested();
                    if (_launcher.HasExited)
                    {
                        Fail("Model server exited during startup (see Console)");
                        return;
                    }

                    var backend = new WebSocketAslBackend();
                    if (await backend.TryConnectAsync(uri, ct))
                    {
                        if (ct.IsCancellationRequested)
                        {
                            backend.Dispose();
                            return;
                        }
                        _backend = backend;
                        break;
                    }
                    backend.Dispose();

                    if (Time.realtimeSinceStartup > deadline)
                    {
                        Fail($"Could not connect to model server within {settings.startupTimeoutSec:0}s");
                        return;
                    }
                    await Task.Delay(500, ct);
                }

                _backend.SetMode(Mode);
                _fpsCount = 0;
                _fpsWindowStart = Time.unscaledTime;
                SetState(AslConnectionState.Connected, "Connected");
            }
            catch (OperationCanceledException)
            {
                // StopRecognition() was called during startup.
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Fail(e.Message);
            }
        }

        private void Update()
        {
            if (State != AslConnectionState.Connected) return;

            if (!_backend.IsConnected || _launcher.HasExited)
            {
                Fail(_backend.LastError ?? "Lost connection to model server");
                return;
            }
            if (_backend.SecondsAwaitingResult > settings.responseTimeoutSec)
            {
                Fail("Model server stopped responding");
                return;
            }

            while (_backend.TryDequeue(out var message))
                Handle(message);

            if (!_backend.IsAwaitingResult && Time.unscaledTime >= _nextSendTime && _webcam.HasFrame)
            {
                _backend.SendFrame(_webcam.EncodeJpeg(settings.jpegQuality));
                _nextSendTime = Time.unscaledTime + 1f / settings.targetSendFps;
            }
        }

        private void Handle(AslServerMessage message)
        {
            switch (message.Type)
            {
                case AslMessageType.Hello:
                    Hello = message.Hello;
                    if (Hello.Protocol != AslProtocol.Version)
                        Debug.LogWarning($"[ASL] Server protocol {Hello.Protocol}, client expects {AslProtocol.Version}");
                    break;
                case AslMessageType.Error:
                    Debug.LogWarning("[ASL] Server error: " + message.Error);
                    break;
                case AslMessageType.Result:
                    HandlePrediction(message.Prediction);
                    break;
            }
        }

        private void HandlePrediction(AslPrediction prediction)
        {
            if (prediction.Mode != Mode) return; // stale result from before SetMode

            LatestPrediction = prediction;
            TrackFps();
            OnPrediction?.Invoke(prediction);

            var stabilizer = Mode == AslMode.Alphabet ? _alphabetStabilizer : _wordsStabilizer;
            if (!stabilizer.Push(prediction.Label, prediction.Confidence, prediction.HandPresent,
                    out var label, out var confidence))
                return;

            var sign = new AslSign(label, confidence, Mode, Time.time);
            OnSignRecognized?.Invoke(sign);
            onSignRecognizedLabel.Invoke(label);
        }

        private void TrackFps()
        {
            _fpsCount++;
            float elapsed = Time.unscaledTime - _fpsWindowStart;
            if (elapsed < 1f) return;
            MeasuredFps = _fpsCount / elapsed;
            _fpsCount = 0;
            _fpsWindowStart = Time.unscaledTime;
        }

        private void Fail(string message)
        {
            TearDown();
            Debug.LogError("[ASL] " + message);
            SetState(AslConnectionState.Error, message);
        }

        private void TearDown()
        {
            _startCts?.Cancel();
            _startCts?.Dispose();
            _startCts = null;
            _backend?.Dispose();
            _backend = null;
            _launcher?.Dispose();
            _launcher = null;
            _webcam?.Dispose();
            _webcam = null;
            _alphabetStabilizer?.Reset();
            _wordsStabilizer?.Reset();
            LatestPrediction = null;
            MeasuredFps = 0f;
        }

        private void SetState(AslConnectionState state, string message)
        {
            StatusMessage = message;
            if (State == state) return;
            State = state;
            OnStateChanged?.Invoke(state);
        }
    }
}
```

Lưu ý: khi `StartServerAsync` đang chạy thì gọi `Fail()` cũng huỷ `_startCts` của chính nó. Việc này an toàn vì ngay sau `Fail` là `return`.

- [ ] **Step 3: Implement console logger**

`UI/AslSignConsoleLogger.cs`:
```csharp
using UnityEngine;

namespace AslRecognition
{
    /// <summary>Logs every stable sign to the Console, e.g. "[ASL] Alphabet: A (0.97)".</summary>
    public sealed class AslSignConsoleLogger : MonoBehaviour
    {
        [SerializeField] private AslRecognizer recognizer;

        private void OnEnable()
        {
            if (recognizer != null) recognizer.OnSignRecognized += Log;
        }

        private void OnDisable()
        {
            if (recognizer != null) recognizer.OnSignRecognized -= Log;
        }

        private static void Log(AslSign sign) => Debug.Log("[ASL] " + sign);
    }
}
```

- [ ] **Step 4: Kiểm tra compile**

Kiểm tra compile Unity. Expected: 0 lỗi, test Unity vẫn 22 passed.

- [ ] **Step 5: Smoke test tối thiểu (chưa có UI)**

Trong `TestCam.unity`: tạo GameObject rỗng `ASLTest`, add `AslRecognizer` + `AslSignConsoleLogger` (kéo `AslRecognizer` vào field `recognizer`). Tạo settings asset: Project > Create > ASL > Recognizer Settings, lưu ở `Assets/_GAME/ASLRecognition/Settings/AslSettings.asset`, rồi gán vào `settings`. Nhấn Play.
Expected trong Console: `[ASL] Started server (PythonScript) ...` → `[ASLServer] Loading models...` → `[ASLServer] ASL_SERVER_READY port=...`. Làm chữ "A" trước webcam ~1 giây → `[ASL] Alphabet: A (0.9x)`. Thoát Play → trong Task Manager không còn process `python` của server (sau tối đa vài giây).
Xoá `ASLTest` sau khi test (prefab ở Task 12 sẽ thay thế); **giữ lại** `AslSettings.asset`.

- [ ] **Step 6: Commit**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL"; git add "Assets/_GAME/ASLRecognition"; git commit -m "feat(asl-unity): recognizer facade, webcam feed and console logger`n`nCo-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```

---

### Task 11: UI — LandmarkOverlay + AslRecognizerView

**Files:**
- Create: `Assets/_GAME/ASLRecognition/UI/LandmarkOverlay.cs`, `Assets/_GAME/ASLRecognition/UI/AslRecognizerView.cs`

**Interfaces:**
- Consumes: API công khai của `AslRecognizer` (Task 10).
- Produces (Task 12 gán các serialized field này theo **đúng tên**):
  - `LandmarkOverlay`: fields `area (RectTransform)`, `dotSprite (Sprite)`, `dotSize (float)`, `handColor`, `poseColor`; method `Show(AslPrediction prediction)` (null → ẩn hết).
  - `AslRecognizerView`: fields `recognizer`, `panel (GameObject)`, `cameraView (RawImage)`, `cameraAspect (AspectRatioFitter)`, `overlay (LandmarkOverlay)`, `statusDot (Image)`, `statusText (TMP_Text)`, `predictionText (TMP_Text)`, `alphabetButton (Button)`, `wordsButton (Button)`, `historyContent (RectTransform)`, `historyItemTemplate (TMP_Text)`, `retryButton (Button)`, `maxHistory (int)`; method `SetPanelVisible(bool)`.

Không có unit test (UI). Kiểm chứng bằng mắt ở Task 12.

- [ ] **Step 1: Implement LandmarkOverlay**

`UI/LandmarkOverlay.cs`:
```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AslRecognition
{
    /// <summary>Draws landmark dots over the camera view. Expects coordinates normalized 0..1
    /// with origin top-left on the mirrored frame — the same orientation the view displays.</summary>
    public sealed class LandmarkOverlay : MonoBehaviour
    {
        // Pose indices 0..24 = head, torso, arms. 25..32 are legs, usually off-screen.
        private const int UpperBodyPoseCount = 25;

        [SerializeField] private RectTransform area;
        [SerializeField] private Sprite dotSprite;
        [SerializeField] private float dotSize = 8f;
        [SerializeField] private Color handColor = new Color(0.2f, 1f, 0.4f);
        [SerializeField] private Color poseColor = new Color(1f, 0.85f, 0.2f);

        private readonly List<Image> _dots = new List<Image>();
        private int _used;

        public void Show(AslPrediction prediction)
        {
            _used = 0;
            if (prediction != null)
            {
                foreach (var hand in prediction.Hands)
                    foreach (var point in hand)
                        Place(point, handColor);

                if (prediction.Pose != null)
                    for (int i = 0; i < prediction.Pose.Length && i < UpperBodyPoseCount; i++)
                        Place(prediction.Pose[i], poseColor);
            }

            for (int i = _used; i < _dots.Count; i++)
                _dots[i].enabled = false;
        }

        private void Place(Vector2 normalized, Color color)
        {
            if (normalized.x < 0f || normalized.x > 1f || normalized.y < 0f || normalized.y > 1f) return;

            var dot = _used < _dots.Count ? _dots[_used] : CreateDot();
            _used++;
            dot.enabled = true;
            dot.color = color;
            var size = area.rect.size;
            dot.rectTransform.anchoredPosition = new Vector2(normalized.x * size.x, (1f - normalized.y) * size.y);
        }

        private Image CreateDot()
        {
            var go = new GameObject("Dot", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(area, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(dotSize, dotSize);
            var image = go.GetComponent<Image>();
            image.sprite = dotSprite;
            image.raycastTarget = false;
            _dots.Add(image);
            return image;
        }
    }
}
```

- [ ] **Step 2: Implement AslRecognizerView**

`UI/AslRecognizerView.cs`:
```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AslRecognition
{
    /// <summary>Binds the prefab UI to an <see cref="AslRecognizer"/>. Pure presentation.</summary>
    public sealed class AslRecognizerView : MonoBehaviour
    {
        private static readonly Color ConnectedColor = new Color(0.2f, 0.85f, 0.35f);
        private static readonly Color BusyColor = new Color(1f, 0.75f, 0.1f);
        private static readonly Color ErrorColor = new Color(0.95f, 0.25f, 0.25f);
        private static readonly Color StoppedColor = new Color(0.55f, 0.55f, 0.55f);
        private static readonly Color SelectedTabColor = new Color(0.25f, 0.5f, 0.95f);
        private static readonly Color IdleTabColor = new Color(0.25f, 0.25f, 0.28f);

        [SerializeField] private AslRecognizer recognizer;
        [SerializeField] private GameObject panel;
        [SerializeField] private RawImage cameraView;
        [SerializeField] private AspectRatioFitter cameraAspect;
        [SerializeField] private LandmarkOverlay overlay;
        [SerializeField] private Image statusDot;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text predictionText;
        [SerializeField] private Button alphabetButton;
        [SerializeField] private Button wordsButton;
        [SerializeField] private RectTransform historyContent;
        [SerializeField] private TMP_Text historyItemTemplate;
        [SerializeField] private Button retryButton;
        [SerializeField, Min(1)] private int maxHistory = 20;

        private readonly Queue<TMP_Text> _historyItems = new Queue<TMP_Text>();

        public void SetPanelVisible(bool visible) => panel.SetActive(visible);

        private void OnEnable()
        {
            recognizer.OnPrediction += HandlePrediction;
            recognizer.OnSignRecognized += HandleSign;
            recognizer.OnStateChanged += HandleState;
            recognizer.OnModeChanged += HandleMode;
            alphabetButton.onClick.AddListener(SelectAlphabet);
            wordsButton.onClick.AddListener(SelectWords);
            retryButton.onClick.AddListener(recognizer.Restart);
            historyItemTemplate.gameObject.SetActive(false);
            HandleState(recognizer.State);
            HandleMode(recognizer.Mode);
        }

        private void OnDisable()
        {
            recognizer.OnPrediction -= HandlePrediction;
            recognizer.OnSignRecognized -= HandleSign;
            recognizer.OnStateChanged -= HandleState;
            recognizer.OnModeChanged -= HandleMode;
            alphabetButton.onClick.RemoveListener(SelectAlphabet);
            wordsButton.onClick.RemoveListener(SelectWords);
            retryButton.onClick.RemoveListener(recognizer.Restart);
        }

        private void SelectAlphabet() => recognizer.SetMode(AslMode.Alphabet);
        private void SelectWords() => recognizer.SetMode(AslMode.Words);

        private void LateUpdate()
        {
            var texture = recognizer.CameraTexture;
            if (cameraView.texture != texture) cameraView.texture = texture;
            if (texture != null && texture.width > 16)
            {
                cameraAspect.aspectRatio = (float)texture.width / texture.height;
                // Mirror horizontally (selfie view); also flip vertically if the driver delivers upside-down.
                cameraView.uvRect = recognizer.CameraVerticallyMirrored
                    ? new Rect(1f, 1f, -1f, -1f)
                    : new Rect(1f, 0f, -1f, 1f);
            }

            if (recognizer.State == AslConnectionState.Connected)
            {
                float latency = recognizer.LatestPrediction?.LatencyMs ?? 0f;
                statusText.text = $"Connected  {recognizer.MeasuredFps:0} fps  {latency:0} ms";
            }
        }

        private void HandlePrediction(AslPrediction p)
        {
            overlay.Show(p);
            if (p.Label == null)
                predictionText.text = $"Collecting {p.BufferFill}/{recognizer.Hello?.SequenceLength ?? 30}";
            else if (!p.HandPresent)
                predictionText.text = "No hand";
            else
                predictionText.text = $"{p.Label}  {p.Confidence:P0}";
        }

        private void HandleSign(AslSign sign)
        {
            var item = Instantiate(historyItemTemplate, historyContent);
            item.gameObject.SetActive(true);
            item.text = $"{sign.Label}   {sign.Confidence:P0}   {DateTime.Now:HH:mm:ss}";
            item.transform.SetAsFirstSibling();
            _historyItems.Enqueue(item);
            while (_historyItems.Count > maxHistory)
                Destroy(_historyItems.Dequeue().gameObject);
        }

        private void HandleState(AslConnectionState state)
        {
            statusText.text = recognizer.StatusMessage;
            retryButton.gameObject.SetActive(state == AslConnectionState.Error);
            switch (state)
            {
                case AslConnectionState.Connected: statusDot.color = ConnectedColor; break;
                case AslConnectionState.Starting:
                case AslConnectionState.Connecting: statusDot.color = BusyColor; break;
                case AslConnectionState.Error: statusDot.color = ErrorColor; break;
                default: statusDot.color = StoppedColor; break;
            }

            if (state != AslConnectionState.Connected)
            {
                overlay.Show(null);
                predictionText.text = "...";
            }
        }

        private void HandleMode(AslMode mode)
        {
            ((Image)alphabetButton.targetGraphic).color = mode == AslMode.Alphabet ? SelectedTabColor : IdleTabColor;
            ((Image)wordsButton.targetGraphic).color = mode == AslMode.Words ? SelectedTabColor : IdleTabColor;
            overlay.Show(null);
            predictionText.text = "...";
        }
    }
}
```

**Thứ tự OnEnable:** `AslRecognizerView` subscribe trong `OnEnable`. Nếu `AslRecognizer` (autoStart) đổi state trước khi view kịp subscribe thì view vẫn đúng, vì `OnEnable` của view gọi `HandleState(recognizer.State)` ngay.

- [ ] **Step 3: Kiểm tra compile**

Kiểm tra compile Unity. Expected: 0 lỗi, test Unity vẫn 22 passed.

- [ ] **Step 4: Commit**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL"; git add "Assets/_GAME/ASLRecognition"; git commit -m "feat(asl-unity): recognizer view and landmark overlay`n`nCo-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```

---

### Task 12: Editor prefab builder + sinh prefab + test thủ công

**Files:**
- Create: `Assets/_GAME/ASLRecognition/Editor/ASL.Editor.asmdef`, `Assets/_GAME/ASLRecognition/Editor/AslPrefabBuilder.cs`
- Generated: `Assets/_GAME/ASLRecognition/Prefabs/ASLRecognizerUI.prefab`, `Assets/_GAME/ASLRecognition/Settings/AslSettings.asset` (nếu chưa có từ Task 10)
- Modify: `Assets/_GAME/Scenes/TestCam.unity` (thêm prefab + EventSystem)

**Interfaces:**
- Consumes: tên serialized field của `AslRecognizer` (`settings`), `AslSignConsoleLogger` (`recognizer`), `LandmarkOverlay` (`area`, `dotSprite`), `AslRecognizerView` (toàn bộ field ở Task 11).
- Produces: menu `Tools/ASL/Build Recognizer Prefab`; prefab `ASLRecognizerUI` có root là Canvas và chứa các component `AslRecognizer`, `AslSignConsoleLogger`, `AslRecognizerView`.

- [ ] **Step 1: Import TMP Essential Resources (một lần)**

Trong Unity: Window > TextMeshPro > Import TMP Essential Resources > Import.
Expected: xuất hiện thư mục `Assets/TextMesh Pro/`.

- [ ] **Step 2: Tạo asmdef Editor**

`Assets/_GAME/ASLRecognition/Editor/ASL.Editor.asmdef`:
```json
{
    "name": "ASL.Editor",
    "rootNamespace": "AslRecognition.Editor",
    "references": [
        "ASL.Runtime",
        "UnityEngine.UI",
        "Unity.TextMeshPro"
    ],
    "includePlatforms": [
        "Editor"
    ],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": false,
    "precompiledReferences": [],
    "autoReferenced": false,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
```

- [ ] **Step 3: Implement prefab builder**

`Editor/AslPrefabBuilder.cs`:
```csharp
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AslRecognition.Editor
{
    /// <summary>Generates ASLRecognizerUI.prefab from code so the layout can be rebuilt at any time.
    /// After generation the prefab can be tweaked by hand as usual.</summary>
    public static class AslPrefabBuilder
    {
        private const string Root = "Assets/_GAME/ASLRecognition";
        private const string PrefabPath = Root + "/Prefabs/ASLRecognizerUI.prefab";
        private const string SettingsPath = Root + "/Settings/AslSettings.asset";

        private static readonly Color PanelColor = new Color(0.08f, 0.08f, 0.1f, 0.92f);

        [MenuItem("Tools/ASL/Build Recognizer Prefab")]
        public static void Build()
        {
            if (TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
            {
                EditorUtility.DisplayDialog("ASL",
                    "Import TMP Essential Resources first:\nWindow > TextMeshPro > Import TMP Essential Resources",
                    "OK");
                return;
            }

            var settings = GetOrCreateSettings();
            var root = BuildHierarchy(settings);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
                if (!success) throw new InvalidOperationException("SaveAsPrefabAsset failed");
                Debug.Log($"[ASL] Prefab written to {PrefabPath}");
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static AslSettings GetOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<AslSettings>(SettingsPath);
            if (settings != null) return settings;
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
            settings = ScriptableObject.CreateInstance<AslSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        private static GameObject BuildHierarchy(AslSettings settings)
        {
            var uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            // Root: Canvas + logic components
            var root = new GameObject("ASLRecognizerUI", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.layer = LayerMask.NameToLayer("UI");
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var recognizer = root.AddComponent<AslRecognizer>();
            Assign(recognizer, "settings", settings);
            var logger = root.AddComponent<AslSignConsoleLogger>();
            Assign(logger, "recognizer", recognizer);

            // Panel (bottom-right)
            var panel = NewUI("Panel", root.transform, typeof(Image), typeof(VerticalLayoutGroup));
            var panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(1f, 0f);
            panelRect.anchoredPosition = new Vector2(-16f, 16f);
            panelRect.sizeDelta = new Vector2(480f, 600f);
            var panelImage = panel.GetComponent<Image>();
            panelImage.sprite = uiSprite;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = PanelColor;
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.spacing = 6f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            // Header: status dot + text
            var header = NewUI("Header", panel.transform, typeof(HorizontalLayoutGroup));
            SetHeight(header, 28f);
            var headerLayout = header.GetComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 8f;
            headerLayout.childAlignment = TextAnchor.MiddleLeft;
            headerLayout.childControlWidth = headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = headerLayout.childForceExpandHeight = false;
            var statusDot = NewUI("StatusDot", header.transform, typeof(Image)).GetComponent<Image>();
            statusDot.sprite = knob;
            var dotLayout = statusDot.gameObject.AddComponent<LayoutElement>();
            dotLayout.preferredWidth = dotLayout.preferredHeight = 14f;
            var statusText = NewText("StatusText", header.transform, "Stopped", 18f, TextAlignmentOptions.Left);
            statusText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // Camera frame (black background) > CameraView (RawImage, aspect fit) > Overlay
            var cameraFrame = NewUI("CameraFrame", panel.transform, typeof(Image), typeof(RectMask2D));
            SetHeight(cameraFrame, 300f);
            cameraFrame.GetComponent<Image>().color = Color.black;
            var cameraGo = NewUI("CameraView", cameraFrame.transform, typeof(RawImage), typeof(AspectRatioFitter));
            Stretch((RectTransform)cameraGo.transform);
            var cameraView = cameraGo.GetComponent<RawImage>();
            cameraView.raycastTarget = false;
            var aspect = cameraGo.GetComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 4f / 3f;
            var overlayGo = NewUI("LandmarkOverlay", cameraGo.transform);
            var overlayRect = (RectTransform)overlayGo.transform;
            Stretch(overlayRect);
            var overlay = overlayGo.AddComponent<LandmarkOverlay>();
            Assign(overlay, "area", overlayRect);
            Assign(overlay, "dotSprite", knob);

            // Current prediction
            var prediction = NewText("Prediction", panel.transform, "...", 34f, TextAlignmentOptions.Center);
            prediction.fontStyle = FontStyles.Bold;
            SetHeight(prediction.gameObject, 46f);

            // Mode tabs
            var modeRow = NewUI("ModeRow", panel.transform, typeof(HorizontalLayoutGroup));
            SetHeight(modeRow, 36f);
            var modeLayout = modeRow.GetComponent<HorizontalLayoutGroup>();
            modeLayout.spacing = 6f;
            modeLayout.childControlWidth = modeLayout.childControlHeight = true;
            modeLayout.childForceExpandWidth = modeLayout.childForceExpandHeight = true;
            var alphabetButton = NewButton("AlphabetButton", modeRow.transform, "Alphabet", uiSprite);
            var wordsButton = NewButton("WordsButton", modeRow.transform, "Words", uiSprite);

            // History label + scroll list
            var historyLabel = NewText("HistoryLabel", panel.transform, "Recognized", 16f, TextAlignmentOptions.Left);
            historyLabel.color = new Color(0.7f, 0.7f, 0.75f);
            SetHeight(historyLabel.gameObject, 20f);

            var scroll = NewUI("History", panel.transform, typeof(Image), typeof(ScrollRect));
            scroll.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
            var scrollLayout = scroll.AddComponent<LayoutElement>();
            scrollLayout.minHeight = 100f;
            scrollLayout.flexibleHeight = 1f;
            var viewport = NewUI("Viewport", scroll.transform, typeof(RectMask2D));
            Stretch((RectTransform)viewport.transform);
            var content = NewUI("Content", viewport.transform, typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            var contentRect = (RectTransform)content.transform;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = Vector2.zero;
            var contentLayout = content.GetComponent<VerticalLayoutGroup>();
            contentLayout.padding = new RectOffset(8, 8, 4, 4);
            contentLayout.spacing = 2f;
            contentLayout.childControlWidth = contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scrollRect = scroll.GetComponent<ScrollRect>();
            scrollRect.viewport = (RectTransform)viewport.transform;
            scrollRect.content = contentRect;
            scrollRect.horizontal = false;
            var template = NewText("HistoryItemTemplate", content.transform, "A   97%   12:00:00", 20f,
                TextAlignmentOptions.Left);
            template.gameObject.SetActive(false);

            // Retry (only visible on error)
            var retryButton = NewButton("RetryButton", panel.transform, "Retry", uiSprite);
            SetHeight(retryButton.gameObject, 32f);
            retryButton.gameObject.SetActive(false);

            // View binding
            var view = root.AddComponent<AslRecognizerView>();
            Assign(view, "recognizer", recognizer);
            Assign(view, "panel", panel);
            Assign(view, "cameraView", cameraView);
            Assign(view, "cameraAspect", aspect);
            Assign(view, "overlay", overlay);
            Assign(view, "statusDot", statusDot);
            Assign(view, "statusText", statusText);
            Assign(view, "predictionText", prediction);
            Assign(view, "alphabetButton", alphabetButton);
            Assign(view, "wordsButton", wordsButton);
            Assign(view, "historyContent", contentRect);
            Assign(view, "historyItemTemplate", template);
            Assign(view, "retryButton", retryButton);

            return root;
        }

        private static GameObject NewUI(string name, Transform parent, params Type[] components)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            foreach (var type in components) go.AddComponent(type);
            return go;
        }

        private static TextMeshProUGUI NewText(string name, Transform parent, string text, float size,
            TextAlignmentOptions alignment)
        {
            var tmp = NewUI(name, parent).AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = alignment;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button NewButton(string name, Transform parent, string label, Sprite sprite)
        {
            var go = NewUI(name, parent, typeof(Image), typeof(Button));
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var text = NewText("Label", go.transform, label, 18f, TextAlignmentOptions.Center);
            Stretch((RectTransform)text.transform);
            return button;
        }

        private static void SetHeight(GameObject go, float height)
        {
            // No "??": in the Editor, GetComponent returns a fake-null object for missing components.
            if (!go.TryGetComponent<LayoutElement>(out var element))
                element = go.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = height;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Assign(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
                throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'");
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
```

- [ ] **Step 4: Sinh prefab**

Kiểm tra compile Unity (0 lỗi), rồi trong Unity chọn menu **Tools > ASL > Build Recognizer Prefab**.
Expected: Console in `[ASL] Prefab written to Assets/_GAME/ASLRecognition/Prefabs/ASLRecognizerUI.prefab`. Mở prefab xem: panel góc phải-dưới, header, khung camera đen, chữ "...", 2 tab, danh sách lịch sử, không có component nào báo "Missing".

- [ ] **Step 5: Test thủ công trong TestCam.unity**

1. Mở `Assets/_GAME/Scenes/TestCam.unity`. Kéo `ASLRecognizerUI.prefab` vào scene.
2. Nếu scene chưa có EventSystem: GameObject > UI > Event System (Unity tự chọn input module đúng với Input System).
3. Play. Checklist (tất cả phải đạt):
   - [ ] Chấm trạng thái vàng "Starting model server..." / "Loading models..." rồi chuyển xanh `Connected  ~15-20 fps  ~30-60 ms`.
   - [ ] Camera hiện kiểu gương (giơ tay phải → hình hiện bên phải), đúng chiều đứng.
   - [ ] Chấm xanh lá của landmark tay nằm đúng trên bàn tay.
   - [ ] Làm chữ A, giữ ~0.5s → Console `[ASL] Alphabet: A (0.9x)`, danh sách lịch sử có dòng mới trên cùng. Giữ tiếp → **không** log thêm. Hạ tay rồi làm lại → log lần nữa.
   - [ ] Làm B, L, Y → mỗi chữ log đúng một lần.
   - [ ] Bấm tab Words → chữ hiện `Collecting n/30`, xuất hiện thêm chấm vàng của pose. Làm "Hello"/"Yes" → log `[ASL] Words: Hello (...)`.
   - [ ] Mở Task Manager, End task process `python.exe` của server → UI chuyển đỏ, hiện nút Retry. Bấm Retry → kết nối lại được.
   - [ ] Thoát Play → trong vài giây không còn process `python.exe` của server.
4. Nếu landmark bị lệch/ngược so với tay: kiểm tra `uvRect` trong `AslRecognizerView.LateUpdate` và `FlipRows` trong `WebcamFeed`. **Không** sửa phía server.
5. Nếu nhận diện kém ổn định: chỉnh `AslSettings.asset` (Alphabet `stableFrames`/`minConfidence`). Ghi giá trị cuối cùng vào commit message.

- [ ] **Step 6: Commit**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL"; git add "Assets/_GAME/ASLRecognition" "Assets/_GAME/Scenes/TestCam.unity" "Assets/TextMesh Pro"; git commit -m "feat(asl-unity): generated ASLRecognizerUI prefab and TestCam setup`n`nCo-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```

---

### Task 13: Build hook — kèm server vào bản build Windows

**Files:**
- Create: `Assets/_GAME/ASLRecognition/Editor/AslServerBuildHook.cs`

**Interfaces:**
- Consumes: `ASLServer~/dist/asl_server/` (Task 5); `AslSettings.bundledExeRelativePath` = `ASLServer/asl_server.exe` (Task 8).
- Produces: bản build Windows chứa `<Game>_Data/StreamingAssets/ASLServer/asl_server.exe`. Build **fail** ngay từ đầu nếu chưa chạy `build.ps1`.

- [ ] **Step 1: Implement**

`Editor/AslServerBuildHook.cs`:
```csharp
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AslRecognition.Editor
{
    /// <summary>Copies the PyInstaller bundle (ASLServer~/dist/asl_server) into the player's
    /// StreamingAssets/ASLServer. Kept out of Assets/ so Unity never imports ~1 GB of files.</summary>
    public sealed class AslServerBuildHook : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        private const string TargetFolder = "ASLServer";

        public int callbackOrder => 0;

        private static string SourceDir =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ASLServer~", "dist", "asl_server"));

        private static bool IsWindows(BuildTarget target) =>
            target == BuildTarget.StandaloneWindows64 || target == BuildTarget.StandaloneWindows;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (!IsWindows(report.summary.platform)) return;
            if (!File.Exists(Path.Combine(SourceDir, "asl_server.exe")))
                throw new BuildFailedException(
                    $"ASL server bundle not found at {SourceDir}. Run ASLServer~/build.ps1 first.");
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            if (!IsWindows(report.summary.platform)) return;
            string exePath = report.summary.outputPath;
            string dataDir = Path.Combine(Path.GetDirectoryName(exePath),
                Path.GetFileNameWithoutExtension(exePath) + "_Data");
            string target = Path.Combine(dataDir, "StreamingAssets", TargetFolder);

            if (Directory.Exists(target)) Directory.Delete(target, true);
            CopyDirectory(SourceDir, target);
            Debug.Log($"[ASL] Copied server bundle to {target}");
        }

        private static void CopyDirectory(string source, string destination)
        {
            Directory.CreateDirectory(destination);
            foreach (var file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
            foreach (var dir in Directory.GetDirectories(source))
                CopyDirectory(dir, Path.Combine(destination, Path.GetFileName(dir)));
        }
    }
}
```

- [ ] **Step 2: Kiểm tra trong Editor ở chế độ BundledExe**

Kiểm tra compile Unity (0 lỗi). Trong `AslSettings.asset` đặt `Editor Launch Mode = BundledExe`, rồi Play `TestCam.unity`.
Expected: Console `[ASL] Started server (BundledExe) ... asl_server.exe ...`, kết nối được, làm chữ A thì log ra. Sau đó **đặt lại** `Editor Launch Mode = PythonScript`.

- [ ] **Step 3: Build Windows và test**

File > Build Profiles > Windows. Chỉ thêm scene `TestCam` (hoặc một build riêng để test). Build ra `D:\Me\Do_An\Tiny_Swords_ASL\Builds\ASLTest\ASLTest.exe` (`/Builds/` đã có trong `.gitignore`).
Expected:
- Console `[ASL] Copied server bundle to ...\ASLTest_Data\StreamingAssets\ASLServer`.
- Chạy `ASLTest.exe`, sau ≤60s trạng thái Connected, làm chữ A thì lịch sử có "A".
- Đóng game → trong vài giây không còn process `asl_server.exe` (kiểm tra bằng Task Manager).
- Kiểm tra fail-fast: tạm đổi tên `ASLServer~/dist` thành `dist_off`, build lại → build fail với thông báo "ASL server bundle not found". Đổi lại tên cũ.

- [ ] **Step 4: Commit**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL"; git add "Assets/_GAME/ASLRecognition"; git commit -m "build(asl-unity): bundle ASL server into Windows player builds`n`nCo-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```

---

### Task 14 (tuỳ chọn): Thử bỏ torch để giảm dung lượng bản đóng gói

Chỉ làm khi Task 13 đã đạt. Mục tiêu: dùng `KERAS_BACKEND=numpy` (có thể cần `jax[cpu]` cho Conv1D) thay cho torch, **chỉ khi** kết quả dự đoán khớp.

**Files:**
- Create: `ASLServer~/tools/dump_predictions.py`
- Modify (nếu khớp): `ASLServer~/run_server.py`, `ASLServer~/asl_server.spec`, `ASLServer~/requirements.txt`

- [ ] **Step 1: Script lưu dự đoán theo backend**

`ASLServer~/tools/dump_predictions.py`:
```python
"""Usage: set KERAS_BACKEND=<backend>; python tools/dump_predictions.py out.npz"""
import sys

import numpy as np

from asl_server.models import AslModels

rng = np.random.default_rng(0)
alphabet_inputs = rng.normal(size=(50, 21, 3)).astype(np.float32)
words_inputs = rng.normal(size=(20, 30, 225)).astype(np.float32)

models = AslModels.load()
np.savez(sys.argv[1],
         alphabet=np.stack([models.predict_alphabet(x) for x in alphabet_inputs]),
         words=np.stack([models.predict_words(x) for x in words_inputs]))
print("saved", sys.argv[1])
```

- [ ] **Step 2: So sánh**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL\ASLServer~"
$env:PYTHONPATH = "."
$env:KERAS_BACKEND = "torch"; python tools/dump_predictions.py build/pred_torch.npz
$env:KERAS_BACKEND = "numpy"; python tools/dump_predictions.py build/pred_numpy.npz
Remove-Item Env:KERAS_BACKEND
python -c "import numpy as np; a=np.load('build/pred_torch.npz'); b=np.load('build/pred_numpy.npz'); print({k: float(np.abs(a[k]-b[k]).max()) for k in a.files})"
```
(Tạo thư mục `build` trước nếu chưa có. Nếu backend numpy báo thiếu `jax`, cài `python -m pip install "jax[cpu]"` rồi chạy lại.)
Expected quyết định: **cả hai** giá trị ≤ 1e-4 thì làm Step 3. Ngược lại dừng task, giữ torch, và ghi kết quả vào commit message của `dump_predictions.py`.

- [ ] **Step 3 (chỉ khi khớp): Chuyển bản đóng gói sang numpy backend**

`ASLServer~/run_server.py`:
```python
import os

os.environ["KERAS_BACKEND"] = "numpy"  # verified equal to torch within 1e-4 (tools/dump_predictions.py)

from asl_server.server import main  # noqa: E402

if __name__ == "__main__":
    main()
```
Trong `asl_server.spec`, thêm `"torch"` vào `excludes`. Build lại bằng `build.ps1`, lặp lại Task 5 Step 4 (smoke test) và Task 13 Step 3 (build Windows).
Expected: dung lượng in ra khi build nhỏ hơn đáng kể so với lần trước; smoke test và game build vẫn đạt.

- [ ] **Step 4: Commit**

```powershell
cd "D:\Me\Do_An\Tiny_Swords_ASL"; git add "ASLServer~"; git commit -m "build(asl-server): use numpy keras backend in bundle to drop torch`n`nCo-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```

---

## Ghi chú tích hợp vào game lớn (sau khi xong)

Copy sang project khác:
1. Thư mục `Assets/_GAME/ASLRecognition/` (gồm `.meta`).
2. Thư mục `ASLServer~/` ở gốc project (đã có sẵn `dist/` hoặc chạy lại `build.ps1`).
3. Project đích cần: `com.unity.nuget.newtonsoft-json`, uGUI/TextMeshPro (đã import TMP Essentials), và một EventSystem trong scene.

Dùng từ code gameplay:
```csharp
[SerializeField] private AslRecognition.AslRecognizer asl;

private void OnEnable() => asl.OnSignRecognized += HandleSign;
private void OnDisable() => asl.OnSignRecognized -= HandleSign;

private void HandleSign(AslRecognition.AslSign sign)
{
    // sign.Label: "A".."Z", "del", "space" (Alphabet) hoặc một trong 120 từ (Words)
}
```
