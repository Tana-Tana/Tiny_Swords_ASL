# Nhận diện ký hiệu ASL trong Unity — Hướng dẫn cài đặt

Tài liệu này dành cho người clone repo về và muốn chạy, test hoặc build tính năng nhận diện
ngôn ngữ ký hiệu ASL (chữ cái và từ) qua webcam.

## Cách hoạt động (tóm tắt)

Có **hai tiến trình** nói chuyện với nhau qua WebSocket trên chính máy (`127.0.0.1`):

```
Unity                                        Python (ASLServer~)
WebCamTexture ─► hiển thị lên UI
      └─► ảnh JPEG ──WebSocket──► MediaPipe ─► model ONNX (onnxruntime)
UI + log ◄── lọc ký hiệu ổn định ◄── JSON {nhãn, độ tin cậy, landmark}
```

- **Unity** (`Assets/_GAME/ASLRecognition/`): mở webcam, gửi ảnh, hiển thị kết quả,
  phát event `OnSignRecognized`.
- **Server Python** (`ASLServer~/`): chạy MediaPipe và 2 model: `alphabet_cnn.onnx` cho
  29 nhãn A–Z/del/nothing/space, và **Words v4** (`models/words_v4/`, 6 model ONNX) cho 100 từ
  + lớp `NONE` ("không phải từ nào"). Model và file nhãn **đã có sẵn trong repo**; không cần
  thư mục dữ liệu hay project train gốc. Words v4 được train một phần trên ASL Citizen
  (Microsoft Research), giấy phép **chỉ dùng phi thương mại**.
- Unity **tự bật và tự tắt** server; bạn không phải chạy tay.

## Yêu cầu

| Thành phần | Phiên bản |
|---|---|
| Hệ điều hành | Windows 10/11 64-bit |
| Unity | **6000.3.7f1** |
| Webcam | Bất kỳ webcam nào Windows nhận |
| Python (chỉ cần khi chạy trong Editor hoặc build game) | **3.11** 64-bit (3.10–3.12 cũng được; mediapipe 0.10.14 **không** hỗ trợ 3.13) |

Người **chỉ chơi bản game đã build** thì không cần Python: server đã được đóng gói sẵn trong game.

## 1. Chạy trong Unity Editor

1. Clone repo và mở bằng Unity **6000.3.7f1**.
2. Cài Python 3.11 (hoặc 3.10–3.12) từ python.org, có kèm **py launcher**.
3. Tạo môi trường riêng cho server (chạy **một lần**):
   ```powershell
   cd <repo>\ASLServer~
   powershell -ExecutionPolicy Bypass -File setup_venv.ps1
   ```
   Script tạo `ASLServer~\.venv` và cài mediapipe, opencv, onnxruntime, websockets (chạy bằng CPU, không cần GPU).
   Unity (chế độ PythonScript) và `build.ps1` **tự dùng** `.venv` này, nên Python chung trên máy không cần cài gì.
   Nếu thiếu `.venv`, Unity dùng `python` trong PATH; khi đó Console báo `ModuleNotFoundError` và camera không lên.
4. Kiểm tra server chạy được **ngoài Unity**:
   ```powershell
   .venv\Scripts\python.exe -m asl_server.server --port 8765
   ```
   Chờ tới khi thấy dòng `ASL_SERVER_READY port=8765` (vài giây; lần đầu sau khi bật máy có thể 10–20 giây), rồi `Ctrl+C` để tắt.
5. Trong Unity: mở một scene (ví dụ `Assets/_GAME/Scenes/TestCam.unity`) và kéo prefab
   `Assets/_GAME/ASLRecognition/Prefabs/ASLRecognizerUI.prefab` vào scene.
6. Nếu scene **chưa có EventSystem**: chọn *GameObject > UI > Event System*. Không có
   EventSystem thì các nút Alphabet/Words/Retry sẽ không bấm được.
7. Bấm **Play**. Panel ở góc phải dưới hiện vàng ("Starting model server... 5s", rồi
   "Loading models... 12s") và chuyển sang xanh ("Connected … fps … ms"), thường mất khoảng
   10–30 giây. Lần chạy đầu sau khi bật máy có thể lâu hơn 1 phút.
8. Làm ký hiệu trước webcam. Mỗi ký hiệu ổn định được ghi vào Console dạng
   `[ASL] Alphabet: B (0.97)` và thêm vào danh sách "Recognized" trên panel.

### Python không nằm trên PATH, hoặc máy có nhiều bản Python

Mở `Assets/_GAME/ASLRecognition/Settings/AslSettings.asset` và sửa **Python Executable**
thành đường dẫn đầy đủ, ví dụ
`C:\Users\<bạn>\AppData\Local\Programs\Python\Python311\python.exe`.
Không nên trỏ vào `python.exe` của một **venv**: nó chỉ là trình chuyển tiếp, nên Unity sẽ
không tắt được server thật khi dừng Play.

## 2. Các chế độ chạy server (`AslSettings.asset`)

| Chế độ | Khi nào dùng | Unity chạy gì |
|---|---|---|
| **PythonScript** (mặc định trong Editor) | Phát triển, cần Python đã cài như mục 1 | `python -m asl_server.server` trong `ASLServer~` |
| **BundledExe** (mặc định trong bản build) | Test bản đóng gói, hoặc máy không có Python | `ASLServer~/dist/asl_server/asl_server.exe` (Editor) / `StreamingAssets/ASLServer/asl_server.exe` (game) |
| **External** | Debug server bằng tay | Không chạy gì, chỉ kết nối tới `External Port` |

`Editor Launch Mode` áp dụng khi Play trong Editor; `Player Launch Mode` áp dụng cho bản build.

## 3. Build game (Windows)

1. Đóng gói server (cần Python + thư viện dev, mất khoảng 10 phút):
   ```powershell
   cd <repo>\ASLServer~
   python -m pip install -r requirements-dev.txt
   powershell -ExecutionPolicy Bypass -File build.ps1
   ```
   Kết quả nằm ở `ASLServer~/dist/asl_server/` (khoảng 400 MB, **không** được đưa lên git).
2. Build game như bình thường (*File > Build Profiles > Windows*). Build hook tự chép server
   vào `<TênGame>_Data/StreamingAssets/ASLServer/`.
   Nếu quên bước 1, build sẽ dừng với lỗi *"ASL server bundle not found … Run ASLServer~/build.ps1 first"*.
3. Nhớ thêm scene có prefab `ASLRecognizerUI` vào danh sách scene của Build Profile.

**Chia sẻ server đã đóng gói cho người không có Python:** nén thư mục
`ASLServer~/dist/asl_server` (ví dụ đưa lên Google Drive hoặc GitHub Release). Người nhận giải
nén vào đúng `ASLServer~/dist/asl_server/`, rồi đặt `Editor Launch Mode = BundledExe`.

## 4. Dùng trong code game

```csharp
using AslRecognition;

public class MyGameplay : MonoBehaviour
{
    [SerializeField] private AslRecognizer asl; // component trên root của prefab ASLRecognizerUI

    private void OnEnable()  => asl.OnSignRecognized += HandleSign;
    private void OnDisable() => asl.OnSignRecognized -= HandleSign;

    private void HandleSign(AslSign sign)
    {
        // sign.Label: "A".."Z", "del", "space" (Alphabet) hoặc 1 trong 100 từ (Words, nhận diện tự do)
        // sign.Confidence, sign.Mode
    }
}
```

### Gameplay: xác minh người chơi ký đúng từ được yêu cầu (Words)

Nhận diện tự do (`OnSignRecognized` ở mode Words) dễ nhầm. Gameplay nên dùng xác minh:

```csharp
int acceptedSegment = -1;
asl.SetMode(AslMode.Words);
asl.OnWordSegment += segment =>
{
    // Một lần ký (giơ tay → ký → hạ tay) cho nhiều kết quả: vài kết quả chấm sớm trong lúc ký
    // (IsPartial), rồi một kết quả cuối khi hạ tay. Tất cả cùng SegmentId.
    if (segment.SegmentId == acceptedSegment) return;
    AslWordVerification v = asl.VerifyWord("HELLO", segment);
    if (v.Accepted) { acceptedSegment = segment.SegmentId; /* đúng */ }
    else if (!segment.IsPartial) { /* sai hoặc chưa rõ: cho ký lại */ }
};
```

- Chấm sớm: khi đã ghi ≥ 10 frame, cứ 4 frame server chấm thử một lần. `VerifyWord` chỉ chấp nhận kết quả
  chấm sớm khi từ mục tiêu **đứng đầu** với xác suất ≥ `wordsEarlyAcceptProbability` (0.8). Kết quả cuối dùng
  luật đầy đủ bên dưới.
- Hạ tay xuống dưới khoảng giữa vai và hông khoảng 3 frame thì đoạn kết thúc, kể cả khi tay vẫn
  nằm trong khung hình.

- `target` phải là một trong `asl.Hello.WordsLabels` (viết hoa, ví dụ `"THANK-YOU"`), không phải `"NONE"`.
- Quy tắc (theo `D:\Do_An\words_v4\infer\UDP_CONTRACT.md`):
  - Từ mục tiêu phải nằm trong top 3.
  - Sau đó so xác suất của nó với các từ dễ nhầm và `NONE`, so với ngưỡng riêng của từ đó
    (ngưỡng được chọn để chấp nhận nhầm ≤ 2% trên tập val).
  - 70/100 từ có ngưỡng 0, tức chỉ cần lọt top 3.
- `segment.Top` là 3 nhãn khả năng cao nhất, để hiển thị/debug.

Các API khác:
- `asl.SetMode(AslMode.Words)`: chuyển chế độ.
- Event `OnWordSegment` + `VerifyWord(target, segment)`: mode Words, xem ở trên.
- `asl.Restart()`: khởi động lại.
- Event `OnPrediction`: kết quả thô từng frame.
- Event `OnStateChanged`: trạng thái kết nối.
- `UnityEvent onSignRecognizedLabel`: nối trong Inspector.

Muốn ẩn panel nhưng vẫn nhận diện: gọi `AslRecognizerView.SetPanelVisible(false)`.

### Khi nào một ký hiệu được "log"

- **Alphabet:**
  - Cùng một chữ phải ra **liên tiếp 8 frame** với độ tin cậy ≥ 0.8.
  - Giữ nguyên tay thì **không** log lặp; hạ tay hoặc đổi chữ thì mới log tiếp.
  - Chỉnh ở `AslSettings.asset`, mục *Stable sign detection*.
- **Words:** server tự cắt đoạn.
  - **Giơ tay** lên cao hơn khoảng giữa vai và hông thì bắt đầu ghi (panel hiện "Signing...").
  - Trong lúc ký, server chấm sớm (panel hiện từ đang dẫn đầu cạnh "Signing...").
  - **Ký một từ rồi hạ tay** (hoặc dừng tay): đoạn kết thúc và được chấm lần cuối.
  - Đừng giữ tay trên cao quá 3 giây, vì đoạn dài hay ra `NONE`.
  - Camera nên thấy đầu, vai và hai tay.
- **Words tự do:** mỗi lần ký log tối đa một từ:
  - Log sớm nếu 2 lần chấm sớm liên tiếp ra cùng một từ (không phải `NONE`) với xác suất ≥
    `wordsEarlyMinConfidence` (0.9).
  - Nếu không, khi kết thúc đoạn sẽ log nhãn tốt nhất nếu nó không phải `NONE` và ≥ `wordsMinConfidence` (0.5).
- Console log top 3 của mọi đoạn và mọi lần chấm sớm (`AslSignConsoleLogger > Log Word Segments /
  Log Early Scores`).

## 5. Xử lý sự cố

| Triệu chứng | Kiểm tra |
|---|---|
| `Model server did not finish starting within 180s (last stage: …)` | Server chưa in `ASL_SERVER_READY`. Xem các dòng `[ASLServer]` trong Console: dòng đầu cho biết Python nào đang chạy và import mất bao lâu. Chạy thử bước 1.4 ngoài Unity. Kiểm tra đường dẫn Python (mục 1). Lần đầu chạy bản exe, antivirus có thể quét lâu: bấm **Retry**, hoặc tăng `startupTimeoutSec` trong `AslSettings.asset`. |
| `Could not connect to model server within …s (last error: …)` | Server đã sẵn sàng nhưng Unity không kết nối được (hoặc mode External chưa bật server). Xem dòng `[ASL] Connect attempt` trong Console. |
| `Model server exited during startup` | Thiếu thư viện Python: chạy lại `pip install -r requirements.txt`. Xem dòng `[ASLServer:stderr]` trong Console. |
| `Webcam is not delivering frames …` | Webcam đang bị app khác dùng (Zoom, Teams, OBS…), hoặc Windows chặn: *Settings > Privacy & security > Camera* > bật "Let desktop apps access your camera". |
| `No webcam found` | Không có webcam, hoặc driver lỗi. |
| Nút bấm không phản hồi | Scene thiếu EventSystem (mục 1.6). |
| Chữ trên panel hiện ô vuông | Thiếu TextMesh Pro Essential Resources (repo đã có `Assets/TextMesh Pro`; nếu mất: *Window > TextMeshPro > Import TMP Essential Resources*). |
| Alphabet log nhầm nhiều | Tăng `minConfidence` / `stableFrames` trong `AslSettings.asset`. |
| Words toàn ra `NONE` | Ký từng từ rồi hạ tay, không giữ tay lâu. Xem video mẫu trong `D:\Do_An\asl_link_tutorial.json`: ký khác dạng thì model không nhận. |
| Words tự do log nhầm | Tăng `wordsMinConfidence`, hoặc dùng `VerifyWord` cho gameplay. |
| Antivirus chặn `asl_server.exe` | Thêm ngoại lệ cho `ASLServer~/dist/asl_server/` hoặc thư mục `StreamingAssets/ASLServer` của game. |

## 6. Cấu trúc thư mục

```
ASLServer~/                     Server Python (Unity bỏ qua thư mục có "~")
  asl_server/                   code: features, models, engine, protocol, server, words_v4
  models/, labels/              model ONNX + nhãn (đi theo repo); alphabet_cnn.keras là bản gốc để xuất ONNX
  tools/                        script xuất ONNX, sinh fixture, đo tốc độ
  tests/                        pytest (python -m pytest)
  build.ps1, asl_server.spec    đóng gói PyInstaller -> dist/ (không lên git)
  README.md                     ghi chú kỹ thuật của server
Assets/_GAME/ASLRecognition/
  Runtime/                      AslRecognizer (API cho game), protocol, WebSocket, webcam, lọc ký hiệu
  UI/                           panel hiển thị, overlay landmark, logger Console
  Editor/                       Tools > ASL > Build Recognizer Prefab; build hook chép server
  Prefabs/ASLRecognizerUI.prefab
  Settings/AslSettings.asset    cấu hình (chế độ server, camera, ngưỡng)
  Tests/Editor/                 EditMode tests (Window > General > Test Runner)
Docs/superpowers/               spec + plan thiết kế
```
