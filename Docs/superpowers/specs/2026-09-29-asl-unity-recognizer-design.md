# ASL Recognizer cho Unity — Design Spec

**Ngày:** 2026-09-29
**Trạng thái:** Chờ review
**Phạm vi:** Tích hợp model nhận diện ASL (từ `D:\Do_An`, dựa trên `src/demo.py`) vào Unity dưới dạng prefab UI tái sử dụng được. Mỗi khi nhận được một kí hiệu ổn định → log chữ cái / từ ra.

---

## 1. Mục tiêu & phi mục tiêu

**Mục tiêu**
- Prefab `ASLRecognizerUI` kéo-thả vào scene bất kỳ: hiện webcam, nhận diện kí hiệu, log kí hiệu ổn định (Console + lịch sử trên UI).
- Hỗ trợ 2 chế độ, đổi được lúc runtime: **Alphabet** (29 nhãn) và **Words** (120 từ).
- Game lớn chỉ cần subscribe một event C# (`OnSignRecognized`) — không phụ thuộc vào cách model chạy.
- Chạy được ở bản build PC mà người chơi **không cần cài Python** (server Python đóng gói thành `.exe` trong `StreamingAssets`).

**Phi mục tiêu (YAGNI)**
- Không ghép chuỗi chữ (space/del chỉ được log như nhãn bình thường; game tự xử lý).
- Không chọn model CNN/LSTM/CNN+LSTM trong Unity — chỉ dùng `alphabet_cnn` và `words_cnn`.
- Không chạy model trực tiếp trong Unity (Sentis/ONNX) ở giai đoạn này — nhưng có interface `IAslBackend` để thay sau.
- Không build cho Mac/Linux/mobile.

## 2. Kiến trúc tổng thể

```
┌──────────────────────── Unity (process game) ────────────────────────┐
│ WebcamFeed ──JPEG──► WebSocketAslBackend ◄──JSON result──┐           │
│   │ (WebCamTexture)        │                             │           │
│   ▼                        ▼                             │           │
│ RawImage (UI)        AslRecognizer ──► SignStabilizer ──► OnSignRecognized
│                            │                                         │
│                     AslServerLauncher (start/stop process)           │
└────────────────────────────┼─────────────────────────────────────────┘
                             │ ws://127.0.0.1:<port>
┌────────────────────────────▼──── asl_server (Python process) ────────┐
│ unity_server.py → AslEngine: flip → MediaPipe → normalize → Keras     │
└──────────────────────────────────────────────────────────────────────┘
```

- **Unity giữ webcam** (`WebCamTexture`), hiển thị lên UI, gửi frame JPEG sang server.
- **Server Python** stateless theo frame (trừ buffer 30 frame của Words), trả kết quả JSON.
- Một frame "in-flight" tại một thời điểm: Unity chỉ gửi frame tiếp theo khi đã nhận kết quả frame trước → tự có backpressure, không dồn hàng đợi. Giới hạn thêm bởi `targetFps` (mặc định 20).

## 3. Phía Python — `ASLServer~/`

Thư mục nằm trong repo Unity, có dấu `~` nên Unity không import. **Không sửa repo `D:\Do_An`.**

```
ASLServer~/
├── asl_server/
│   ├── __init__.py
│   ├── layers.py        # NormalizeInput, DeltaFeatures, TemporalAttention (chép y nguyên từ train_words.py)
│   ├── features.py      # normalize_hand_landmarks, normalize_pose_landmarks (chép từ extract_word_landmarks.py)
│   │                    # + normalize_alphabet_hand (normalize_landmarks của demo.py)
│   ├── engine.py        # AslEngine: load model, process_frame()
│   ├── protocol.py      # encode/decode message
│   └── server.py        # websockets server, parse args, parent-pid watchdog
├── models/
│   ├── alphabet_cnn.keras   # chép từ D:\Do_An\models
│   └── words_cnn.keras
├── labels/
│   ├── alphabet.json        # 29 nhãn: A..Z, del, nothing, space
│   └── words.json           # 120 nhãn, lấy từ Docs/words_labels.txt (đã xác nhận khớp thứ tự train)
├── tests/                   # pytest
├── requirements.txt         # mediapipe==0.10.14, keras==3.14.1, torch (cpu), numpy, opencv-python, websockets
├── asl_server.spec          # PyInstaller spec
└── build.ps1                # build + copy sang Assets/StreamingAssets/ASLServer/
```

Chỉ phụ thuộc: mediapipe, keras, torch (CPU), numpy, opencv, websockets. **Bỏ** matplotlib/seaborn/sklearn/pandas (demo chỉ import chúng gián tiếp qua `train_words.py`/`extract_word_landmarks.py`).

### 3.1 AslEngine — tái hiện chính xác `demo.py`

`process_frame(jpeg_bytes, mode) -> dict`:
1. Decode JPEG → BGR (`cv2.imdecode`).
2. `cv2.flip(frame, 1)` — giống demo (demo xử lý trên frame đã lật gương). Unity gửi frame **chưa lật**.
3. BGR → RGB.
4. **Alphabet**: `mp.solutions.hands.Hands(max_num_hands=1, min_detection_confidence=0.5)`.
   - Không có tay → nhãn `nothing`, confidence 1.0, không chạy model (như demo).
   - Có tay: nếu handedness = `Left` thì `x = 1 - x`; normalize wrist-relative / scale theo landmark 9; predict `(1,21,3)`.
5. **Words**: `mp.solutions.holistic.Holistic(min_detection_confidence=0.5, min_tracking_confidence=0.5)`.
   - `extract_frame_landmarks` y như demo → vector 225, append vào `deque(maxlen=30)`.
   - Buffer chưa đủ 30 → trả `label=null`, `buffer_fill=n`.
   - Đủ 30 → predict `(1,30,225)` mỗi frame (sliding window, như demo).
6. **Tối ưu so với demo**: demo chạy cả Hands lẫn Holistic mỗi frame; engine chỉ chạy detector của mode hiện tại.
7. Đổi mode → xóa buffer Words.

Mỗi WebSocket connection có một `AslEngine` session riêng (buffer riêng). Model Keras được load **một lần** lúc khởi động server và dùng chung.

### 3.2 Server

- Lệnh: `asl_server.exe --port <p> [--parent-pid <pid>] [--host 127.0.0.1]`.
- Load model **trước** khi mở cổng (Unity chờ đến khi kết nối được = server đã sẵn sàng).
- In ra stdout `ASL_SERVER_READY port=<p>` khi sẵn sàng (Unity dùng để log/nhận biết).
- Watchdog: nếu `--parent-pid` được truyền, kiểm tra mỗi 2 giây (ctypes `OpenProcess` + `GetExitCodeProcess`); process cha chết → server tự thoát. Tránh server mồ côi khi Unity crash.
- Inference chạy trong thread pool (`asyncio.to_thread`) để không chặn event loop.
- `KERAS_BACKEND=torch` đặt trước khi import keras (giống demo).

### 3.3 Đóng gói

- PyInstaller **onedir** (không dùng onefile — onefile giải nén vào temp mỗi lần chạy, khởi động rất chậm).
- `--collect-data mediapipe` (file `.tflite`/`.binarypb` của Hands/Holistic), kèm `models/` và `labels/`.
- `build.ps1` build rồi copy `dist/asl_server/` → `Assets/StreamingAssets/ASLServer/`.
- `Assets/StreamingAssets/ASLServer/` được thêm vào `.gitignore` (dung lượng lớn, sinh lại được).
- Dung lượng dự kiến ~1 GB do torch CPU. **Tối ưu tùy chọn (bước cuối, có kiểm chứng):** thử `KERAS_BACKEND=numpy` — nếu output của 2 model khớp torch (sai số ≤ 1e-4 trên tập mẫu) thì bỏ torch khỏi bản đóng gói. Không khớp → giữ torch.

## 4. Giao thức WebSocket (v1)

Endpoint: `ws://127.0.0.1:<port>/`. Server chỉ bind `127.0.0.1`.

**Server → Unity, ngay sau khi kết nối**
```json
{"type":"hello","protocol":1,"labels":{"alphabet":["A",...,"space"],"words":["Airplane",...,"Yourself"]},"sequence_length":30}
```

**Unity → Server**
- Text: `{"type":"set_mode","mode":"alphabet"|"words"}` — mặc định `alphabet`.
- Binary: một frame JPEG (chưa lật gương, đúng chiều đứng).

**Server → Unity, mỗi frame binary**
```json
{
  "type": "result",
  "mode": "alphabet",
  "label": "A",            // null khi Words chưa đủ buffer
  "confidence": 0.97,
  "hand_present": true,
  "buffer_fill": 30,       // Alphabet luôn 0
  "hands": [[[x,y],...21 điểm]],  // toạ độ chuẩn hoá 0..1 trên frame ĐÃ lật gương, gốc trên-trái
  "pose": [[x,y],...33] | null,   // chỉ có ở Words
  "latency_ms": 38.2
}
```
**Lỗi:** `{"type":"error","message":"..."}` — ví dụ JPEG hỏng; connection vẫn giữ.

Toạ độ landmark trả về theo frame đã lật gương — khớp với cách Unity hiển thị (RawImage lật gương), nên overlay vẽ thẳng không cần đổi.

## 5. Phía Unity — `Assets/_GAME/ASLRecognition/`

```
Assets/_GAME/ASLRecognition/
├── Runtime/                       (asmdef: ASL.Runtime — refs: Newtonsoft.Json, UnityEngine.UI, Unity.TextMeshPro)
│   ├── AslMode.cs                 enum Alphabet, Words
│   ├── AslPrediction.cs           DTO kết quả thô từng frame
│   ├── AslSign.cs                 readonly struct: Label, Confidence, Mode, Time
│   ├── AslConnectionState.cs      enum Stopped, Starting, Connecting, Connected, Error
│   ├── IAslBackend.cs             interface backend (thay được bằng Sentis sau)
│   ├── AslProtocol.cs             parse/serialize JSON (Newtonsoft), pure C#
│   ├── WebSocketAslBackend.cs     ClientWebSocket, send/receive async, queue → main thread
│   ├── AslServerLauncher.cs       start/stop process server
│   ├── WebcamFeed.cs              WebCamTexture + encode JPEG
│   ├── SignStabilizer.cs          lọc kí hiệu ổn định, pure C#
│   ├── AslSettings.cs             ScriptableObject cấu hình
│   └── AslRecognizer.cs           MonoBehaviour facade — API cho game
├── UI/
│   ├── AslRecognizerView.cs       bind UI ↔ AslRecognizer
│   ├── LandmarkOverlay.cs         vẽ chấm landmark (pool Image)
│   └── AslSignConsoleLogger.cs    Debug.Log mỗi kí hiệu ổn định
├── Editor/                        (asmdef Editor-only)
│   └── AslPrefabBuilder.cs        menu "Tools/ASL/Build Recognizer Prefab" — sinh prefab bằng code
├── Prefabs/ASLRecognizerUI.prefab
├── Settings/AslSettings.asset
└── Tests/Editor/                  (asmdef test EditMode)
    ├── SignStabilizerTests.cs
    └── AslProtocolTests.cs
```

Toàn bộ nằm trong một thư mục + asmdef riêng → copy sang game lớn = copy thư mục này + `StreamingAssets/ASLServer/`.

### 5.1 API công khai (`AslRecognizer`)

```csharp
public AslMode Mode { get; }
public AslConnectionState State { get; }
public AslPrediction LatestPrediction { get; }
public Texture CameraTexture { get; }

public void SetMode(AslMode mode);    // reset stabilizer + gửi set_mode
public void StartRecognition();       // gọi tự động OnEnable nếu autoStart
public void StopRecognition();

public event Action<AslSign> OnSignRecognized;        // kí hiệu ổn định — thứ game dùng
public event Action<AslPrediction> OnPrediction;       // kết quả thô mỗi frame (debug/UI)
public event Action<AslConnectionState> OnStateChanged;
public UnityEvent<string> onSignRecognizedLabel;       // cho nối trong Inspector
```

Mọi event được gọi trên **main thread** (backend đẩy vào `ConcurrentQueue`, `AslRecognizer.Update` rút ra).

### 5.2 SignStabilizer — "kí hiệu ổn định"

Pure C#, không phụ thuộc Unity → test EditMode được. Tham số mỗi mode (trong `AslSettings`):

| Tham số | Alphabet | Words | Ý nghĩa |
|---|---|---|---|
| `minConfidence` | 0.80 | 0.60 | Dưới ngưỡng coi như "không có gì" |
| `stableFrames` | 8 | 6 | Số kết quả liên tiếp cùng nhãn để phát event (~0.4s / ~0.3s ở 20fps) |
| `ignoredLabels` | `nothing` | — | Không bao giờ phát |

Luật:
1. Kết quả hợp lệ = `label != null` && `confidence ≥ minConfidence` && `label ∉ ignoredLabels` && `hand_present`. Không hợp lệ → reset bộ đếm, và **nhả khoá** (xem 3).
2. Cùng nhãn hợp lệ liên tiếp `stableFrames` lần → phát `AslSign` (confidence = trung bình các frame trong chuỗi).
3. Sau khi phát nhãn X, X bị **khoá**: giữ nguyên tay thì không phát lại. Khoá được nhả khi có một chuỗi ổn định của nhãn khác, hoặc có một kết quả không hợp lệ (bỏ tay xuống / confidence thấp). → Muốn log "LL" thì phải hạ tay rồi làm lại.
4. `SetMode` / mất kết nối → reset toàn bộ.

### 5.3 WebcamFeed

- Chọn camera theo `deviceName` trong settings (rỗng = camera đầu tiên), yêu cầu 640×480 @ 30.
- Encode: copy `GetPixels32` vào `Texture2D` tái sử dụng → `ImageConversion.EncodeToJPG(quality 75)`. Xử lý `videoVerticallyMirrored` và `videoRotationAngle` để ảnh gửi đi đúng chiều đứng.
- Hiển thị: RawImage dùng `uvRect` để lật gương ngang (kiểu selfie), không tốn CPU.
- Không có webcam / bị từ chối quyền → state `Error` với thông báo rõ ràng trên UI.

### 5.4 AslServerLauncher

Ba chế độ (`AslSettings.launchMode`):

| Mode | Dùng khi | Hành vi |
|---|---|---|
| `BundledExe` | Bản build (mặc định) | Chạy `StreamingAssets/ASLServer/asl_server.exe` |
| `PythonScript` | Dev trong Editor | Chạy `<pythonPath> -m asl_server.server` với working dir `ASLServer~/` |
| `External` | Debug server thủ công | Không start process, chỉ kết nối tới `port` cố định |

- Port: tự lấy port trống (`TcpListener` port 0) trừ khi `External`.
- Truyền `--parent-pid` = PID của Unity.
- `CreateNoWindow`, redirect stdout/stderr → `Debug.Log("[ASLServer] ...")`.
- Kill process khi `OnDestroy`/`OnApplicationQuit`.
- Trong Editor mặc định `PythonScript`, trong build ép `BundledExe` (trừ khi chọn `External`).

### 5.5 Kết nối & lỗi

- Sau khi start process: thử kết nối mỗi 0.5s, timeout `startupTimeoutSec` = 60s (load TF/torch + model mất ~10–20s). UI hiện "Đang khởi động model…".
- Process chết / mất kết nối → state `Error`, UI hiện lỗi + nút "Thử lại" (restart process). Không tự restart vô hạn.
- Frame gửi đi không có phản hồi sau 2s → coi như mất kết nối.

### 5.6 Prefab `ASLRecognizerUI`

Root là một `Canvas` (Screen Space Overlay, sort order cấu hình được) — kéo vào scene là chạy. Game lớn có thể lấy `AslRecognizer` từ root.

```
ASLRecognizerUI (Canvas, CanvasScaler, GraphicRaycaster, AslRecognizer, WebcamFeed, AslServerLauncher, AslSignConsoleLogger)
└── Panel (AslRecognizerView) — neo góc phải-dưới, kích thước mặc định 480×520
    ├── Header: StatusDot + StatusText ("Connected · 18 fps · 35 ms")
    ├── CameraView (RawImage, AspectRatioFitter)
    │   └── LandmarkOverlay
    ├── CurrentPrediction (TMP): "A  97%" / "Collecting 12/30"
    ├── ModeToggle: [Alphabet] [Words]
    ├── History (ScrollRect, 20 mục gần nhất, mới nhất ở trên): "Hello  82%  12:03:05"
    └── RetryButton (chỉ hiện khi Error)
```

- Prefab được sinh bằng `AslPrefabBuilder` (Editor script) để có thể dựng lại khi đổi layout; sau khi sinh, chỉnh tay trong Unity bình thường.
- Dùng TextMeshPro (cần import TMP Essential Resources một lần).
- `AslRecognizerView.SetPanelVisible(bool)`: ẩn UI nhưng vẫn nhận diện (cho game lớn dùng HUD riêng).

## 6. Kiểm thử

**Python (`ASLServer~/tests`, pytest)**
- `features`: normalize trả đúng shape, tay rỗng → zeros (khớp hành vi gốc).
- `engine` với ảnh thật trong `D:\Do_An\Data\alphabet\asl_alphabet_test` (vài ảnh A, B, L…): dự đoán đúng nhãn. Test skip nếu thiếu thư mục.
- `engine` Words: 30 frame giả → `label` khác null ở frame 30, `buffer_fill` tăng dần, đổi mode xóa buffer.
- `protocol`/`server`: client websockets thật kết nối → nhận `hello` có 29 + 120 nhãn; gửi JPEG → nhận `result`; gửi rác → nhận `error` và connection vẫn sống.
- So sánh số học: output `AslEngine` ≡ output logic `demo.py` trên cùng landmark (đảm bảo không lệch pipeline).

**Unity (EditMode)**
- `SignStabilizerTests`: phát sau đúng N frame; không phát khi dưới ngưỡng; không phát `nothing`; khoá/nhả khoá; reset khi đổi mode; flicker 1 frame nhãn khác làm reset đếm.
- `AslProtocolTests`: parse `hello`/`result`/`error`, `label` null, thiếu `pose`.

**Thủ công (scene `TestCam.unity`)**
- Kéo prefab vào, Play: thấy camera, trạng thái Connected, làm A/B/L → Console log `[ASL] Alphabet: A (0.97)`.
- Chuyển Words, làm "Hello"/"Yes" → log từ.
- Tắt server giữa chừng → UI báo lỗi, bấm Thử lại → hồi phục.
- Build Windows → chạy `.exe` trên máy không mở Python → vẫn hoạt động.

## 7. Rủi ro đã biết

| Rủi ro | Giảm thiểu |
|---|---|
| Words: tốc độ frame Unity (~20fps) khác lúc train (30 frame uniform-sampled từ clip) → window 1.5s có thể khác độ dài clip | `targetFps` cấu hình được; demo gốc cũng dùng sliding window theo camera fps. Chỉnh sau khi test thật. |
| Bản build nặng (~1GB, torch) | Thử numpy backend ở bước cuối (mục 3.3). |
| Khởi động server chậm (10–20s) | UI trạng thái "Đang khởi động"; game lớn nên start prefab sớm (ví dụ ở scene Loading). |
| Antivirus chặn `.exe` PyInstaller | Ghi chú trong README; onedir ít bị hơn onefile. |
| Webcam bị app khác chiếm | Báo lỗi rõ trên UI. |
| `features/words_*.npz` trong `D:\Do_An` là bản cũ 100 nhãn → `demo.py` gốc đang in sai tên từ | Không dùng npz; nhãn lấy từ `Docs/words_labels.txt` (120, đã đối chiếu khớp `asl_link_tutorial.json`). |

## 8. Điều chỉnh khi lập plan (ghi đè các mục trên nếu mâu thuẫn)

1. **Vị trí bản đóng gói server (ghi đè 3.3, 5.4):** `build.ps1` chỉ build ra `ASLServer~/dist/asl_server/`. Không copy vào `Assets/StreamingAssets` (Unity sẽ import ~1GB, sinh hàng nghìn file `.meta`). Một Editor build hook copy thư mục đó vào `<Game>_Data/StreamingAssets/ASLServer/` khi build Windows. Chế độ `BundledExe` trong Editor chạy thẳng `ASLServer~/dist/asl_server/asl_server.exe`.
2. **Component (ghi đè 5.6):** `AslServerLauncher`, `WebSocketAslBackend`, `WebcamFeed` là class C# thường do `AslRecognizer` sở hữu, không phải MonoBehaviour. Root prefab chỉ có `AslRecognizer`, `AslSignConsoleLogger`, `AslRecognizerView`.
3. **Timeout phản hồi (ghi đè 5.5):** `responseTimeoutSec` mặc định 5s (không phải 2s), vì lần đầu chuyển sang Words, MediaPipe Holistic khởi tạo mất ~1–2s.
4. **Chữ trên UI bằng tiếng Anh:** font mặc định của TextMeshPro không có dấu tiếng Việt, nên sẽ hiện ô vuông.
5. **Bỏ xử lý `videoRotationAngle`:** webcam PC luôn báo 0°. Vẫn xử lý `videoVerticallyMirrored`.
