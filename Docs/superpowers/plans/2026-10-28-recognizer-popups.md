# Tích hợp bộ nhận diện ASL vào các popup — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Kết quả nhận diện thật (`AslRecognizer`) trở thành "lần ký" có điểm 0–100 và đi vào LearnSign, Practice, Encounter, Dialogue, Shrine, DungeonWarning và HUD. Kiểm bằng webcam thật trong một scene mới `UITest_LiveSign`.

**Architecture:**
- Một prefab chạy ngầm `SignInput` (`DontDestroyOnLoad`) gồm `AslRecognizer`, `CameraFeedService` (Recognizer) và `SignInputService`.
- Service là cửa duy nhất cho gameplay và popup:
  - `Expect(owner, kind, targets)` chọn chế độ Alphabet/Words, rồi bật/tắt webcam theo nhu cầu.
  - Hai bộ tách lần ký thuần C# (`LetterAttemptTracker`, `WordAttemptTracker`) cùng `SignScorer` biến luồng `AslPrediction` thành `SignAttempt`.
  - Popup nhận lần ký qua `PopupSignLink`. Link chỉ hoạt động khi popup ở đỉnh stack và gọi các hàm `Apply` thuần, nên view không bao giờ gọi model.
- Server Python làm nóng cả 2 bộ dò MediaPipe trước khi báo READY.

**Tech Stack:** Unity 6000.3.7f1, UGUI + TMP, Input System, NUnit EditMode; Python 3.11 (mediapipe 0.10.14, onnxruntime 1.30), pytest, PyInstaller (`build.ps1`).

**Spec:** không có file spec riêng. Quyết định chốt trong chat 2026-10-28 được chép vào bảng dưới; nền tảng là `Docs/ASL_HANDOFF.md` và `Docs/ui/UI_LAYOUT_SPEC.md` §2.1, §3, §4.

## Hiện trạng (đã kiểm tra 2026-10-28)

- `CameraFeedService` (Runtime/Camera) có 2 chế độ: Recognizer bọc `AslRecognizer` qua `RecognizerFeedSource`; Fake dùng hình và tay giả. Mọi builder `UITest_*` ghi `CameraFeedMode.Fake`.
- `GamePlay.unity`, `Map.unity`, `Loading.unity` **không có** UIRoot, popup hay `CameraFeedService`. Recognizer thật chỉ có trong `TestCam.unity` (prefab `ASLRecognizerUI`).
- `AslRecognizer`:
  - `StopRecognition` / `Fail` dispose cả webcam lẫn server.
  - `SetMode` có hiệu lực ngay phía Unity và bỏ kết quả của chế độ cũ.
  - `VerifyWord` ném `ArgumentException` nếu từ không thuộc 100 nhãn, và `InvalidOperationException` nếu chưa nhận `hello`.
- Server (`engine.AslSession`, mỗi kết nối một phiên) chỉ tạo `Hands` / `Holistic` ở lần đầu dùng chế độ đó, nên lần đầu chuyển sang chế độ kia bị khựng (chưa đo). `set_mode` reset bộ cắt segment.
- Kết quả chế độ chữ cái chỉ có `label` + `confidence` (không có top-k). **Người dùng chốt: không làm top-2**, nên `PracticeModel.SecondGlyph` để trống.
- Phím 1/2/3:
  - Dialogue / Shrine / DungeonWarning: phím nằm **trong Screen** (`Pick`).
  - LearnSign / Practice: phím là đúng / sai / không chắc, nằm trong test controller.
  - Encounter: test controller dùng phím 1/2/3 để xoay điểm mẫu, đổi mức gợi ý và bật tắt "đang nhận diện".
- `RecognizerFeedSource.StatusMessage` chỉ có "Nhận diện bị lỗi" chung chung. `CameraFeedView` chưa có nút thử lại.
- `Tools~/EditModeTests/run.sh` chỉ biên dịch `ASL.Runtime` + `ASL.Tests.Editor`. Test của `SignQuest.UI` chạy trong Unity Test Runner (UnityMCP `run_tests`). Hiện có 176 test, đều pass.

## Quyết định

| # | Nội dung | Ai quyết |
|---|---|---|
| Q1 | **Chữ cái:** đúng = giữ chữ mục tiêu (≥ 0,8) **0,4 s** liên tục, cho phép 1 frame lệch · sai = giữ chữ khác **0,8 s** · không chắc = thấy tay **3 s** không giữ được chữ nào · sau mỗi lần ký phải hạ tay hoặc đổi hình tay | Người dùng |
| Q1 | **Từ:** 1 lần ký = 1 `SegmentId` · đúng = `VerifyEarly` chấp nhận (kết thúc sớm), nếu không thì `Verify` lần chấm cuối · sai = cuối bị từ chối và nhãn đầu ≠ NONE · không chắc = cuối bị từ chối và NONE đứng đầu · NONE đứng đầu thì không bao giờ đúng | Người dùng |
| Q2 | Đúng: `60 + 40·q` · sai / không chắc: `59 × p(mục tiêu)`, không biết p thì 0 · `q = 0,6·C + 0,2·S + 0,2·V` | Người dùng |
| Q2 | C/S/V: xem Task 3. Mọi mốc gom vào `SignInputTuning` | Người dùng |
| Q3 | Chế độ đi theo `SignKind` của ký hiệu đang chờ. Server làm nóng Hands + Holistic **trước** `ASL_SERVER_READY`. Đổi chế độ thì huỷ lần ký dở; ô camera hiện "Đang chuẩn bị…" tới kết quả đầu tiên. Log độ trễ, mục tiêu < 300 ms | Người dùng |
| Q4 | Popup nhiều lựa chọn: xác minh **từng** lựa chọn. Sớm: tối đa 1 qua. Cuối: nhiều qua → p cao nhất nếu hơn cái thứ hai ≥ **0,2**, không thì không chắc. Viền teal theo lần chấm sớm. DungeonWarning đỏ: YES 2 `SegmentId` riêng. Lựa chọn chưa có trong Sổ chỉ chọn bằng phím. Không trộn chữ cái + từ trong một popup | Người dùng ("tạm như vậy") |
| Q5 | Khởi động một lần, sống suốt phiên. **Tạm dừng = ngừng gửi frame + tắt webcam**, server + socket giữ nguyên. Chạy khi có popup cần ký ở đỉnh stack **hoặc** camera HUD đang hiện (nhận diện tự do Words) | Người dùng |
| Q5 | Trạng thái + lý do lỗi bằng tiếng Việt, nút / phím **R** "Thử lại", tự thử lại **1 lần**. Phím 1/2/3 của Dialogue / Shrine / Dungeon giữ trong game. Phím "ký đúng" giả chỉ ở Editor / Development build | Người dùng |
| Q6 | Prefab mới `SignInput` chạy ngầm. `ASLRecognizerUI` + `TestCam` giữ nguyên | Người dùng |
| Q7 | Một scene `UITest_LiveSign` (L/P/E/D/S/W mở popup, F2 bảng debug). `UITest_*` cũ giữ Fake | Người dùng |
| Q8 | Không làm top-k / top-2 cho chữ cái | Người dùng |
| C1 | Code thuần ở `Assets/_GAME/UI/Runtime/SignInput/` (asmdef `SignQuest.UI`), test ở `SignQuest.UI.Tests.Editor` (thêm reference `ASL.Runtime`) | Claude |
| C2 | Điểm HUD "Vừa ký HELLO 92" (tự do, không có mục tiêu): `60 + round(40 × clamp01((p − 0,5) / 0,5))`, 0,5 = `wordsMinConfidence`. Lúc đi lại chỉ nhận diện **từ** | Claude |
| C3 | Câu phản hồi tiếng Việt cố định theo kết quả và mức điểm (Task 8, `SignFeedback`) | Claude |
| C4 | Ngưỡng rung `MaxJitter = 0,05` (5% cỡ bàn tay mỗi frame) là ước đoán, chỉnh sau khi chơi thử | Claude |
| C5 | Tự thử lại 1 lần, chỉ đặt lại quyền thử sau khi đã Connected liên tục ≥ 60 s (tránh vòng lặp crash) | Claude |
| C6 | Practice với ký hiệu từ: thanh "Giữ tay" để 0 (từ không có giữ tay) | Claude |
| C7 | `AslRecognizer.startPaused`: prefab `SignInput` để true, nên webcam không bật lúc vào game cho tới khi có nhu cầu | Claude |

## Global Constraints

- View không gọi model / recognizer. Chỉ `SignInputService`, `PopupSignLink` và presenter gọi.
- Mọi thứ chạy trên main thread; dùng `Time.unscaledTime` / `Time.realtimeSinceStartup`, không dùng `Time.time` (Sign Stance đặt `timeScale = 0.25`).
- Unity giữ webcam. Không popup nào mở camera. Đúng **một** `CameraFeedService`.
- So khớp glyph **không phân biệt hoa thường** (`StringComparer.OrdinalIgnoreCase`); nhãn model: chữ cái `A`–`Z` (+ `del`/`nothing`/`space`, không bao giờ là mục tiêu), từ = 100 nhãn `words_v4` + `NONE`.
- Làm tròn điểm: `(int)Math.Round(x, MidpointRounding.AwayFromZero)`, kẹp 0–100. Bậc điểm theo `SignScoreTiers` 60 / 75 / 90.
- Scene `UITest_*` cũ giữ `CameraFeedMode.Fake` và phím 1/2/3 như hiện nay.
- Prefab / scene do builder sinh (`Tools/SignQuest/...`). Sửa builder rồi chạy lại, không sửa tay prefab. Nếu builder hỏi lưu `TestCam.unity` dirty thì mở lại bằng `EditorSceneManager.OpenScene` trước.
- Không ghi vào `D:\Do_An`. Sửa `ASLServer~/asl_server/*.py` thì phải chạy lại `powershell.exe -File ASLServer~/build.ps1`. Chạy Python với `PYTHONDONTWRITEBYTECODE=1`.
- UnityMCP: gọi `AppActivate` cửa sổ Unity trước mỗi loạt lệnh.
- Chuỗi hiển thị bằng tiếng Việt có dấu, font Body. Log `[ASL]` / `[SignInput]` bằng tiếng Anh.
- Commit chỉ khi người dùng bảo.

## Review Focus

1. **Popup chồng nhau:** chọn lựa chọn chưa học trong Dialogue sẽ mở LearnSign đè lên. Kỳ vọng:
   - Lần ký trong bài học chỉ vào LearnSign, không bao giờ `Pick` lựa chọn hội thoại.
   - Đóng bài học thì Dialogue nhận lại quyền và chế độ quay về Words.
   - Test: `PopupSignLinkTests.OnlyTopLinkExpects` (Task 8); kiểm tay ở Task 9.
2. **Kết quả cũ lọt sang mục tiêu mới:** segment bắt đầu trước khi đổi mục tiêu / đổi chế độ / bật lại camera, hoặc frame chữ cái đang dở. Kỳ vọng: không được tính. Test `WordAttemptTrackerTests.IgnoresSegmentStartedBeforeReset`, `LetterAttemptTrackerTests.ResetClearsHold` (Task 4, 5).
3. **Mục tiêu model không biết:** `del`, `nothing`, từ ngoài 100 nhãn, null / rỗng, khác hoa thường (`yes`, ` Hello `). Kỳ vọng:
   - Không exception.
   - Mục tiêu lạ bị loại kèm một dòng log lỗi; không còn mục tiêu nào thì ô camera hiện "Ký hiệu này chưa nhận diện được".
   - Phím vẫn dùng được.
   - Test `SignTargetsTests` (Task 7).
4. **Giữ nguyên tay sau khi đúng:** LearnSign cần 3 lần riêng biệt; DungeonWarning đỏ cần 2 YES riêng. Kỳ vọng: giữ tay 5 s chỉ ra 1 lần đúng; 1 segment (sớm + cuối) chỉ ra 1 lần. Test `LetterAttemptTrackerTests.HoldingAfterOkDoesNotRepeat`, `WordAttemptTrackerTests.EarlyAcceptLocksSegment` (Task 4, 5).
5. **Server chết liên tục / webcam bị app khác chiếm / bật tắt camera HUD khi popup đang mở.** Kỳ vọng:
   - Tự thử lại đúng 1 lần, sau đó chờ R.
   - Lỗi webcam không làm sập server, R mở lại webcam.
   - Tắt camera HUD khi popup đang mở không tắt webcam.
   - Test `RecognizerRetryPolicyTests` (Task 6), `SignInputDemandTests` (Task 7); kiểm tay ở Task 9.

---

### Task 1: Server làm nóng bộ dò trước khi READY

**Files:**
- Modify: `ASLServer~/asl_server/engine.py` (class `Detectors`, `AslSession.__init__`, `_process_alphabet`, `_process_words`, `close`)
- Modify: `ASLServer~/asl_server/server.py` (`main`, `run_server`, `_handle`)
- Modify: `Assets/_GAME/ASLRecognition/Runtime/AslProtocol.cs` (`ParseStartupLine`), `AslServerLauncher.cs` (`ServerStartupStage`), `AslRecognizer.cs` (`WaitForServerReadyAsync`: chữ "Warming up detectors")
- Test: `ASLServer~/tests/test_engine.py`, `ASLServer~/tests/test_startup.py`, `Assets/_GAME/ASLRecognition/Tests/Editor/AslProtocolTests.cs`
- Docs: `Docs/ASL_HANDOFF.md` mục mới **2f**, `ASLServer~/README.md`

**Interfaces:**
- Produces (Python):
  - `class Detectors` có `hands` và `holistic` (tạo lười), `warm_up() -> float` (giây), `close()`.
  - `AslSession(models, lower_frames=…, early_every=…, detectors=None)`: `detectors=None` giữ hành vi cũ (tự tạo, tự đóng); truyền vào thì dùng chung và **không** đóng trong `session.close()`.
- Produces (stdout): dòng `Warming up detectors...` sau `Loading models...` và trước `ASL_SERVER_READY`.
- Produces (C#): `ServerStartupStage.WarmingUp` (giữa `LoadingModels` và `Ready`).

- [ ] **Step 1: Viết test pytest**
  - `test_warm_up_creates_both_detectors`: sau `warm_up()` thì `d.hands is not None and d.holistic is not None`, giá trị trả về > 0.
  - `test_session_uses_given_detectors`: `AslSession(models, detectors=d)` xử lý một frame đen ở cả 2 chế độ mà không tạo bộ dò mới (`d.hands` / `d.holistic` giữ nguyên `id`); `session.close()` xong `d.hands` vẫn dùng được.
  - `test_startup.py`: trình tự dòng mong đợi có `Warming up detectors` nằm giữa `Loading models` và `ASL_SERVER_READY`.
- [ ] **Step 2: Chạy, phải FAIL**: `cd ASLServer~ && PYTHONDONTWRITEBYTECODE=1 python -m pytest -q`.
- [ ] **Step 3: Viết `Detectors` + nối vào `AslSession`**:
  - `warm_up()` chạy `process` một ảnh RGB đen 640×480 qua mỗi bộ dò.
  - `main()` in `Warming up detectors...`, gọi `warm_up()`, in `Detectors ready (warm-up took N.Ns)`, rồi `run_server(..., detectors=detectors)`.
  - `_handle(connection, models, detectors)` tạo `AslSession(models, detectors=detectors)`. Đóng `detectors` khi `main` thoát.
- [ ] **Step 4: pytest PASS** (61 cũ + 3 mới).
- [ ] **Step 5: C#**
  - `AslProtocolTests`: `[TestCase("Warming up detectors...", ServerStartupStage.WarmingUp)]`.
  - `ParseStartupLine` nhận tiền tố `"Warming up"`.
  - `WaitForServerReadyAsync` hiện `"Warming up detectors... {elapsed}s"` khi ở stage đó.
  - Chạy `sh "Tools~/EditModeTests/run.sh"` → pass hết.
- [ ] **Step 6: Build lại server**: `powershell.exe -File ASLServer~/build.ps1`. Chạy `ASLServer~/dist/asl_server/asl_server.exe --port 0`: phải thấy dòng warm-up rồi READY. Ghi thời gian warm-up vào handoff 2f.
- [ ] **Step 7: Commit.**

### Task 2: `AslRecognizer` tạm dừng (tắt webcam) + đo độ trễ đổi chế độ

**Files:**
- Modify: `Assets/_GAME/ASLRecognition/Runtime/AslRecognizer.cs`

**Interfaces:**
- Produces:
  - `[SerializeField] bool startPaused` (mặc định false, để `TestCam` không đổi)
  - `bool Paused { get; }`, `void SetPaused(bool paused)`, `event Action<bool> OnPausedChanged`
  - `string CameraError { get; }`: lỗi mở webcam lần gần nhất, null khi ổn
  - `bool ModeSwitchPending { get; }`: true từ `SetMode` (hoặc từ lúc bật lại camera) tới kết quả đầu tiên của chế độ hiện tại
  - `float LastModeSwitchSeconds { get; }`: -1 khi chưa đo

Hành vi:
- `SetPaused(true)`: dispose webcam, ngừng gửi frame, tắt watchdog "Webcam is not delivering frames". Server, socket và `Hello` giữ nguyên. Gọi được ở mọi `State`.
- `SetPaused(false)`:
  - Mở webcam (`TryStart` với settings như cũ).
  - Lỗi → `CameraError = error`, **không** `Fail`, server vẫn chạy.
  - Thành công → `CameraError = null`, reset `_alphabetStabilizer` / `_wordFilter`, gửi lại `_backend?.SetMode(Mode)` (server reset bộ cắt segment), đặt `ModeSwitchPending = true`.
  - Gọi lại khi đang không tạm dừng mà chưa có webcam = thử mở lại.
- `StartRecognition()` khi `Paused`: không mở webcam, chỉ khởi động server.
- `Update` khi `Paused` hoặc chưa có webcam: vẫn đọc message từ server, không poll / gửi / watchdog webcam.
- `SetMode`: ghi `_modeSwitchStarted = Time.realtimeSinceStartup`. Kết quả đầu tiên có `prediction.Mode == Mode` thì `LastModeSwitchSeconds = now - start` và log `[ASL] Mode switch to {Mode}: {ms} ms`.

- [ ] **Step 1: Sửa code** như trên. `Fail` / `TearDown` vẫn dispose webcam như cũ; `Restart()` tôn trọng `Paused`.
- [ ] **Step 2: Kiểm**:
  - `sh "Tools~/EditModeTests/run.sh"` → pass hết.
  - Play `TestCam.unity` (`startPaused` = false): camera lên, chữ cái log như trước, Retry chạy.
- [ ] **Step 3: Commit.**

### Task 3: Kiểu dữ liệu lần ký + `SignScorer`

**Files:**
- Create: `Assets/_GAME/UI/Runtime/SignInput/SignAttempt.cs`, `SignInputTuning.cs`, `SignScorer.cs`
- Modify: `Assets/_GAME/UI/Tests/Editor/SignQuest.UI.Tests.Editor.asmdef` (thêm `"ASL.Runtime"`)
- Test: `Assets/_GAME/UI/Tests/Editor/SignScorerTests.cs`

**Interfaces** (namespace `SignQuest.UI`):
- `sealed class SignAttempt`:
  - `AttemptResult Result` (Ok / Wrong / Uncertain)
  - `AslMode Mode`
  - `string Target`: mục tiêu khớp (Ok) hoặc mục tiêu có p cao nhất
  - `int ChoiceIndex`: chỉ số trong danh sách mục tiêu, -1 nếu không Ok
  - `string Seen`: nhãn model thấy; `"?"` khi không chắc
  - `SignScoreResult Score`
- `sealed class SignLive`:
  - `bool HandPresent`, `bool Signing` (từ: segment đang ghi), `string Seen`
  - `float HoldSeconds`, `float HoldRequired`
  - `int LeadingChoice` (-1 = không có)
  - `bool Preparing`, `int Fps`
- `[Serializable] sealed class SignInputTuning`, mặc định:
  - Chữ cái: `LetterMinConfidence 0.8`, `LetterHoldSeconds 0.4`, `LetterWrongHoldSeconds 0.8`, `LetterUncertainSeconds 3`, `LetterGraceFrames 1`, `IgnoredLetters {"nothing","del","space"}`, `MaxJitter 0.05`, `LetterFastSeconds 1`, `LetterSlowSeconds 4`
  - Từ: `WordFastFrames 20`, `WordSlowFrames 64`, `ChoiceMargin 0.2`
  - Điểm: `WeightConfidence 0.6`, `WeightStability 0.2`, `WeightSpeed 0.2`
  - Khác: `FreeWordsFloor 0.5`, `AutoRetryAfterConnectedSeconds 60`
- `static class SignScorer`:
  - `SignScoreResult Score(bool correct, float c, float s, float v, float targetProbability, SignInputTuning t)`: đúng → `60 + Round(40·q)`; sai → `Round(59 · clamp01(targetProbability))`. `Confidence/Stability/Speed` của kết quả = c/s/v đã kẹp 0..1.
  - `int Round(float x)` = `(int)Math.Round(x, MidpointRounding.AwayFromZero)`
  - `float LetterConfidence(float meanConfidence, SignInputTuning t)` = `clamp01((m − LetterMinConfidence) / (1 − LetterMinConfidence))`
  - `float WordConfidence(AslWordVerification v)` = `clamp01((p − threshold) / (1 − threshold))`; threshold ≥ 1 → 1
  - `float HandJitter(Vector2[] previous, Vector2[] current)` = trung bình khoảng cách 21 điểm / `|p[9] − p[0]|`; thiếu điểm hoặc cỡ tay ≈ 0 → 0
  - `float Stability(float meanJitter, SignInputTuning t)` = `1 − clamp01(meanJitter / MaxJitter)`
  - `float LetterSpeed(float seconds, SignInputTuning t)`: tuyến tính, 1 tại ≤ 1 s, 0 tại ≥ 4 s
  - `float WordSpeed(int frames, SignInputTuning t)`: tuyến tính, 1 tại ≤ 20 frame, 0 tại ≥ 64 frame
  - `int FreeScore(float probability, SignInputTuning t)` = `60 + round(40 · clamp01((p − FreeWordsFloor) / (1 − FreeWordsFloor)))`

- [ ] **Step 1: Viết test**

```csharp
[Test] public void Correct_AlwaysAtLeastPass()          // Score(true, 0,0,0, 0, t).Score == 60
[Test] public void Correct_PerfectNeedsQualityThreeQuarters() // c=s=v=0.75 → 90; c=s=v=1 → 100
[Test] public void Wrong_NeverReachesPass()              // Score(false, 1,1,1, 1, t).Score == 59; p=0 → 0
[Test] public void Round_AwayFromZero()                  // SignScorer.Round(80.5f) == 81, Round(59.5f) == 60
[TestCase(0.8f, 0f)] [TestCase(0.9f, 0.5f)] [TestCase(1f, 1f)] public void LetterConfidence_Scales(float m, float c)
[Test] public void WordConfidence_ZeroThresholdIsProbability()
[TestCase(0.5f, 1f)] [TestCase(2.5f, 0.5f)] [TestCase(5f, 0f)] public void LetterSpeed_Linear(float s, float v)
[TestCase(10, 1f)] [TestCase(42, 0.5f)] [TestCase(80, 0f)] public void WordSpeed_Linear(int f, float v)
[Test] public void HandJitter_StillHandIsZero_AndScalesWithHandSize()
[Test] public void FreeScore_FloorIs60_CertainIs100()
```

- [ ] **Step 2: Chạy → FAIL** (Unity Test Runner EditMode qua UnityMCP `run_tests`, filter `SignScorerTests`).
- [ ] **Step 3: Viết 3 file.**
- [ ] **Step 4: Chạy → PASS. Toàn bộ EditMode pass.**
- [ ] **Step 5: Commit.**

### Task 4: `LetterAttemptTracker`

**Files:**
- Create: `Assets/_GAME/UI/Runtime/SignInput/LetterAttemptTracker.cs`
- Test: `Assets/_GAME/UI/Tests/Editor/LetterAttemptTrackerTests.cs`

**Interfaces:**
- Consumes: `SignAttempt`, `SignLive`, `SignInputTuning`, `SignScorer` (Task 3); `AslPrediction` (ASL.Runtime).
- Produces: `sealed class LetterAttemptTracker`
  - `LetterAttemptTracker(SignInputTuning tuning)`
  - `void SetTarget(string letter)`: đồng thời `Reset()`
  - `void Reset()`
  - `SignAttempt Push(AslPrediction p, float now)`: null nếu chưa xong; bỏ qua `p.Mode != Alphabet`
  - `SignLive Live { get; }`

Luật (Q1):
- **Không thấy tay** (`!HandPresent`): xoá mọi thứ, kể cả khoá.
- **Nhãn hợp lệ:** không thuộc `IgnoredLetters` và `Confidence ≥ LetterMinConfidence`. Nhãn không hợp lệ được tính như một frame lệch.
- **Ứng viên:**
  - Cùng nhãn: cộng dồn.
  - Khác nhãn: dùng 1 frame ân hạn (`LetterGraceFrames`); frame lệch thứ 2 liên tiếp thì đổi ứng viên sang nhãn mới, với `candidateSince` = thời điểm của frame lệch đầu tiên.
- **Bắt đầu lần ký** (cho V): lúc thấy tay, hoặc lúc mở khoá.
- **Kết quả:**
  - Ok khi ứng viên == mục tiêu và `now − candidateSince ≥ LetterHoldSeconds`.
  - Wrong khi ứng viên ≠ mục tiêu và giữ `≥ LetterWrongHoldSeconds`.
  - Uncertain khi `now − attemptStart ≥ LetterUncertainSeconds` mà chưa ra kết quả; sau đó `attemptStart = now`.
- **Sau Ok / Wrong:** khoá nhãn đó. Frame cùng nhãn bị bỏ qua; frame đầu tiên khác nhãn (hoặc mất tay) thì mở khoá.
- **Điểm:**
  - C = `LetterConfidence(trung bình confidence trong lúc giữ)`
  - S = `Stability(trung bình HandJitter giữa các frame liên tiếp trong lúc giữ)`
  - V = `LetterSpeed(now − attemptStart)`
  - targetProbability = 0 (không có top-k)
- **`Live`:** `Seen` = ứng viên (rỗng khi không tay), `HoldSeconds` = thời gian giữ nếu ứng viên == mục tiêu, ngược lại 0, `HoldRequired = LetterHoldSeconds`.
- So khớp `OrdinalIgnoreCase`.

- [ ] **Step 1: Viết test** (helper `Frame(string label, float conf, bool hand = true)` tạo `AslPrediction` Alphabet với 21 điểm tay cố định; thời gian bước 1/12 s)

```csharp
[Test] public void HoldTargetFourTenths_GivesOk()          // "B" 0.95 × 6 frame (0..0.417 s) → Ok, Score ≥ 60
[Test] public void ShortHold_GivesNothing()                // 4 frame → null
[Test] public void OneStrayFrame_DoesNotResetHold()        // B B B S B B B → Ok
[Test] public void OtherLetterHeldEightTenths_GivesWrong() // "S" × 11 frame → Wrong, Seen "S", Score 0
[Test] public void OtherLetterBriefly_IsNotWrong()         // "S" × 6 rồi "B" × 6 → Ok
[Test] public void JitteringThreeSeconds_GivesUncertain()  // A/S/E luân phiên 3 s → Uncertain, Seen "?"
[Test] public void HoldingAfterOkDoesNotRepeat()           // "B" 5 s → đúng 1 Ok
[Test] public void LowerHandThenAgain_GivesSecondOk()      // B×6, no-hand ×1, B×6 → 2 Ok
[Test] public void LowConfidenceOrNothing_DoesNotCount()   // "B" 0.6, "nothing" → không Ok
[Test] public void ResetClearsHold()                       // B×4, Reset, B×2 → null
[Test] public void TargetCaseInsensitive()                 // SetTarget("b") → Ok với nhãn "B"
[Test] public void WordsPredictionsIgnored()
[Test] public void Live_ReportsHoldOnlyForTarget()
[Test] public void FastSteadyHold_ScoresPerfect()          // conf 1.0, tay đứng yên, Ok trong < 1 s → 100
```

- [ ] **Step 2: FAIL → Step 3: viết class → Step 4: PASS (cả bộ).**
- [ ] **Step 5: Commit.**

### Task 5: `WordAttemptTracker` + chọn lựa chọn

**Files:**
- Create: `Assets/_GAME/UI/Runtime/SignInput/WordAttemptTracker.cs`, `SignChoiceMatcher.cs`
- Test: `Assets/_GAME/UI/Tests/Editor/WordAttemptTrackerTests.cs`, `SignChoiceMatcherTests.cs`

**Interfaces:**
- Consumes: Task 3; `AslPrediction`, `AslWordSegment`, `AslWordVerification`, `AslWordVerifier`.
- Produces:
  - `static class SignChoiceMatcher`:
    - `const int Ambiguous = -2`
    - `int PickFinal(IReadOnlyList<AslWordVerification> v, float margin)`: không ai qua → -1; một → chỉ số đó; nhiều → cao nhất nếu hơn cái nhì ≥ margin, không thì `Ambiguous`
    - `int PickEarly(IReadOnlyList<AslWordVerification> v)`: chỉ số `Accepted` đầu tiên, hoặc -1
    - `int Leading(IReadOnlyList<AslWordVerification> early)`: chỉ số có `InTopCandidates` (mục tiêu đang đứng đầu), hoặc -1
  - `sealed class WordAttemptTracker`:
    - `WordAttemptTracker(SignInputTuning tuning, Func<string, AslWordSegment, AslWordVerification> verify, string noneLabel)`
    - `void SetTargets(IReadOnlyList<string> words)`: đồng thời `Reset()`
    - `void Reset()`
    - `SignAttempt Push(AslPrediction p, float now)`: bỏ qua `p.Mode != Words`
    - `SignLive Live { get; }`

Luật (Q1, Q4):
- **Đếm frame** khi `SegmentActive`: tổng và số frame có `HandPresent`.
- **Sau `Reset()`:** bỏ mọi `Word` cho tới khi thấy một frame `SegmentActive == false` rồi một frame `SegmentActive == true` (segment mới thật sự).
- **`SegmentId` đã khoá:** bỏ qua.
- **Lần chấm sớm** (`IsPartial`):
  - Verify từng mục tiêu, `Live.LeadingChoice = Leading(...)`.
  - `PickEarly ≥ 0` → Ok, khoá segment.
- **Lần chấm cuối:** Verify từng mục tiêu, `PickFinal(..., ChoiceMargin)`.
  - `≥ 0` và `segment.Best.Label != noneLabel` → Ok.
  - `Ambiguous` → Uncertain.
  - `-1` → Wrong nếu `Best ≠ NONE`, ngược lại Uncertain.
  - Khoá segment, xoá bộ đếm, `LeadingChoice = -1`.
- **Điểm:**
  - C = `WordConfidence(verification của mục tiêu được chọn)`
  - S = frame có tay / tổng frame (tổng 0 → 1)
  - V = `WordSpeed(segment.FrameCount)`
  - Không Ok: targetProbability = `Probability` lớn nhất trong các verification.
- **`Seen`:** `segment.Best.Label` (`"?"` khi NONE). `Live.Signing = SegmentActive`.

- [ ] **Step 1: Viết test.** Nhãn giả `["YES","NO","HELLO","NONE"]`, calibration: ngưỡng `YES 0.0`, `NO 0.3`, `HELLO 0.0`, không confusers. `verify` dùng thẳng `AslWordVerifier.Verify` / `VerifyEarly(…, 0.8f)`. Helper `Seg(id, partial, logits…)`.

```csharp
// SignChoiceMatcherTests
[Test] public void PickFinal_NoneAccepted_MinusOne()
[Test] public void PickFinal_OneAccepted_ReturnsIt()
[Test] public void PickFinal_TwoAccepted_MarginDecides()   // 0.9 vs 0.6 → 0; 0.7 vs 0.6 → Ambiguous
[Test] public void PickEarly_FirstAccepted()

// WordAttemptTrackerTests
[Test] public void EarlyAccept_GivesOk_AndLocksSegment()   // partial YES 0.95 → Ok; final cùng id → null
[Test] public void FinalAccept_GivesOk()
[Test] public void FinalRejected_BestIsOtherWord_Wrong()   // mục tiêu NO, Best HELLO → Wrong, Seen "HELLO"
[Test] public void FinalRejected_BestIsNone_Uncertain()
[Test] public void NoneOnTop_NeverOk()                     // YES ngưỡng 0, top3 có YES nhưng NONE đứng đầu → không Ok
[Test] public void Choices_PicksIndexOfMatchedChoice()     // targets [NO, YES], YES qua → ChoiceIndex 1
[Test] public void Choices_TwoCloseAccepted_Uncertain()
[Test] public void Leading_FollowsEarlyBestTarget()
[Test] public void IgnoresSegmentStartedBeforeReset()      // active…, Reset, final id 5 → null; idle, active, final id 6 → kết quả
[Test] public void TwoSegments_TwoAttempts()               // YES id 1, YES id 2 → 2 Ok (DungeonWarning đỏ)
[Test] public void Stability_IsHandFrameRatio()            // 10 frame active, 8 có tay → S 0.8
[Test] public void TargetCaseInsensitive()                 // SetTargets(["yes"]) khớp "YES"
```

- [ ] **Step 2: FAIL → Step 3: viết 2 class → Step 4: PASS (cả bộ).**
- [ ] **Step 5: Commit.**

### Task 6: Trạng thái tiếng Việt, thử lại, nút R trên ô camera

**Files:**
- Create: `Assets/_GAME/UI/Runtime/SignInput/SignInputStatus.cs`, `RecognizerRetryPolicy.cs`
- Modify: `Assets/_GAME/UI/Runtime/Camera/ICameraFeedSource.cs` (`bool CanRetry`, `void Retry()`), `RecognizerFeedSource.cs`, `FakeFeedSource.cs`, `CameraFeedView.cs` (field `retryButton`), `Assets/_GAME/UI/Editor/FoundationBuilder.cs` (`BuildCameraFeedView`: nút "Thử lại (R)" trong `statusGroup`)
- Test: `Assets/_GAME/UI/Tests/Editor/SignInputStatusTests.cs`, `RecognizerRetryPolicyTests.cs`

**Interfaces:**
- Consumes: `AslRecognizer.Paused`, `CameraError`, `ModeSwitchPending`, `SetPaused`, `Restart` (Task 2).
- Produces:
  - `static string SignInputStatus.Text(AslConnectionState state, string statusMessage, float startingSeconds, bool paused, string cameraError, bool preparing)`: rỗng khi Live và không có gì cần báo.
  - `sealed class RecognizerRetryPolicy`:
    - `RecognizerRetryPolicy(float resetAfterConnectedSeconds)`
    - `void OnConnected(float now)`
    - `bool ShouldAutoRetry(float now)`: true lần đầu sau Error; false nữa cho tới khi đã Connected liên tục ≥ ngưỡng
  - `ICameraFeedSource.CanRetry`, `Retry()`:
    - Recognizer: `State == Error` → `Restart()`; `CameraError != null` → `SetPaused(false)`.
    - Fake: Error → Live.

Bảng chữ (khớp chuỗi trong `AslRecognizer` / `WebcamFeed`):

| Điều kiện | Chữ |
|---|---|
| Starting / Connecting | `Đang khởi động nhận diện… {n} s` |
| paused | `Camera đang tắt` |
| cameraError, hoặc lỗi chứa `"Webcam"` / `"webcam"` | `Không mở được webcam (ứng dụng khác đang dùng, hoặc bị chặn trong Quyền riêng tư › Camera) · R để thử lại` |
| lỗi chứa `"exited"` | `Máy nhận diện đã tắt · R để thử lại` |
| lỗi chứa `"stopped responding"` / `"Lost connection"` | `Máy nhận diện không phản hồi · R để thử lại` |
| lỗi chứa `"did not finish starting"` / `"Could not connect"` | `Máy nhận diện khởi động quá lâu · R để thử lại` |
| Error khác | `Nhận diện bị lỗi · R để thử lại` |
| preparing | `Đang chuẩn bị…` |
| Stopped | `Camera đang tắt` |

`CameraFeedView`: "Đang chờ camera…" đổi thành "Đang bật camera…". Nút `retryButton` chỉ hiện khi `source.CanRetry`, bấm thì `source.Retry()`.

- [ ] **Step 1: Viết test**: mỗi dòng của bảng một `[TestCase]`; `RetryPolicy`:

```csharp
[Test] public void FirstErrorRetries_SecondDoesNot()
[Test] public void ConnectedLongEnough_AllowsRetryAgain()   // OnConnected(0), ShouldAutoRetry(61) → true
[Test] public void ConnectedBriefly_StillNoRetry()          // OnConnected(0), ShouldAutoRetry(10) → false
```

- [ ] **Step 2: FAIL → Step 3: viết code.** `RecognizerFeedSource` ghi thời điểm vào Starting để tính `startingSeconds` (unscaled), và đọc `Paused` / `CameraError` / `ModeSwitchPending` của recognizer.
- [ ] **Step 4: PASS.** Chạy lại "Build Foundation" rồi các builder dùng `CameraFeedView` (HUD_Explore, Encounter, LearnSign, Dialogue, Practice, Shrine, DungeonWarning). Mở `UITest_Foundation`, đặt Fake sang Error → nút hiện, bấm → Live.
- [ ] **Step 5: Commit.**

### Task 7: `SignInputService` + prefab `SignInput`

**Files:**
- Create: `Assets/_GAME/UI/Runtime/SignInput/ISignInput.cs`, `SignInputService.cs`, `SignTargets.cs`, `SignInputDemand.cs`
- Create: `Assets/_GAME/UI/Editor/SignInputBuilder.cs` → output `Assets/_GAME/UI/Prefabs/SignInput.prefab`
- Modify: `Assets/_GAME/UI/Runtime/Camera/CameraFeedService.cs` (thêm `public AslRecognizer Recognizer`)
- Test: `Assets/_GAME/UI/Tests/Editor/SignTargetsTests.cs`, `SignInputDemandTests.cs`

**Interfaces:**
- Consumes: Task 2 (`SetPaused`, `Paused`, `ModeSwitchPending`, `LastModeSwitchSeconds`, `startPaused`), Task 3–6.
- Produces:

```csharp
public interface ISignInput
{
    bool Ready { get; }                 // Connected, có Hello, có frame webcam, không Preparing
    SignLive Live { get; }
    bool FreeRecognition { get; set; }  // camera HUD đang hiện
    object Owner { get; }
    void Expect(object owner, SignKind kind, IReadOnlyList<string> targets);
    void Release(object owner);         // chỉ xoá khi owner == Owner
    event Action<SignAttempt> AttemptCompleted;   // chỉ khi có Owner
    event Action LiveChanged;
    event Action<LastSignInfo> FreeSignRecognized; // chỉ khi không có Owner và FreeRecognition
}
```

- `static class SignTargets`: `IReadOnlyList<string> Filter(SignKind kind, IReadOnlyList<string> targets, IReadOnlyList<string> modelLabels, ICollection<string> rejected)`
  - Trim, bỏ null / rỗng, bỏ `IgnoredLetters` và `NONE`.
  - Giữ tên **theo nhãn model**; so khớp `OrdinalIgnoreCase`. Mục tiêu bị loại cho vào `rejected`.
  - `modelLabels == null` (chưa có Hello): giữ mọi mục tiêu đã trim, lọc lại khi Hello tới.
- `static class SignInputDemand`:
  - `bool ShouldRun(bool hasOwner, bool freeRecognition)` = `hasOwner || freeRecognition`
  - `AslMode ModeFor(bool hasOwner, SignKind kind)`: có owner → theo kind; không → Words
- `sealed class SignInputService : MonoBehaviour, ISignInput`:
  - `static ISignInput Instance`, `[SerializeField] SignInputTuning tuning`.

Hành vi `SignInputService`:
- **`Awake`:** lấy `CameraFeedService.Recognizer`; `DontDestroyOnLoad(transform.root.gameObject)` khi là root. Bản thứ hai → log lỗi và tự huỷ.
- **`Update`:**
  - `recognizer.SetPaused(!ShouldRun(...))` khi giá trị đổi.
  - `SetMode(ModeFor(...))` khi đổi; đổi chế độ thì `Reset()` tracker tương ứng.
  - Phím **R** → `Retry` khi `CanRetry`.
  - `Error` + `RetryPolicy.ShouldAutoRetry` → `Restart()`, log `[SignInput] Auto retry after: …`.
- **`Expect`:**
  - Lọc mục tiêu bằng `SignTargets.Filter`; có mục tiêu bị loại thì log `[SignInput] Not recognizable: …` một lần.
  - Không còn mục tiêu nào → không tạo tracker, `Live.Seen = ""`, trạng thái ô camera "Ký hiệu này chưa nhận diện được".
  - Kind Letter mà nhiều hơn 1 mục tiêu → log lỗi, chỉ dùng mục tiêu đầu.
- **`OnPrediction`:** đẩy vào tracker theo chế độ với `Time.unscaledTime`.
  - Có kết quả → `AttemptCompleted`, log `[SignInput] {Result} {Target} seen {Seen} score {Score} (c s v)`.
  - Luôn bắn `LiveChanged`; `Live.Fps = round(MeasuredFps)`, `Live.Preparing = ModeSwitchPending`.
- **`OnSignRecognized`** (không owner, `FreeRecognition`, Words) → `FreeSignRecognized(new LastSignInfo { Glyph = label, Score = SignScorer.FreeScore(confidence, tuning) })`.
- **`verify`** của `WordAttemptTracker` = `recognizer.VerifyWord`; chưa có Hello thì trả về verification rỗng (không Accepted), không ném lỗi.

Builder (menu `Tools/SignQuest/Signs/Build SignInput Prefab`): root `SignInput` gồm:
- `AslRecognizer`: `settings` = `Assets/_GAME/ASLRecognition/Settings/AslSettings.asset`, `initialMode` Words, `autoStart` true, `startPaused` true.
- `CameraFeedService`: mode Recognizer, `recognizer` gán sẵn.
- `SignInputService`.
- `AslSignConsoleLogger`: component bị tắt.

- [ ] **Step 1: Viết test**

```csharp
// SignTargetsTests
[Test] public void KeepsModelSpelling_CaseInsensitive()     // ["yes", " Hello "] → ["YES","HELLO"]
[Test] public void DropsUnknown_NoneAndSpecialLetters()      // ["DRAGON","NONE"] (Word), ["del","nothing","B"] (Letter) → ["B"], rejected chứa phần còn lại
[Test] public void NullOrEmpty_Dropped_NoThrow()
[Test] public void NoLabelsYet_KeepsTrimmed()
// SignInputDemandTests
[Test] public void RunsWithOwnerOrFreeRecognition()          // (false,false) → false; còn lại → true
[Test] public void ModeFollowsKind_FreeIsWords()
```

- [ ] **Step 2: FAIL → Step 3: viết code + builder → Step 4: PASS.** Chạy builder: prefab có đủ 4 component, tham chiếu đúng.
- [ ] **Step 5: Commit.**

### Task 8: Nối popup — `PopupSignLink` + hàm `Apply`

**Files:**
- Create: `Assets/_GAME/UI/Runtime/SignInput/PopupSignLink.cs`, `SignFeedback.cs`, `SignInputApply.cs`
- Test: `Assets/_GAME/UI/Tests/Editor/PopupSignLinkTests.cs`, `SignInputApplyTests.cs`, `SignFeedbackTests.cs`

**Interfaces:**
- Consumes: `ISignInput` (Task 7); các model / screen hiện có.
- Produces:
  - `sealed class PopupSignLink : IDisposable`
    - `PopupSignLink(ISignInput input, Func<bool> isActive, Func<(SignKind kind, IReadOnlyList<string> targets)> targets, Action<SignAttempt> onAttempt, Action<SignLive> onLive)`
    - `void Sync()`: `isActive()` → `Expect(this, …)`, ngược lại `Release(this)`; chỉ chuyển tiếp sự kiện khi `input.Owner == this`
    - `static PopupSignLink ForScreen(UIScreen screen, ISignInput input, …)`: `isActive = screen.IsOpen && UIScreenStack.Instance.Top == screen`; tự `Sync()` khi `UIScreenStack.Changed`, `screen.Opened`, `screen.Closed`
  - `static class SignFeedback`: `string For(SignAttempt a)`
    - Ok: `<b>Đúng rồi!</b> ` + (≥ 90 `Hoàn hảo.` · ≥ 75 `Rất chắc tay.` · còn lại `Thử giữ yên và rõ hơn để được điểm cao hơn.`)
    - Wrong: `<b>Chưa đúng.</b> Model thấy <b>{Seen}</b>.`
    - Uncertain, chữ cái: `Model <b>không chắc</b>. Đưa tay vào giữa khung và giữ yên.`
    - Uncertain, từ: `Model <b>không chắc</b>. Giơ tay, ký rõ rồi hạ tay.`
  - `static class SignInputApply`:
    - `void LearnSign(LearnSignGate gate, SignAttempt a)` → `gate.RecordAttempt(a.Result == Ok, a.Score.Score, SignFeedback.For(a))`
    - `void Practice(PracticeModel m, SignAttempt a)` → `m.Record(a.Result, a.Seen, SignFeedback.For(a))`
    - `void PracticeLive(PracticeModel m, SignLive l)` → `HoldSeconds`, `HoldRequired`, `TopGlyph = l.Seen`, `CameraFps = l.Fps`; `SecondGlyph` không đụng
    - `void Encounter(EncounterModel m, SignAttempt a)` → `m.Score = a.Score`
    - `void EncounterLive(EncounterModel m, SignLive l)` → `Recognizing = l.HandPresent || l.Signing`, `Recognized = l.Seen`, `CameraFps`
    - `(IReadOnlyList<string> targets, int[] map) Choices(IReadOnlyList<SignChoiceInfo> choices)`: chỉ lựa chọn `Learned`; `map[i]` = chỉ số gốc
    - `int ChoiceIndex(SignAttempt a, int[] map)`: Ok → `map[a.ChoiceIndex]`, ngược lại -1
    - `bool Highlight(ref int highlighted, SignLive l, int[] map)`: true nếu đổi

- [ ] **Step 1: Viết test** (`FakeSignInput : ISignInput` trong file test, có hàm `Raise(SignAttempt)`)

```csharp
[Test] public void OnlyTopLinkExpects()                // 2 link; link A active → Owner A; B active, A không → Owner B; attempt chỉ tới B
[Test] public void InactiveLinkReleases_OnlyItsOwn()
[Test] public void LearnSign_ThreeOkLearns()           // gate với InMemorySignBook + view giả: 3 Ok → book có glyph
[Test] public void Practice_RecordsSeenAndFeedback()
[Test] public void PracticeLive_LeavesSecondGlyph()
[Test] public void Choices_SkipUnlearned_MapBack()     // [A(learned), B(unlearned), C(learned)] → targets [A, C], map [0, 2]
[Test] public void ChoiceIndex_WrongIsMinusOne()
[Test] public void Highlight_ChangesOnlyOnDifference()
[TestCase(95, "Hoàn hảo.")] [TestCase(80, "Rất chắc tay.")] public void Feedback_Ok(int score, string tail)
[Test] public void Feedback_WrongNamesSeen()
```

- [ ] **Step 2: FAIL → Step 3: viết code → Step 4: PASS.**
- [ ] **Step 5: Commit.**

### Task 9: Scene `UITest_LiveSign` + bảng debug + chạy thử với webcam thật

**Files:**
- Create: `Assets/_GAME/UI/Editor/LiveSignBuilder.cs` (menu `Tools/SignQuest/UI/Build UITest_LiveSign`) → `Assets/_GAME/UI/Scenes/UITest_LiveSign.unity`
- Create: `Assets/_GAME/UI/TestScenes/UITestLiveSignController.cs`, `SignInputDebugPanel.cs`
- Docs: `Docs/ui/UI_LAYOUT_SPEC.md` §2.1 (Unity giữ webcam, `SignInput` prefab, tạm dừng tắt webcam), §4 (`ISignInput.Expect` thay `SignInput.expect`); `Docs/ASL_HANDOFF.md` 2f (pause, độ trễ đo được)

**Interfaces:**
- Consumes: prefab `SignInput` (Task 7), `PopupSignLink.ForScreen` + `SignInputApply` (Task 8), prefab popup / HUD / UIRoot hiện có (`FoundationBuilder.UIRootPath`, …).

Scene:
- UIRoot, HUD_Explore, `SignInput` prefab (thay cho object `CameraFeedService` Fake), 6 popup, Toast, EventSystem.
- Builder báo `Debug.LogError` và dừng nếu thiếu prefab nào; menu cần chạy trước được ghi trong lỗi.
- Controller tạo dữ liệu mẫu (chép gọn từ các `UITest*Controller`):

| Phím | Popup | Dữ liệu mẫu |
|---|---|---|
| L | LearnSign | Qua `LearnSignGate.Require`; luân phiên `B` (chữ) và `HELLO` (từ), cả hai chưa có trong Sổ |
| P | Practice | Station; lượt lần lượt `B`, `HELLO`, `L`, `YES`; Ok / Wrong / Uncertain chuyển lượt sau 1,5 s |
| E | Encounter | Quái; ký hiệu `Y` |
| D | Dialogue | Lựa chọn `YES` / `NO` / `HELP`; `HELP` chưa học → phím 3 mở LearnSign, kiểm Review Focus 1. `HELP` không có trong model, nên khi học sẽ hiện "chưa nhận diện được": đó là đúng, Review Focus 3 |
| S | Shrine | `THANK-YOU` / `GOODBYE` |
| W | DungeonWarning | Đỏ (Lv 1 vs 4): YES ×2 |

- Mỗi popup một `PopupSignLink.ForScreen`. HUD: `CameraVisibilityChanged` → `FreeRecognition`; `FreeSignRecognized` → `model.LastSign`, `hud.Refresh()`.
- Choice popup: Ok → `screen.Pick(index)`; controller xử lý `ChoicePicked` như controller cũ (Dungeon gọi `SignYes()`).
- `SignInputDebugPanel` (F2): trạng thái recognizer, chế độ, `Paused`, fps, `LastModeSwitchSeconds` (ms), Owner, mục tiêu, `Live`, lần ký gần nhất (kết quả, điểm, c/s/v).
- F1: trợ giúp liệt kê phím.

- [ ] **Step 1: Viết builder + controller + panel; chạy builder.**
- [ ] **Step 2: Toàn bộ EditMode PASS** (176 cũ + test mới).
- [ ] **Step 3: Kiểm tay trong Play** (người ngồi trước webcam; screenshot 1920×1080 qua UnityMCP nếu được):
  - **Khởi động:** ô camera HUD (C bật) hiện "Đang khởi động nhận diện… n s" → hình webcam. Ghi thời gian warm-up trong log server.
  - **Tạm dừng:** tắt camera HUD và không có popup → đèn webcam tắt, panel `Paused`. Mở popup → "Đang bật camera…" rồi có hình.
  - **LearnSign `B`:**
    - Giữ đúng 0,4 s → 1 chấm; giữ tiếp không thêm chấm; hạ tay làm lại → chấm 2, 3 → toast + đóng.
    - Ký `S` 0,8 s → sai, "Model thấy S".
  - **Chuyển chế độ:** LearnSign `HELLO` sau `B` → panel chế độ Words, độ trễ < 300 ms (ghi số đo). Lần đầu sau khởi động cũng không khựng.
  - **Practice:**
    - Thanh giữ tay chạy với chữ cái, đứng 0 với từ; top-1 đúng; không có top-2.
    - Lượt chuyển theo kết quả, chế độ đổi theo từng lượt.
  - **Encounter `Y`:** "Nhận được", điểm + 3 thanh c/s/v; bậc điểm đổi theo chất lượng.
  - **Dialogue:**
    - Viền teal theo từ đang ký; ký `YES` → chọn đúng thẻ.
    - Phím 3 → LearnSign đè lên, lần ký không chọn thẻ hội thoại; Esc → Dialogue nhận lại.
  - **Shrine / DungeonWarning đỏ:** `YES` một lần → 1/2, lần hai (segment mới) → chấp nhận; giữ tay một segment không đếm 2.
  - **HUD:** đóng hết popup, camera HUD bật, ký `HELLO` → dải "Vừa ký HELLO nn".
  - **Lỗi:**
    - Kill `asl_server.exe` → tự thử lại 1 lần (log); kill lần nữa ngay → lý do + "R để thử lại"; R → chạy lại.
    - Mở webcam bằng app Camera của Windows trước khi bật camera trong game → lỗi webcam, server vẫn Connected, đóng app rồi R → có hình.
  - **`timeScale`:** đặt `Time.timeScale = 0.25` (Encounter) → giữ tay vẫn 0,4 s thật.
- [ ] **Step 4: Cập nhật docs** (spec §2.1, §4; handoff 2f với số đo: warm-up, độ trễ chuyển chế độ, fps).
- [ ] **Step 5: Commit.**

---

## Ngoài phạm vi

- Logic trận đấu / rương thật (dừng đồng hồ quái khi `Ready == false`, sát thương theo bậc điểm): chỉ có `Ready` để gameplay dùng sau.
- Bước ký chữ kích hoạt Shrine (`ActivationGlyph`): chưa có UI. Khi làm thì dùng `Expect(owner, SignKind.Letter, [glyph])` trước khi hiện popup.
- Đặt `SignInput` vào `GamePlay.unity` / `Map.unity`: chưa có UI ở đó.
- Top-k cho chữ cái, ô "top-2" của Practice (Q8: không làm).
- Phím "ký đúng" giả trong game thật (Editor / Development build): các scene Fake đã có phím 1/2/3. Thêm vào `SignInputService` khi có presenter gameplay thật.
- Chỉnh `MaxJitter` và các mốc khác: sau khi chơi thử, chỉ cần sửa `SignInputTuning`.
