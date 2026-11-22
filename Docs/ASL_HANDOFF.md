# ASL Recognizer — Bàn giao giữa các session

Cập nhật: 2026-10-09. Đọc file này trước khi làm tiếp tính năng nhận diện ký hiệu ASL.

## 1. Đã làm xong

Mục tiêu: tích hợp model ASL (project train gốc ở `D:\Do_An`, chạy bằng `src/demo.py`) vào
webcam của Unity dưới dạng **prefab UI dùng lại được**. Mỗi ký hiệu ổn định sẽ log ra chữ cái
hoặc từ.

Kiến trúc: **Unity giữ webcam** và gửi JPEG qua WebSocket `127.0.0.1` tới **server Python**
(MediaPipe + onnxruntime; trước 2026-10-09 là Keras CNN). Server trả JSON về, `SignStabilizer` lọc, rồi phát `OnSignRecognized`.

| Tài liệu | Nội dung |
|---|---|
| `Docs/superpowers/specs/2026-09-29-asl-unity-recognizer-design.md` | Spec. **Mục 8 ghi đè các mục trước** |
| `Docs/superpowers/plans/2026-09-29-asl-unity-recognizer.md` | Plan 14 task (Task 14 đã bỏ qua) |
| `Docs/ASL_SETUP.md` | Hướng dẫn cài đặt / sử dụng / xử lý sự cố cho người khác |
| `ASLServer~/README.md` | Ghi chú kỹ thuật của server |

Code:
- `ASLServer~/`: server Python.
  - `asl_server/` gồm features, layers, models, engine, protocol, server.
  - `models/` chứa `alphabet_cnn.onnx` (+ `alphabet_cnn.keras` làm nguồn xuất) và `words_v4/`; `labels/` chứa nhãn.
  - `tests/`: pytest (61 test từ 2026-10-09).
  - `build.ps1`: build ra `dist/` (397 MB từ 2026-10-09, gitignore).
- `Assets/_GAME/ASLRecognition/` (asmdef `ASL.Runtime`, namespace `AslRecognition`):
  - `Runtime/`: AslRecognizer, AslProtocol, SignStabilizer, AslSettings, AslServerLauncher,
    WebSocketAslBackend, WebcamFeed.
  - `UI/`: AslRecognizerView, LandmarkOverlay, AslSignConsoleLogger.
  - `Editor/`: AslPrefabBuilder (menu *Tools > ASL > Build Recognizer Prefab*), AslServerBuildHook.
  - `Prefabs/ASLRecognizerUI.prefab`, `Settings/AslSettings.asset`.
  - `Tests/Editor/`: 22 EditMode test.
- `Assets/TextMesh Pro/` đã import.

Commit (branch `Quynh`, **đã push**): `4c50642` server → `b805303` core Unity →
`5a17d60` TMP → `290d0dd` UI/prefab → `aa0d630` docs → `67b75c7` scene TestCam (user).

Đã kiểm chứng:
- pytest 40/40, EditMode 22/22, compile sạch.
- `asl_server.exe` chạy được: smoke test ra `hello 1 29 120`; watchdog tự thoát khi tiến trình cha chết.
- Build Windows batchmode thành công, hook chép server vào `ASLTest_Data/StreamingAssets/ASLServer`.
- Build fail sớm, kèm thông báo rõ, khi thiếu `dist/`.

## 2. Lỗi kết nối trong Editor: ĐÃ HẾT (2026-10-06)

Lỗi cũ: Play ở chế độ PythonScript → `Could not connect to model server within 60s`.
User xác nhận đã hết lỗi; Alphabet nhận diện khá đúng, Words lúc đúng lúc sai.

Nguyên nhân gần như chắc chắn là **khởi động chậm**, không phải treo hay lỗi handshake:
- Chạy giả lập Unity (pipe + không console) ngoài Unity: tới `ASL_SERVER_READY` mất 43 giây.
  Tải model chỉ mất 0,7 giây; thời gian còn lại là import.
- `python -X importtime`: `mediapipe/tasks/python/core/optional_dependencies.py` import
  `tensorflow` (chỉ vì máy có cài) → kéo theo tf-keras + jax. Riêng keras + torch mất khoảng 10 giây.

Đã sửa (chưa commit):
- `asl_server/__init__.py` chặn import tensorflow (`sys.modules["tensorflow"] = None`).
  Import còn khoảng 8 giây.
- `server.py` in `Importing libraries (Python x at path)...` → `Loading models... (imports took Ns)`
  → `ASL_SERVER_READY port=N`. Import nặng chuyển vào `main()`.
- Unity: `AslServerLauncher.Stage` đọc các dòng trên (`AslProtocol.ParseStartupLine`).
  `AslRecognizer` chờ dòng READY (tối đa `startupTimeoutSec`, mặc định **180**), sau đó mới
  kết nối (tối đa 10 giây). UI hiện giai đoạn + số giây. Mode External giữ cách poll cũ.
- Test: pytest 42/42 (thêm `tests/test_startup.py`). EditMode thêm 6 case `ParseStartupLine`.

## 2b. Words v4 đã tích hợp (2026-10-08, commit `1671a9b` + commit Words v4)

Model Words mới từ `D:\Do_An` (commit `22ab122`, nhánh main) thay hoàn toàn `words_cnn.keras` (120 từ):
- 100 từ + lớp `NONE`. 93,9% trên người ký chưa từng thấy (bản cũ ~36–41%).
- Holistic 104 điểm → `SignSegmenter` (giơ tay → ký → hạ tay/dừng) → 808 đặc trưng → 6 ONNX.
- **Ảnh không lật** (Alphabet vẫn lật). Landmark gửi về Unity được lật x để vẽ đúng trên view gương.
- Unity gửi khung 640×480 nguyên tỉ lệ; script gốc resize 640×360 (méo tỉ lệ nếu camera 4:3). Chưa đo khác biệt.

Server (`ASLServer~`):
- `asl_server/words_v4/`: `landmarks.py`, `features.py`, `segmenter.py`, `layout.py` chép nguyên văn
  (chỉ đổi import); `ensemble.py` (onnxruntime).
- `models/words_v4/`: 6 ONNX + `labels.json` + `calibration.json`.
- Đã xoá `words_cnn.keras`, `labels/words.json`, `layers.py`.
- Protocol **v2**:
  - `hello.words` = `none_label`, `labels_version`, `max_segment_frames`, `thresholds`, `confusers`.
  - Result Words có `segment_active` và `word` = {`logits`, `top` (3), `frames`}; trường `word` chỉ có
    ở frame vừa kết thúc một đoạn.
- `tests/test_words_v4.py` so với golden `tests/fixtures/words_v4_golden.npz`. Fixture sinh bằng
  `tools/make_words_v4_fixture.py` từ code gốc (chỉ đọc `D:\Do_An`). pytest 44/44.
- `requirements.txt`: `onnxruntime==1.30.0` và **`protobuf<5`**. onnxruntime kéo protobuf 7, làm hỏng
  mediapipe 0.10.14; đã hạ về 4.25.9 trên máy dev.

Unity:
- `AslRecognizer.OnWordSegment` (mỗi đoạn) và `VerifyWord(target, segment)` cho gameplay.
  Quy tắc trong `AslWordVerifier`: top 3 → softmax trên [target, confusers, NONE] → ≥ ngưỡng của từ.
- Nhận diện tự do: log nhãn tốt nhất nếu khác NONE và ≥ `AslSettings.wordsMinConfidence` (0.5).
  Đã bỏ `SignStabilizer` cho Words.
- View hiện "Signing... n/64", top 3 của đoạn gần nhất, hoặc gợi ý cách ký.
  `AslSignConsoleLogger` log top 3 của mọi đoạn.
- EditMode: 40 test. Đã chạy ngoài Unity bằng Roslyn của Unity + runner reflection (xem mục 5);
  chưa chạy trong Test Runner.

Nhận diện sớm (2026-10-08, sau lần test đầu: 10 fps, nhiều đoạn chạm 64 frame vì hạ tay mà tay vẫn
trong khung, người ký phải ký lặp 4–5 lần):
- `asl_server/segmenting.py` `GameSegmenter`: lớp con của `SignSegmenter` (file gốc giữ nguyên). Thêm luật:
  tay hạ dưới đường giữa vai và hông `LOWER_FRAMES` = 3 frame thì kết thúc đoạn. Vị trí cơ thể không xác
  định thì không tính là đã hạ tay.
- Chấm sớm (`engine.EARLY_EVERY` = 4): khi đoạn đang ghi đã có ≥ 10 frame và đủ chuyển động, chấm
  các frame đã ghi. Kết quả `word` có `partial: true` và `segment` (id của lần ghi).
  `AslSession(models, lower_frames=None, early_every=None)` cho hành vi y hệt `realtime_words.py`.
- Unity:
  - `AslWordSegment.IsPartial` / `SegmentId`.
  - `VerifyWord` trên kết quả chấm sớm dùng `AslWordVerifier.VerifyEarly`: từ mục tiêu phải đứng đầu với
    xác suất ≥ 0.8 (`wordsEarlyAcceptProbability`).
  - Nhận diện tự do dùng `AslWordSignFilter`: 2 lần chấm sớm liên tiếp cùng từ, xác suất ≥ 0.9; nếu không
    thì dùng kết quả cuối ≥ 0.5. Mỗi lần ghi log tối đa một từ.
- Test: pytest 52, EditMode 53 (chạy ngoài Unity).
- Chưa đo trên người thật: luật hạ tay và chấm sớm có làm giảm độ chính xác không. Việc tiếp theo là
  ghi lại các đoạn ký để đối chiếu offline.

Tốc độ (2026-10-08, commit `020c63f` + pipelining):
- Đo Holistic ngoài Unity: ~55 ms/frame (máy train 47 ms). Trong Unity Play: ~130 ms (Unity tranh CPU).
- `server.boost_process()`: tắt power throttling + priority above normal → Editor ~85 ms, bản build ~65 ms.
- Server in `[stats]` mỗi 100 frame (decode / mediapipe / total / idle). Unity log độ phân giải webcam và thời
  gian nén JPEG (~7–11 ms).
- Pipelining: `AslFrameFlow` + `AslSettings.maxFramesInFlight` = 2. Idle giữa 2 frame 15–19 ms → ~3 ms.
  Editor ~12,7 fps; bản build ước tính ~14–15 fps (chưa đo).
- Còn có thể thử: giới hạn số job worker của Unity khi đang nhận diện (ảnh hưởng toàn game).

Rủi ro / cần đo khi test thật:
- **fps 10, server 106 ms/frame** (máy train: Holistic 47 ms). Nghi Windows EcoQoS (server chạy nền,
  không cửa sổ, CPU hybrid i5-13500H) hoặc Unity chiếm CPU. Script đo:
  `ASLServer~/tools/bench_holistic.py` (A: 640×480, B: 640×360, C: tắt power throttling). Chưa chạy vì cần
  user ngồi trước webcam và dừng Play.
- 70/100 từ có ngưỡng 0: chỉ cần lọt top 3 là chấp nhận, kể cả khi NONE đứng đầu.
  Có thể cần thêm điều kiện chặn NONE.
- fps thực trong Unity (gửi frame và chờ kết quả rồi mới gửi tiếp). Bộ cắt đoạn đếm theo frame, được chỉnh cho khoảng 20 fps.
- Ngồi gần webcam thì hông ra khỏi khung: điều kiện "giơ tay" dựa trên đường giữa vai và hông.
- Giấy phép ASL Citizen: chỉ phi thương mại.

## 2c. Alphabet chạy bằng ONNX, bỏ keras + torch (2026-10-09, commit `8035ccb`, chưa push)

- `tools/export_alphabet_onnx.py` xuất `models/alphabet_cnn.keras` → `models/alphabet_cnn.onnx` (758 KB,
  input `input_layer` [batch,21,3], output softmax 29). Xuất bằng `model.export(format="onnx")` (torch exporter).
  - Cần gói `onnx`, **không cài vào site-packages**: onnx mới kéo numpy 2.4 (hỏng mediapipe) và ml_dtypes mới
    (hỏng tensorflow 2.16). Cách làm: `pip install --no-deps --target <thư mục> onnx==1.17.0` rồi đặt
    `PYTHONPATH` chỉ khi chạy script (README server, mục *Updating the Alphabet model*).
- `tests/test_alphabet_onnx.py`: so Keras/ONNX trên 300 bộ landmark ngẫu nhiên và trên ảnh mẫu
  `D:\Do_An\Data\alphabet\asl_alphabet_test` (MediaPipe chỉ thấy tay ở 14/28 ảnh). Sai lệch tối đa 8e-17,
  argmax trùng hết. Tự skip nếu máy không có keras.
- `tests/test_models.py::test_models_run_without_keras_or_torch`: chạy `AslModels.load()` khi chặn
  keras/torch/h5py.
- `models.py`: alphabet dùng `onnxruntime.InferenceSession` (1 thread). Đã bỏ keras/torch/h5py khỏi
  `requirements.txt`; spec bỏ `collect_submodules("keras")`, chỉ đóng gói file ONNX (không kèm `.keras`),
  exclude keras/torch/h5py/tensorflow/jax...
- Bỏ `KERAS_BACKEND` ở `asl_server/__init__.py`, `tests/test_startup.py` và `AslServerLauncher.cs`.
  Vẫn giữ việc chặn import tensorflow trong `__init__` (mediapipe vẫn import nếu máy có cài).
- Kiểm chứng: pytest 57/57; EditMode 61/61 (chạy ngoài Unity); exe mới nhận đúng ảnh mẫu B/L/Y/F/W.
  User đã build lại game và chạy (2026-10-09 00:39): server khởi động bình thường, Words chạy ổn định.

| Số đo | Trước | Sau |
|---|---|---|
| `dist/asl_server` | 941 MB, 4064 file | **397 MB**, 392 file |
| imports, exe chạy riêng (lần đầu / các lần sau) | 13,1 s / ~5,5 s | **5,3 s / 1,5 s** |
| imports, `python -m asl_server.server` (các lần sau) | ~7,5 s | **~1,3 s** |
| imports trong bản build game (Player.log) | 21,6 s | **6,8 s** |
| Holistic trong bản build, chế độ Words (median `[stats]`) | 63–66 ms | 57–62 ms (cùng điều kiện? chưa chắc) |

Thư mục nặng còn lại trong `dist`: cv2 138 MB (opencv-python **và** opencv-contrib-python cùng cài trên máy dev),
mediapipe 92, models 40, numpy.libs 36, onnxruntime 36, PIL 11, matplotlib 11.

## 2d. WebcamFeed: nén JPEG trên CPU, chỉ gửi frame mới (2026-10-09, commit `cc5c556`, chưa push)

- `WebcamFeed.EncodeFrame(pixels, w, h, verticallyMirrored, quality)`: `ImageConversion.EncodeArrayToJPG`
  (`GraphicsFormat.R8G8B8A8_SRGB`) trực tiếp trên mảng `GetPixels32`; bỏ `Texture2D` + `SetPixels32` + `Apply`
  (upload GPU mỗi frame).
- `WebcamFrameTracker` (thuần C#): ghi nhận `didUpdateThisFrame` theo `Time.frameCount`; mỗi frame camera chỉ
  gửi một lần. Frame mới đến lúc server bận thì được giữ lại, gửi ở frame Unity sau (không phải chờ frame camera
  kế tiếp). `AslRecognizer.Update` gọi `_webcam.Poll()` mỗi frame và gửi khi `HasNewFrame`.
  Watchdog "Webcam is not delivering frames" vẫn dựa trên `HasFrame` như cũ.
- Test: `WebcamFrameTrackerTests` (6, chạy ngoài Unity) và `WebcamJpegTests` (4, `[Category("NeedsUnity")]`, chỉ
  chạy được trong Test Runner): hướng ảnh (đỏ dưới/xanh trên), lật khi `videoVerticallyMirrored`, màu trung gian
  giống cách cũ. Ngoài Unity: 67 pass, 4 skip.
- User chạy `WebcamJpegTests` trong Test Runner: 4/4 pass.
- Đo A/B trong **cùng một lần Play** (Editor, Words, luân phiên 2 cách nén mỗi 100 frame, 17 cửa sổ; code A/B đã gỡ):
  - Nén: array 7,2 ms vs texture 8,4 ms (trung bình) → nhanh hơn ~1,2 ms. `GetPixels32` chỉ ~0,9 ms; phần còn
    lại (~6,3 ms) là nén JPEG trên CPU. Cỡ JPEG như nhau (~26 KB), thời gian decode ở server như nhau.
  - **Webcam chỉ giao 15 frame/s** (yêu cầu 30) ở mọi cửa sổ. Server ~75–88 ms/frame (≈ 11–13 frame/s), có lúc
    57 ms (≈ 17/s): khi đó camera là giới hạn.
  - User thấy fps trên panel giảm nhẹ. Panel fps = số kết quả/giây. Code cũ gửi lại frame camera cũ (ảnh trùng)
    mỗi khi server rảnh, nên fps cao hơn nhưng không thêm thông tin; ảnh trùng còn làm bộ cắt đoạn Words thấy
    "đứng yên" giả và đếm frame sai. Giữ cách mới.
  - Muốn tăng fps thật: làm webcam giao 30 frame/s (thường do thiếu sáng → phơi sáng lâu, hoặc chế độ của
    camera). Chưa kiểm tra.
- Dòng log `[ASL] Webcam JPEG encode` giờ có thêm: thời gian `GetPixels32`, cỡ JPEG, số frame camera mới/giây,
  số frame gửi/giây, fps của Unity.

## 2e. Khai báo prototype kernel32 trong server.py (2026-10-09, commit `a17e7b3`, chưa push)

- `server._kernel32()` (cache bằng `functools.cache`): instance riêng `ctypes.WinDLL("kernel32", use_last_error=True)`,
  khai báo `restype`/`argtypes` bằng `ctypes.wintypes` cho `OpenProcess`, `GetExitCodeProcess`, `CloseHandle`,
  `GetCurrentProcess`, `SetProcessInformation` (tham số thứ 2 là enum → `c_int`), `SetPriorityClass`.
  `is_process_alive` và `boost_process` dùng instance này, không còn đụng vào `ctypes.windll.kernel32` dùng chung.
  Trước đó `OpenProcess` trả về `c_int` mặc định, nên HANDLE 64-bit có thể bị cắt.
- Test mới (`tests/test_server.py`):
  - `test_kernel32_prototypes_are_declared`: prototype đúng kiểu.
  - `test_server_leaves_the_shared_kernel32_alone`: không sửa `windll.kernel32`. Code cũ fail ở `GetCurrentProcess`.
  - `test_is_process_alive_is_false_for_pids_that_cannot_be_opened[0, 0xFFFFFFF0]`: trả về False, không ném lỗi.
    Code cũ cũng pass (ctypes tự cắt int thừa), test này chỉ để giữ hành vi.
  - Chưa test được trường hợp "không có quyền": `PROCESS_QUERY_LIMITED_INFORMATION` mở được gần như mọi tiến trình.
    Nếu `OpenProcess` fail thì code đi cùng nhánh trả về False.
- Kiểm chứng: pytest 61/61. `dist` build lại (397 MB). Chạy exe với `--parent-pid` của tiến trình đã chết:
  in `ASL_SERVER_READY` rồi `Parent process N exited, shutting down.`, exit 0 sau 6,9 s tính cả lúc khởi động.
  Với tiến trình cha còn sống: server vẫn chạy sau 6 s; kill cha → server thoát sau 0,2 s.

## 2f. Nối bộ nhận diện vào popup (2026-10-28, chưa commit)

Kế hoạch: `Docs/superpowers/plans/2026-10-28-recognizer-popups.md` (ledger `.superpowers/sdd/2026-10-28-recognizer-popups/progress.md`).

- Server làm nóng bộ dò: `engine.Detectors` (Hands + Holistic, tạo một lần, dùng chung cho mọi kết nối)
  được tạo và chạy 1 ảnh đen trước `ASL_SERVER_READY`. Dòng mới `Warming up detectors...` →
  `ServerStartupStage.WarmingUp`. Đo trên bản exe: warm-up **0,3 s**, imports 6,0 s. `AslSession(models,
  detectors=None)` giữ hành vi cũ (tự tạo, tự đóng). pytest 63/63. dist build lại (397 MB).
- `AslRecognizer`:
  - `SetPaused(bool)` / `Paused`: tắt webcam và ngừng gửi frame, server và socket vẫn giữ. Bật lại thì gửi lại
    `set_mode` để server reset bộ cắt segment.
  - `startPaused`: bật trong prefab `SignInput`.
  - `CameraError`: webcam không mở được, hoặc ngừng giao frame. Trước đây trường hợp này gọi `Fail()` và làm sập
    server; giờ server vẫn chạy, `SetPaused(false)` thử mở lại webcam.
  - `ModeSwitchPending` / `LastModeSwitchSeconds`: log `[ASL] Mode switch to X: N ms`.
- UI (`Assets/_GAME/UI/Runtime/SignInput/`): `SignInputService` + prefab `SignInput` (menu *Tools/SignQuest/UI/Build
  SignInput Prefab*); tách lần ký, chấm điểm, chọn lựa chọn, trạng thái tiếng Việt và tự thử lại 1 lần. Scene
  `UITest_LiveSign` (menu *Build UITest_LiveSign*): L/P/E/D/S/W mở popup, F2 bảng debug.
- Kiểm trong Play (Editor, 2026-10-28):
  - Server READY sau ~5 s, warm-up 0,8 s.
  - Tạm dừng: tắt webcam đúng.
  - Practice ký HELLO được "Ok, 98 điểm (c 0,96 s 0,93 v 1,00)".
  - Kill server: tự thử lại 1 lần. Kill lần hai ngay sau đó: hiện "Máy nhận diện không phản hồi · R để thử lại";
    `Retry` khởi động lại được.
- Chưa đo được độ trễ chuyển chế độ sạch: số đo bị lẫn thời gian bật webcam và lúc Editor bị pause / throttle
  (1,5 s). Cần đo khi chơi thật, với cửa sổ Unity giữ focus.
- EditMode trong Unity: 276/276.

## 2g. Giảm phụ thuộc vào tốc độ máy (2026-11-03, chưa commit)

Nút thắt là Holistic (MediaPipe Python, trên Windows chỉ chạy CPU), không phải ONNX. Hai việc đã làm:

- **Giới hạn fps của Unity khi đang nhận diện**: `AslSettings.maxUnityFps` (mặc định 60, 0 = tắt).
  `UnityFrameRateCap.Decide` giữ vSync nếu vSync đã giữ game ≤ giới hạn (màn 60 Hz → bản build không đổi gì),
  ngược lại tắt vSync và đặt `targetFrameRate`. Trong Editor, Game view không theo vSync nên luôn bị giới hạn.
  Khôi phục khi `TearDown`. Log `[ASL] Unity frame rate capped at N fps while recognizing`.
  EditMode (ngoài Unity) 75 pass, 4 skip.
- **Bộ cắt đoạn Words theo thời gian**: các ngưỡng đếm frame được chỉnh ở khoảng 20 fps
  (`realtime_words.py`). `GameSegmenter.set_fps(fps)` đổi tỉ lệ `rise/lost/still/min/lower_frames` theo
  fps / 20 (fps kẹp trong 5–30, có số tối thiểu `SCALED_MIN`), áp dụng khi segmenter ở IDLE (không đổi giữa
  đoạn). `max_frames` (64) giữ nguyên vì là độ dài input của model. `FrameRateMeter` đo nhịp frame
  (trung bình trượt; khoảng nghỉ > 1 s không tính), reset khi đổi chế độ. `AslSession(adapt_to_fps=True)`;
  `adapt_to_fps=False` + `lower_frames=None` + `early_every=None` = y hệt `realtime_words.py`.
  Ví dụ ở 10 fps: 2/3/5/5/2 thay vì 3/6/10/10/3. Ký ngắn 0,7 s ở 10 fps trước bị bỏ (7 < 10 frame), giờ được giữ.
  Dòng `[stats]` có thêm `stream N fps` và số frame hiện tại của segmenter. pytest 78/78, dist build lại.
- Chưa làm: không nội suy đặc trưng về 30 fps (tác giả model đo thấy giảm độ tin cậy ở 19 fps); `EARLY_EVERY`
  vẫn tính theo frame (chấm mỗi frame trên máy chậm sẽ còn chậm hơn).
- Cần đo khi chơi thật: `[stats]` mediapipe ms trước/sau khi giới hạn fps (Editor), và Words trên máy chậm.

## 3. Checklist test thủ công (chưa làm, cần người ngồi trước webcam)

1. Scene `TestCam.unity` đã có prefab (commit `67b75c7`). Kiểm tra có **EventSystem** chưa
   (*GameObject > UI > Event System*), nếu thiếu thì các nút không bấm được.
2. Play → trạng thái chuyển vàng rồi xanh "Connected ~15–20 fps". Camera lật gương; chấm landmark nằm đúng trên tay.
3. Alphabet: làm B, L, Y, A, mỗi chữ phải log đúng 1 lần. Giữ nguyên tay thì không log lặp; hạ tay rồi làm lại thì log lại.
   Chữ A **không có** trong test tự động, vì MediaPipe không phát hiện được tay trong ảnh mẫu A/C/D/E.
4. Words: giơ tay → ký HELLO / YES / THANK-YOU → hạ tay. Panel hiện "Signing..." rồi top 3;
   Console có dòng `[ASL] Words segment (...)`. Ghi lại kết quả 31 từ của game và fps.
5. Kill `python.exe` của server → UI chuyển đỏ, hiện Retry; bấm Retry thì kết nối lại được.
   Dừng Play → server tự tắt.
6. Chỉnh `stableFrames` / `minConfidence` trong `AslSettings.asset` nếu cần.
7. (Tuỳ chọn) Đặt BundledExe trong Editor; build game với scene có prefab; chạy `.exe` trên máy khác.

## 4. Việc còn lại / ý tưởng cải tiến

- ~~Bỏ torch~~: xong 2026-10-09 (mục 2c).
- Có thể giảm thêm `dist`: cv2 138 MB có thể do cài cả opencv-contrib-python; xem lại nếu cần.
- Lỗi phụ đã ghi nhận, chưa sửa:
  - ~~`OpenProcess` trong watchdog (`server.py`) chưa khai báo `restype`~~: đã sửa (mục 2e).
  - Trỏ `pythonExecutable` vào python của venv → tiến trình server có thể bị mồ côi.
  - ~~`WebcamFeed` upload texture lên GPU mỗi frame, chưa kiểm tra `didUpdateThisFrame`~~: đã sửa (mục 2d).
  - `EncodeArrayToJPG` an toàn khi gọi từ thread khác: có thể đưa việc nén ra khỏi main thread nếu cần.
  - Chưa test đường dẫn cài đặt chứa ký tự tiếng Việt (MediaPipe).
  - `AslPrefabBuilder` không dọn dẹp khi gặp exception, và không kiểm tra lại các reference sau khi gán.
- `Assets/_Recovery/` chưa được git theo dõi (scene khôi phục sau khi Unity crash): xem rồi xoá hoặc giữ.

## 5. Lưu ý môi trường (quan trọng cho agent)

- Unity `D:\Downloads\6000.3.7f1\Editor\Unity.exe`. **Editor GUI phải đóng** thì mới chạy batchmode được
  (compile/test/build). Lệnh mẫu nằm ở mục *Global Constraints* trong plan.
  - Kết quả test xem trong `Logs/asl-tests.xml`; `$LASTEXITCODE` của PowerShell có thể bị trống.
  - Không chạy 2 Unity cùng lúc, vì chúng dùng chung `Logs/asl-*.log`.
  - Batchmode build làm sinh `Assets/Resources/PerformanceTestRun*.json`: nhớ xoá.
  - Batchmode có thể bật `ProjectSettings/UnityConnectSettings.asset` (`m_Enabled`): nhớ revert.
- UnityMCP thường **không kết nối được**. Nếu cần thao tác Editor mà Editor đang mở, nhờ user làm.
- Python: `C:\Users\Admin\AppData\Local\Programs\Python\Python311\python.exe` (3.11, đã có đủ thư viện,
  gồm onnxruntime 1.30.0 + protobuf 4.25.9). Env `asl-words` của repo train **không có** trên máy này.
- Chạy script của `D:\Do_An`: đặt `PYTHONDONTWRITEBYTECODE=1`, nếu không sẽ sinh `__pycache__` trong repo đó.
- Compile/chạy EditMode test khi Editor đang mở: dùng `Editor/Data/DotNetSdkRoslyn/csc.dll` qua
  `Editor/Data/NetCoreRuntime/dotnet.exe`. Tham chiếu: `NetStandard/ref/2.1.0/netstandard.dll`,
  `NetStandard/compat/2.1.0/shims/netfx/mscorlib.dll`, `Managed/UnityEngine/*.dll`, Newtonsoft + nunit
  trong `Library/PackageCache`, TMP + UI trong `Library/ScriptAssemblies`. Sau đó chạy các method
  `[Test]`/`[TestCase]` bằng reflection.
  - Gọi `csc.dll` trực tiếp **không** sinh compiler server (đã kiểm tra). Nhưng nếu Unity báo
    "Copying the file failed: Assembly-CSharp.dll ... being used by another process", hãy tìm tiến trình
    `dotnet exec ...DotNetSdkRoslyn\VBCSCompiler.dll` có tiến trình cha đã chết rồi tắt nó.
    Lần 2026-10-08, tiến trình đó khởi động cùng giây với các MSBuild node của VS Code C# Dev Kit
    (csproj của Unity trỏ tới Roslyn của Unity).
  **Từ 2026-10-09 đã có sẵn:** `sh "Tools~/EditModeTests/run.sh"` (Git Bash, ở gốc repo). In `FAIL ...` từng
  test hỏng + `passed N, failed M`, exit 0 khi tất cả pass (đã kiểm tra runner bắt được assert lỗi và
  exception). Xem `Tools~/EditModeTests/README.md`. Thư mục này **chưa commit** (user chọn tạm giữ ngoài git).
  PyInstaller build: trước đây ~10 phút; từ khi bỏ torch còn ~2 phút. Gọi qua `powershell.exe -File`.
- **Không sửa gì trong `D:\Do_An`**.
- Sửa code Python trong `asl_server/` thì phải chạy lại `build.ps1` để `dist/` (BundledExe) đồng bộ.
