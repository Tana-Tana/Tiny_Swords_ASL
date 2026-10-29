# Tích hợp video mẫu ký hiệu — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Đưa 128 video hướng dẫn (28 chữ cái + 100 từ) từ repo training `D:\Do_An\tutorial_videos` vào game, để `SignVideoView` (Popup_LearnSign, Popup_Practice) phát đúng video của từng ký hiệu thay cho 2 clip test HUNGRY.

**Architecture:** Một script Python chép nguyên video từ `D:\Do_An` (chỉ đọc) vào `Assets/_GAME/Signs/Videos/`; một Editor builder quét thư mục đó, đặt import settings và tạo asset `SignVideoLibrary` (glyph → VideoClip). Màn hình nhận clip qua `SignLessonInfo.Video` như hiện nay; chỗ tạo `SignLessonInfo` gọi `library.Fill(lesson)`. `SignVideoView` gọn lại còn 2 nút tốc độ.

**Tech Stack:** Unity 6000.3.7f1, `UnityEngine.Video`, NUnit EditMode; Python 3.11, pytest.

**Spec:** `Docs/ui/UI_LAYOUT_SPEC.md` §2 (`SignVideoView`), §3.4 (Popup_LearnSign), Station (Popup_Practice) — kế hoạch này sửa §2: bỏ Mirror và Góc 45°. Quyết định cũ: dùng VideoClip ref, không Addressables.

## Hiện trạng (đã kiểm tra 2026-10-28)

- `D:\Do_An\tutorial_videos\{alphabet,words}\<NAME>.mp4` + `manifest.json` (commit `edb75e6`, `02abf87` của Tân). H.264, phần lớn 1280×720 (có clip 852×480), 25/29,97 fps, tổng 78 MB.
- Mỗi clip mở đầu bằng khung tiêu đề 1,6 s (nền xanh + tên ký hiệu, fade sang phần hướng dẫn).
- Chữ cái: 10–17 s, người ký bên phải, chữ cái to bên trái. Từ: clip ASLU 2–5 s.
- Tên file khớp nhãn model: 100/100 từ (`words_v4/labels.json`); A–Z khớp; `nothing`/`space` khác hoa thường (`Nothing.mp4`, `Space.mp4`); `del` không có video.
- `SignVideoView` hiện có 4 nút (0,5× · 1× · Mirror · Góc 45°), placeholder "Chưa có video mẫu …" khi clip null. `SignLessonInfo.Video/VideoAngle`. Chưa có catalog ký hiệu; clip chỉ được gán tay trong `UITest*Controller`.
- Nút "Tab · video mẫu" (Popup_Encounter) và nút video của `HintPanel` phát `VideoRequested` nhưng chưa ai nghe.
- `*.mp4` đi qua Git LFS (`.gitattributes`).

## Quyết định

| # | Nội dung | Trạng thái |
|---|---|---|
| D1 | Giữ nguyên khung tiêu đề trong video | **Chốt 2026-10-28** |
| — | Bỏ Mirror của video mẫu (mirror camera người chơi giữ nguyên) | **Chốt 2026-10-28** |
| — | Bỏ nút Góc 45° và mọi thứ về clip góc (`VideoAngle`) | **Chốt 2026-10-28** |
| D2 | Không cắt khung hình chữ cái (cắt sẽ làm lệch chữ trên khung tiêu đề) | Hệ quả của D1 |
| — | Video luôn thu nhỏ vừa khung (letterbox), không bao giờ zoom/cắt | **Chốt 2026-10-28** |
| — | Nút phóng to / thu nhỏ video kiểu YouTube | **Chốt 2026-10-28** (Task 4) |
| D5 | ~~Chép nguyên file~~ → **mã hoá lại bắt buộc** (2026-10-28): file gốc là H.264 High 4:4:4 mà Unity/Windows không đọc được → H.264 yuv420p High, BT.709, không B-frame, không tiếng, giữ độ phân giải/fps/khung tiêu đề (102,8 MB qua LFS) | Đã làm |
| D3 | Tốc độ mặc định 1× cho mọi ký hiệu; người chơi đổi sang 0,5× thì giữ lựa chọn đó cho tới khi popup đóng | **Chốt 2026-10-28** |
| D6 | Popup video cho Popup_Encounter / HintPanel | **Chốt 2026-10-28: làm sau** (Task 6) |
| D7 | Xoá `TestSign_HUNGRY*.webm` khi scene test dùng thư viện thật | **Chốt 2026-10-28** |

Nguồn video là YouTube (kênh ASLU/Lifeprint và video bảng chữ cái `DBQINq0SsAw`): dùng cho đồ án được, nên ghi nguồn ở Credits; script lưu `sources.json` cho việc đó.

## Global Constraints

- Không bao giờ ghi vào `D:\Do_An` (repo training) — chỉ đọc. Chạy Python với `PYTHONDONTWRITEBYTECODE=1`.
- Glyph là khoá chung với `ISignBook` và model: so khớp **không phân biệt hoa thường** (`StringComparer.OrdinalIgnoreCase`, như `InMemorySignBook`).
- `SignVideoView` API sau kế hoạch: `SetClip(string glyph, VideoClip clip)`, `Play()`, `Stop()`, `SetHalfSpeed(bool)`, `HalfSpeed`, `Expanded`, `SetExpanded(bool)`, `ToggleExpanded()`.
- Video luôn **vừa khung**: `AspectRatioFitter.AspectMode.FitInParent` (cả khung nhỏ lẫn khi phóng to), thừa chỗ thì để viền `CamBg`; không dùng `EnvelopeParent`, không đổi `uvRect` để zoom.
- Video mẫu không lật: `screen.uvRect` luôn `(0,0,1,1)`. Không đụng mirror của camera (`CameraFeedLayout`, `ICameraFeedSource`, chữ "CAM · mirror").
- Video chạy bằng clock Freerun (không bị `Time.timeScale` 0,25 / 0 làm chậm) — giữ nguyên.
- Prefab / scene test do builder sinh ra (`Tools/SignQuest/...`); sửa builder rồi chạy lại, không sửa tay prefab.
- Code UI ở `Assets/_GAME/UI` (asmdef `SignQuest.UI`, `.Editor`, `.TestScenes`, `.Tests.Editor`).
- Commit chỉ khi bạn bảo.

## Review Focus

1. **Đổi sang ký hiệu khác mà RenderTexture còn frame cuối của ký hiệu cũ** → thoáng thấy sai ký hiệu. Kỳ vọng: ẩn màn hình cho tới khi clip mới phát frame đầu. (Task 3, kiểm ở Task 5: Practice → B → mở 2 thẻ liên tiếp.)
2. **Glyph khác hoa thường / có gạch nối** (`nothing` vs `Nothing.mp4`, `thank-you`, ` A `) → vẫn ra clip. (Task 2, test `Find`.)
3. **Ký hiệu không có video** (`del`, glyph lạ, null/rỗng) → placeholder, nút tắt, không exception. (Task 2 test `Fill`; Task 5 kiểm tay.)
4. **Đóng popup khi video đang prepare / đang chạy** rồi mở ký hiệu khác → không phát tiếp clip cũ, không rò RenderTexture. (Task 3.)
5. **Đang phóng to thì popup đóng, chuyển sang phase "Kiểm tra nhanh" (video ẩn), đổi ký hiệu, hoặc bấm Esc** → Esc chỉ thu nhỏ (không đóng popup); đóng popup / ẩn video thì tự thu nhỏ, mở lại không còn lớp phóng to sót lại; đổi ký hiệu thì lớp phóng to phát clip mới. (Task 4.)

---

### Task 1: Chép video vào project

**Files:**
- Create: `Tools~/SignVideos/copy_sign_videos.py`
- Create: `Tools~/SignVideos/test_copy_sign_videos.py`
- Output (commit qua LFS): `Assets/_GAME/Signs/Videos/Letters/<GLYPH>.mp4`, `Assets/_GAME/Signs/Videos/Words/<GLYPH>.mp4`, `Assets/_GAME/Signs/Videos/sources.json`

**Interfaces:**
- Produces: tên file = glyph của manifest (`THANK-YOU.mp4`, `Nothing.mp4`); `sources.json` = `{ "<GLYPH>": {"kind": "letter"|"word", "source": "<youtube id>"} }`.

- [ ] **Step 1: Viết test** cho `plan_copies(manifest: dict, src: Path, dst: Path) -> list[tuple[Path, Path, dict]]`

```python
def test_alphabet_goes_to_letters_words_to_words(tmp_path):
    m = {"alphabet": {"A": {"source": "x"}}, "words": {"HELLO": {"source": "y"}}}
    pairs = plan_copies(m, tmp_path / "src", tmp_path / "dst")
    assert [(s.relative_to(tmp_path / "src").as_posix(), d.relative_to(tmp_path / "dst").as_posix()) for s, d, _ in pairs] == [
        ("alphabet/A.mp4", "Letters/A.mp4"), ("words/HELLO.mp4", "Words/HELLO.mp4")]

def test_sources_record_kind_and_id(tmp_path):
    m = {"alphabet": {"A": {"source": "x"}}, "words": {"HELLO": {"source": "y"}}}
    assert sources(m) == {"A": {"kind": "letter", "source": "x"}, "HELLO": {"kind": "word", "source": "y"}}

def test_unknown_category_raises(tmp_path):
    with pytest.raises(ValueError):
        plan_copies({"numbers": {"1": {}}}, tmp_path, tmp_path)
```

- [ ] **Step 2: Chạy, phải FAIL** — `PYTHONDONTWRITEBYTECODE=1 python -m pytest "Tools~/SignVideos" -q`.
- [ ] **Step 3: Viết `plan_copies`, `sources(manifest) -> dict`, `main(src="D:/Do_An/tutorial_videos", dst="Assets/_GAME/Signs/Videos")`** — `main` báo lỗi nếu file nguồn thiếu, `shutil.copy2` khi đích chưa có hoặc khác kích thước, ghi `sources.json` (UTF-8, indent 2, sort keys), in số file + tổng MB.
- [ ] **Step 4: Chạy test → PASS (3).**
- [ ] **Step 5: Chạy thật** — `PYTHONDONTWRITEBYTECODE=1 python "Tools~/SignVideos/copy_sign_videos.py"` → 28 file `Letters`, 100 file `Words`, ~78 MB; `git -C D:/Do_An status --short` không có thay đổi mới.
- [ ] **Step 6: Commit** — `git lfs ls-files` liệt kê 128 mp4 mới.

### Task 2: `SignVideoLibrary` + builder

**Files:**
- Create: `Assets/_GAME/UI/Runtime/Signs/SignVideoLibrary.cs`
- Create: `Assets/_GAME/UI/Editor/SignVideoLibraryBuilder.cs`
- Output: `Assets/_GAME/Signs/SignVideoLibrary.asset`
- Test: `Assets/_GAME/UI/Tests/Editor/SignVideoLibraryTests.cs`, `Assets/_GAME/UI/Tests/Editor/SignVideoCoverageTests.cs`

**Interfaces:**
- Consumes: thư mục video của Task 1.
- Produces (namespace `SignQuest.UI`):
  - `sealed class SignVideoLibrary : ScriptableObject`
  - `[Serializable] sealed class SignVideoLibrary.Entry { public string Glyph; public SignKind Kind; public VideoClip Clip; }`
  - `IReadOnlyList<Entry> Entries { get; }`
  - `void SetEntries(IEnumerable<Entry> entries)` — trùng glyph: entry sau thắng.
  - `Entry Find(string glyph)` — trim + OrdinalIgnoreCase; null/rỗng/không có → `null`.
  - `void Fill(SignLessonInfo lesson)` — gán `lesson.Video` từ `Find(lesson.Glyph)`; không có → null; `lesson == null` → không làm gì.
  - Editor: menu `Tools/SignQuest/Signs/Build Sign Video Library`; `SignVideoLibraryBuilder.LibraryPath = "Assets/_GAME/Signs/SignVideoLibrary.asset"`; `static SignVideoLibrary Build()`.

- [ ] **Step 1: Viết test tra cứu** (`ScriptableObject.CreateInstance`, entry có `Clip` null là đủ; `DestroyImmediate` ở TearDown)

```csharp
[Test] public void Find_IgnoresCaseAndSpaces()        // "nothing" → "Nothing"; " thank-you " → "THANK-YOU"
[Test] public void Find_UnknownOrEmpty_ReturnsNull()  // "del", "", null
[Test] public void Fill_SetsClipFromEntry()           // Clip = AssetDatabase.LoadAssetAtPath<VideoClip>(".../Signs/Videos/Words/HUNGRY.mp4")
[Test] public void Fill_UnknownGlyph_LeavesNull()
[Test] public void Fill_NullLesson_DoesNotThrow()
[Test] public void SetEntries_DuplicateGlyph_LastWins()
```

- [ ] **Step 2: Viết test độ phủ** (nhãn đọc bằng `File.ReadAllText` từ `ASLServer~/models/words_v4/labels.json`, `ASLServer~/labels/alphabet.json`; library load bằng `AssetDatabase` tại `LibraryPath`)

```csharp
[Test] public void EveryWordLabelHasClip()     // 100 nhãn trừ "NONE"
[Test] public void EveryLetterAtoZHasClip()    // "del" được phép thiếu
[Test] public void KindsMatchFolders()         // Letters → Letter, Words → Word
```

- [ ] **Step 3: Chạy → FAIL** (Unity Test Runner EditMode; test tra cứu chạy được cả bằng `sh "Tools~/EditModeTests/run.sh"`).
- [ ] **Step 4: Viết `SignVideoLibrary`** — `List<Entry>` serialize + `Dictionary` dựng lười (sau deserialize / `SetEntries`).
- [ ] **Step 5: Viết builder** — quét `*.mp4` trong `Letters`, `Words`; `VideoClipImporter`: `importAudio = false`, transcode tắt (`defaultTargetSettings.enableTranscoding = false`), `SaveAndReimport` khi đổi; glyph = tên file; tạo/cập nhật asset giữ GUID; log số entry.
- [ ] **Step 6: Chạy menu trong Unity, chạy test → PASS** (9 test mới + 167 cũ).
- [ ] **Step 7: Commit** (code + test + `.asset` + `.meta` của video).

### Task 3: `SignVideoView` gọn lại — chỉ còn 0,5× / 1×

**Files:**
- Modify: `Assets/_GAME/UI/Runtime/Signs/SignVideoView.cs`
- Modify: `Assets/_GAME/UI/Runtime/Lesson/LearnSignModel.cs:24-26` (xoá `VideoAngle`)
- Modify: `Assets/_GAME/UI/Runtime/Lesson/LearnSignScreen.cs:58`, `Assets/_GAME/UI/Runtime/Practice/PracticeScreen.cs:128`
- Modify: `Assets/_GAME/UI/Editor/LearnSignBuilder.cs:93-140` (`BuildVideoView`), `Assets/_GAME/UI/Editor/PracticeBuilder.cs:195-202`
- Modify: `Docs/ui/UI_LAYOUT_SPEC.md:89` → "Video mẫu + nút 0,5× / 1×"; bỏ "mirror bằng uvRect"; ghi chú video có khung tiêu đề 1,6 s ở đầu.

**Interfaces:**
- Consumes: không có từ task trước.
- Produces: `SetClip(string glyph, VideoClip clip)` thay `SetClips(...)`. Tốc độ (D3): field `halfSpeed` mặc định `false` (1×); `Play()` từ `OnOpened` đặt lại 1×, đổi ký hiệu trong lúc popup mở thì giữ tốc độ người chơi đã chọn.

- [ ] **Step 1: Xoá Mirror và Góc 45°** — bỏ field `mirror`, `mirrorButton`, `mirrorOn`, `angleButton`, `angleOn`, `_angle`, `_useAngle`, `Mirror`, `UsingAngle`, `SetMirror`, `SetAngle`; `uvRect` cố định `(0,0,1,1)`; sửa summary của class. Xoá `SignLessonInfo.VideoAngle` và mọi chỗ dùng (compile sẽ chỉ ra — gồm các `UITest*Controller`, sửa ở Task 5).
- [ ] **Step 2: Ẩn frame cũ** — khi `Play()` đổi sang clip khác: `screen.enabled = false`, xoá RT (`RenderTexture.active = _texture; GL.Clear(false, true, Color.clear); RenderTexture.active = null`), bật lại trong `_player.started` (đăng ký một lần ở `Awake`); `Apply()` dùng cờ `_hasFrame` thay cho `_texture != null`.
- [ ] **Step 3: Dừng khi tắt** — `OnDisable()` gọi `_player.Stop()` nhưng giữ `_playing`; `OnEnable()` phát lại nếu `_playing`. Kiểm `LearnSignScreen`/`PracticeScreen` gọi `video.Stop()` khi đóng; thiếu thì thêm.
- [ ] **Step 4: Gọi API mới** ở 2 screen: `video.SetClip(sign.Glyph, sign.Video)`; `OnOpened` gọi `video.SetHalfSpeed(false)` trước `video.Play()`.
- [ ] **Step 5: Builder**
  - `LearnSignBuilder.BuildVideoView`: chỉ còn `HalfSpeed`, `NormalSpeed`; lưới 1 hàng (`constraintCount = 2`, `cellSize = Px((260f - 6f) / 2f, 40f)` như cũ); root `Px(260f, 310f)` (260 + 10 + 40); comment "2×2 buttons" → "two speed buttons".
  - `PracticeBuilder`: `grid.constraintCount = 2`, `cellSize = Px(120f, 40f)`, giữ `FlexibleGridColumns`; xoá dòng đổi nhãn "45°"; comment "the four buttons" → "the two speed buttons".
- [ ] **Step 6: Toàn bộ EditMode test → PASS** (hành vi VideoPlayer kiểm ở Task 5).
- [ ] **Step 7: Commit.**

### Task 4: Nút phóng to / thu nhỏ video

**Files:**
- Modify: `Assets/_GAME/UI/Runtime/Signs/SignVideoView.cs`
- Modify: `Assets/_GAME/UI/Runtime/Lesson/LearnSignScreen.cs`, `Assets/_GAME/UI/Runtime/Practice/PracticeScreen.cs`
- Modify: `Assets/_GAME/UI/Editor/LearnSignBuilder.cs` (`BuildVideoView`)
- Create: `Assets/_GAME/UI/Sprites/UI_Expand_64.png`, `UI_Collapse_64.png` (vẽ bằng PIL như `UI_Ring_64.png`: 4 góc vuông trắng hướng ra / hướng vào, nền trong suốt; import Sprite, Point)

**Interfaces:**
- Consumes: `SignVideoView` của Task 3.
- Produces: `bool Expanded { get; }`, `void SetExpanded(bool value)`, `void ToggleExpanded()`.

Hành vi:
- Nút tròn tối nhỏ (28 px mockup, icon Expand) ở **góc dưới phải** của khung video, chỉ hiện khi có clip. Bấm → lớp phóng to; phím **F** cũng bật/tắt (chỉ khi popup chứa video đang ở đỉnh stack, cùng cách `DialogueScreen` kiểm `UIScreenStackTop() != this`).
- Lớp phóng to = con `Expanded` của prefab (nền `Night` alpha 0,85 phủ kín + `RawImage` dùng **chung RenderTexture**, `AspectRatioFitter` FitInParent trong vùng chừa lề 48 px mockup + nút Collapse cùng góc dưới phải). Khi mở: `SetParent` vào transform của `UIScreen` chứa view (`GetComponentInParent<UIScreen>()`, popup đã stretch toàn màn hình), `SetAsLastSibling`, stretch; khi đóng: trả về chỗ cũ. Vẫn chạy cùng `VideoPlayer` nên tốc độ/thời điểm không đổi, mirror không có.
- Thu nhỏ khi: bấm Collapse, bấm nền tối, F, Esc, `OnDisable` của view (popup đóng / video bị ẩn ở phase Kiểm tra nhanh), `Stop()`.
- `SetClip` đổi clip khi đang phóng to → lớp phóng to cũng ẩn hình cho tới frame đầu (dùng chung cờ `_hasFrame` của Task 3).

- [ ] **Step 1: Vẽ 2 icon** bằng script PIL trong scratchpad, lưu vào `Assets/_GAME/UI/Sprites/`; import settings như `UI_Ring_64.png`.
- [ ] **Step 2: `SignVideoView`** — field `expandButton`, `expandedRoot`, `expandedScreen` (RawImage), `expandedAspect`, `collapseButton`, `expandedBackground` (Button); `SetExpanded`, `ToggleExpanded`, `Expanded`; `EnsureTexture` gán texture + tỉ lệ cho cả 2 RawImage; `Apply()` ẩn `expandButton` khi không có clip.
- [ ] **Step 3: Esc / F trong screen** — `LearnSignScreen` và `PracticeScreen`: `public override void OnEscape() { if (video.Expanded) video.SetExpanded(false); else base.OnEscape(); }`; `Update()` đọc `Keyboard.current.fKey` khi `IsOpen` và là đỉnh stack → `video.ToggleExpanded()`. Phím 1/2/3, P, B của scene test: không đụng.
- [ ] **Step 4: Builder** — thêm nút Expand vào `VideoBox/Screen` (neo góc dưới phải, lề 6), dựng `Expanded` (inactive) trong prefab SignVideoView; chạy lại builder Popup_LearnSign rồi Popup_Practice.
- [ ] **Step 5: Toàn bộ EditMode test PASS** (kiểm hành vi ở Task 5) → Commit.

### Task 5: Nối thư viện vào scene test, bỏ clip HUNGRY giả

**Files:**
- Modify: `Assets/_GAME/UI/TestScenes/UITestLearnSignController.cs:21-41`, `UITestPracticeController.cs:21-109`, `UITestDialogueController.cs` (nếu có tạo `SignLessonInfo`)
- Modify: `Assets/_GAME/UI/Editor/LearnSignBuilder.cs:26-27`, `PracticeBuilder.cs:24, 471` (chỗ gán `videoFront/videoAngle`)
- Delete (D7): `Assets/_GAME/UI/TestScenes/Videos/TestSign_HUNGRY.webm`, `TestSign_HUNGRY_45.webm` (+ `.meta`)

**Interfaces:**
- Consumes: `SignVideoLibraryBuilder.LibraryPath`, `SignVideoLibrary.Fill` (Task 2).

- [ ] **Step 1:** Thay `[SerializeField] VideoClip videoFront, videoAngle` bằng `[SerializeField] SignVideoLibrary library`; mọi `SignLessonInfo` trong controller đi qua `library.Fill(info)` (Practice: cả vòng trạm lẫn mọi thẻ mở từ Sổ).
- [ ] **Step 2:** Builder gán `library` = `AssetDatabase.LoadAssetAtPath<SignVideoLibrary>(SignVideoLibraryBuilder.LibraryPath)`; asset chưa có → `Debug.LogError` nêu menu cần chạy trước và dừng.
- [ ] **Step 3:** Chạy lại "Build Popup_LearnSign + UITest_LearnSign" rồi "Build Popup_Practice + UITest_Practice" (mở lại `TestCam.unity` bằng `EditorSceneManager.OpenScene` trước nếu bị báo dirty).
- [ ] **Step 4: Kiểm tay trong Play** (screenshot 1920×1080 qua UnityMCP nếu kết nối được):
  - UITest_LearnSign: video HUNGRY thật (khung tiêu đề rồi người ký), không lật, 2 nút 0,5× / 1×, mặc định 1×; cột trái ngắn đi 42 px không làm hở/lệch phần dưới.
  - UITest_Practice: `B` → mở thẻ chữ cái (1×), bấm 0,5×, rồi ngay thẻ từ khác (vẫn 0,5×; đóng mở lại popup → 1×) → không lộ frame thẻ trước; thẻ `WAIT` (852×480) đúng tỉ lệ; ký hiệu không có video → placeholder.
  - Video 16:9 trong khung gần vuông: thấy trọn khung hình, có viền trên/dưới, không bị cắt.
  - Phóng to (nút và F): video to giữa màn hình, đúng tỉ lệ, chạy tiếp không giật về đầu; Esc → thu nhỏ, popup vẫn mở; Esc lần nữa → đóng popup như cũ.
  - Practice: đang phóng to → chuyển sang phase "Kiểm tra nhanh" → lớp phóng to biến mất; đóng popup khi đang phóng to → mở lại thì video ở khung nhỏ.
  - `Time.timeScale = 0.25` và `0` → video vẫn đúng tốc độ.
  - Đóng popup giữa chừng rồi mở ký hiệu khác → không phát clip cũ.
- [ ] **Step 5:** Toàn bộ EditMode test PASS → Commit.

### Task 6 (làm sau — D6): `Popup_SignVideo` cho Encounter / HintPanel

Popup nhỏ chứa `SignVideoView` dùng chung + nút đóng (Esc/Tab), mở từ `EncounterScreen.VideoRequested` với ký hiệu đang đánh; theo quy trình UI: builder → prefab + `UITest_SignVideo`, screenshot. Mockup không có layout cho popup này → cần bạn duyệt vị trí/kích thước trước khi dựng.

---

## Ngoài phạm vi

- Nén lại video (D5) — làm sau nếu dung lượng build/LFS thành vấn đề.
- Catalog ký hiệu đầy đủ (`SignDefinition`: nghĩa tiếng Việt, handshape, nơi học…) — `SignVideoLibrary` chỉ lo video.
- Cắt ngắn clip chữ cái (10–17 s có phần nói) — xem lại sau khi chơi thử.
