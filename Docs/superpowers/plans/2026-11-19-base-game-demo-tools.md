# SignQuest base game — Kế hoạch 3: lớp DemoTools — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Lớp "chỉ dành cho buổi demo" theo spec §11: assembly `SignQuest.Game.DemoTools` với component `DemoDirector` trong `Game.unity` — 9 preset nhảy cảnh (S0–S3 + các cảnh giữa), phím Ctrl+1…9 / F5 / F6 / F7 / F8 / F1 / F2, ép thứ tự ký hiệu theo từng điểm; cập nhật tài liệu kịch bản cho khớp game; đo fps trên bản build.

**Nhánh:** `base-game-plan2` (kế hoạch 2 chưa commit — nên commit trước khi chạy kế hoạch này để diff của kế hoạch 3 tách riêng).

**Architecture:** `Game` (không biết gì về DemoTools) mở một móc duy nhất: `Game.Next` — một `GameStart` một lần, đọc trong `Game.Start` (progress thay cho save, file save, vị trí Pim, `ISignQueueOverride`). Nhảy cảnh = dựng `SaveData` từ preset rồi `Game.Restart(start)` nạp lại `Game.unity` (cách `NewGame` đang làm; `SignInput` sống qua reload nhờ `DontDestroyOnLoad`) → mọi điểm tương tác, quest, HUD dựng lại sạch. Logic preset, override, đo fps là class thuần trong DemoTools (test ngoài Unity); `DemoDirector` chỉ đọc phím và gọi API công khai của `Game`. Ép thứ tự đổi từ "hàng đợi theo ngữ cảnh" sang **theo điểm** (`spotId` = `EventId`): goblin 1 mọi đòn ra B, goblin 2 mọi đòn ra O, Rương Chữ ra L; Rương Ôn không bị ép nên giữ hạng (trả minor đã hoãn).

**Tech Stack:** Unity 6000.3, C# 9, UGUI + TMP, Input System 1.18, NUnit EditMode, Newtonsoft.Json (save).

**Spec:** `Docs/superpowers/specs/2026-11-13-signquest-base-game-design.md` (§8 ép thứ tự, §11 lớp demo, §13 tuần 3) · kịch bản `Docs/SignQuest — Kịch bản demo trước hội đồng.md` (bảng "Save state và phím debug", cảnh 1–9) · kế hoạch 2 `Docs/superpowers/plans/2026-11-14-base-game-world.md` (mục "Lệch khỏi spec") · ledger `.superpowers/sdd/2026-11-14-base-game-world/progress.md`.

### Quyết định của kế hoạch này (người dùng duyệt cùng kế hoạch)

1. **Ép thứ tự theo điểm, không theo hàng đợi.** `ISignQueueOverride.TryNext(context, spotId, out glyph)`; `MonsterSpot`/`ChestSpot` truyền `EventId`. Hàng đợi tiêu thụ dần dễ lệch (goblin 1 cần 2 hay 3 đòn tuỳ điểm ký); ép theo điểm thì đòn nào của goblin 1 cũng là B. Nhãn thẻ của ký hiệu bị ép theo luật thường (`ReasonFor`: "ĐẾN HẠN", "CHỮ MỚI"…), đúng lời dẫn cảnh 6.
2. **Rương Ôn: yếu trước, rồi mới đến hạn.** Hiện tại ứng viên = yếu ∪ đến hạn; sau "login mới" mọi ký hiệu đều đến hạn nên 3 rương ra HELLO, YES, NO thay vì HELLO, O, HELLO (kịch bản cảnh 7). Luật mới: có ký hiệu yếu → chỉ ký hiệu yếu; không có → ký hiệu đến hạn; không có → cả Sổ; thứ tự theo `LearnedOrder`, quay vòng theo hạng.
3. **Save của preset tách file.** Sau một lần nhảy cảnh, game ghi vào `save.demo.json` (Đền vẫn lưu bình thường) cho tới hết phiên Play; Play thường vẫn đọc/ghi `save.json`. Save thật của người dùng không bao giờ bị preset đè.
4. **9 preset, mỗi cảnh một preset.** S0–S3 giữ tên của kịch bản (Ctrl+1 = S0, Ctrl+4 = S1, Ctrl+5 = S2, Ctrl+7 = S3); cảnh 2, 3, 6, 8, 9 là preset kế thừa (`Base`) từ preset trước, chỉ ghi phần thêm. S2 = "sau M05" (đứng ở Đền, M06); cảnh 6 = S2 + Đền đã lưu.
5. **F1 tách hai bảng:** `Game` giữ F1 với bảng phím của người chơi (bỏ dòng "Dự phòng"); `DemoDirector` thêm bảng phím demo hiện cùng lúc bên dưới. F2 (bảng debug) chuyển hẳn sang `DemoDirector`, thêm dòng vị trí Pim + tầng + fps.
6. **Tắt ở bản build thường:** assembly luôn biên dịch; `DemoDirector.OnEnable` tự tắt khi `!UNITY_EDITOR && !SIGNQUEST_DEMO`. Bản build demo thêm define qua `BuildPlayerOptions.extraScriptingDefines` (menu riêng), không sửa `ProjectSettings/`.

## Global Constraints

- **Không git commit / push / merge.** Mỗi task kết thúc bằng "Liệt kê file đã đổi"; người dùng tự commit. Bỏ qua mọi bước commit/finishing-branch của skill.
- Không sửa `Assets/_GAME/Scenes/Map.unity`, `Assets/_GAME/Prefabs/Map/*`, `Assets/_GAME/Scripts/Map/*`, `ProjectSettings/`, `Packages/`, `ASLServer~/`, `Assets/_GAME/ASLRecognition/`. `Tools~/EditModeTests/game-test.sh` chỉ sửa local (Task 3), không đề nghị commit.
- `SignQuest.Game` (runtime) **không** tham chiếu `SignQuest.Game.DemoTools`: `SignQuest.Game.asmdef` không đổi references; `grep -r DemoTools Assets/_GAME/Game --include=*.cs` chỉ được ra kết quả trong `Game/Editor/` (không có cũng được).
- Không có `if (glyph == …)` trong `Assets/_GAME/Game/`; ký hiệu cụ thể của demo chỉ nằm trong `DemoTools/Editor/DemoPresetTable.cs` và giá trị mặc định của `DemoDirector.forcedSigns`.
- Không `UnityEngine.Random` / `System.Random`.
- Giữ nguyên nội dung chữ cái (cửa rune F, phòng A/T) — người dùng sẽ train lại model chữ cái. STUCK đang tắt: preset ghi `STUCK` với fallback `PLEASE`.
- Chuỗi hiện cho người chơi: tiếng Việt có dấu; không dùng ✓/✕ (LiberationSans thiếu).
- Sau mỗi lần nhảy cảnh: `Time.timeScale == 1`, `GameplayInput.Blocked == false`, không có scene Map/Content nạp hai lần.
- Sau mỗi lần sửa `.cs`: `sh "Tools~/EditModeTests/game-test.sh"` (Game và DemoTools PASS hết; 10 test UI luôn fail ngoài Unity là bình thường) và, khi Unity mở, `refresh_unity` + `read_console` không lỗi biên dịch (bỏ qua lỗi URP "Missing types…"). Trước mỗi lệnh UnityMCP: `AppActivate(<pid Unity>)`. Play qua MCP: `Application.runInBackground = true`, **không** chụp màn hình trong Play.
- Trước khi Play/chạy build: sao lưu `C:\Users\Admin\AppData\LocalLow\PROMICI\Tiny_Swords_ASL\SignQuest\save.json`, trả lại sau; so hash để chắc preset không đè nó.

## Review Focus

1. **Nhảy cảnh giữa chừng:** Ctrl+N khi popup đang chờ ký, giữa trận (slow-motion), lúc bài học đang mở, hay ngay trong lúc map đang nạp sau một lần nhảy trước. Mong đợi: scene mới sạch, `timeScale == 1`, `Blocked == false`, `SignInputService` không còn chờ owner cũ, Map/Content mỗi thứ nạp đúng một lần, toast "Cảnh N · …" hiện. Kiểm ở Play check Task 6 (các case đánh số 6.4).
2. **Preset trỏ tới ký hiệu bị tắt / không có:** STUCK tắt → PLEASE; glyph gõ sai → bỏ qua + cảnh báo, không ném. Shrine lưu sau khi nhảy → ghi `save.demo.json`, `save.json` giữ nguyên hash. Test `ToSaveData_UnusableSignUsesFallback`, `ToSaveData_UnknownSignSkippedWithWarning` (Task 3); hash ở Task 6.
3. **F7 sau preset S3:** 3 Rương Ôn ra HELLO, O, HELLO (không phải HELLO, YES, NO); goblin lang thang quay lại. Test `Chest_Review_AfterNewDay_WeakFirst` (Task 1); Play check Task 6.
4. **Ctrl+số trong Editor:** Unity có thể nuốt Ctrl+1…9 (phím tắt mở cửa sổ) khi Game view đang focus; phím số 1/2/3 còn chọn đáp án popup. Mong đợi: bản build nhảy được bằng phím; trong Editor luôn có nút "Cảnh 1…9" ở Inspector của `DemoDirector`. Kiểm ở Task 6 và Task 7.
5. **Chuỗi preset hỏng / vị trí xấu:** `Base` vòng (A→B→A) hay thiếu; vị trí đặt Pim lên vách hoặc sai tầng (đứng kẹt). Mong đợi: chuỗi dừng ở vòng + cảnh báo; Pim đi được ngay sau khi nhảy. Test `Chain_Cycle_StopsAndReports` (Task 3); tầng đo bằng `ElevationManager.TopLevel` (Task 5); `DemoPresetsUnityTests.Positions_InsideARegion` (Task 5); đi thử từng cảnh ở Task 6.

---

## Cấu trúc file

```
Assets/_GAME/Game/
  GameStart.cs                               (mới) tuỳ chọn khởi động một lần
  Game.cs                                    (sửa) Next/Restart, TutorialIds, Player, DataDirectory; bỏ F2/F5/F6
  Review/SignPick.cs, SignQueue.cs           (sửa) override theo spotId, nhãn theo luật, Rương Ôn yếu-trước
  World/MonsterSpot.cs, ChestSpot.cs         (sửa) truyền EventId
  Editor/GameSceneBuilder.cs                 (sửa) sự kiện SceneBuilt, help F1 bỏ dòng dự phòng, debug panel không gán cho Game
  Tests/Editor/SignQueueTests.cs             (sửa)
Assets/_GAME/DemoTools/
  SignQuest.Game.DemoTools.asmdef            (mới)
  PresetData.cs, PresetSave.cs, SavePreset.cs, DemoQueueOverride.cs, FpsMeter.cs, DemoDirector.cs   (mới)
  Editor/SignQuest.Game.DemoTools.Editor.asmdef, DemoSceneSetup.cs, DemoDirectorEditor.cs, DemoPresetTable.cs, DemoBuild.cs   (mới)
  Presets/C1_S0 … C9_So.asset                (tạo bằng menu)
  Tests/Editor/SignQuest.Game.DemoTools.Tests.Editor.asmdef, PresetSaveTests.cs, DemoQueueOverrideTests.cs, FpsMeterTests.cs, DemoPresetsUnityTests.cs   (mới)
Assets/_GAME/Scenes/Game.unity               (dựng lại bằng Build Game Scene)
Docs/SignQuest — Kịch bản demo trước hội đồng.md   (sửa)
Tools~/EditModeTests/game-test.sh            (sửa local, không commit)
```

DemoTools nằm ngoài `Assets/_GAME/Game/` vì `game-test.sh` gom mọi `.cs` dưới `Game/` (trừ Editor/Tests) vào `SignQuest.Game`.

---

### Task 1: `SignQueue` — ép theo điểm, nhãn theo luật, Rương Ôn yếu-trước

**Files:**
- Modify: `Game/Review/SignPick.cs`, `Game/Review/SignQueue.cs`, `Game/World/MonsterSpot.cs`, `Game/World/ChestSpot.cs`
- Test: `Game/Tests/Editor/SignQueueTests.cs`

**Interfaces:**
- Produces:
  - `interface ISignQueueOverride { bool TryNext(PickContext context, string spotId, out string glyph); }` (`spotId` = `EventId` của điểm hỏi, có thể null).
  - `SignPick SignQueue.PickEncounterSign(SignKind kind, IReadOnlyList<string> newPool, string spotId = null)`
  - `SignPick SignQueue.PickChestSign(ChestMode mode, int rank = 0, string spotId = null)` — override hỏi cho cả hai mode, truyền `spotId`; Review: ứng viên = yếu (nếu có) → đến hạn (nếu có) → cả Sổ, sắp theo `LearnedOrder`, phần tử `rank` quay vòng; nhãn: yếu → `Mastery.WhyReview`, chỉ đến hạn → `DueReason`.
  - Ký hiệu bị ép: bỏ qua nếu không usable; `SignPick(glyph, ReasonFor(glyph), isNew: !Contains(glyph))`.
  - `MonsterSpot.NextSign` gọi `PickEncounterSign(signKind, newPool, EventId)`; `ChestSpot.Pick` truyền `EventId` cho Letter, Review và nhánh fallback của Fixed.

- [ ] **Step 1: Test** — sửa `Scripted` theo chữ ký mới (bỏ qua `spotId`); thêm một override kiểu từ điển trong file test. Test mới:

```csharp
[Test] public void Encounter_OverrideOnlyForItsSpot()      // {defeat:goblin-1 → O}; B learned
// PickEncounterSign(Letter, NoPool, "defeat:goblin-1").Glyph == "O", IsNew == true
// PickEncounterSign(Letter, NoPool, "defeat:goblin-2").Glyph == "B"
[Test] public void Encounter_OverrideIsSticky()            // hai lần cùng spot → "O", "O"
[Test] public void Forced_ReasonFollowsRules()             // B learned, 1 lần đúng ở Day 0, rồi NewDay(); ép B
// Reason == SignQueue.DueReason, IsNew == false
[Test] public void Chest_Override_OnlyItsSpot()            // {open:ruong-chu → L}; HELLO, O yếu
// PickChestSign(Letter, 0, "open:ruong-chu").Glyph == "L"
// PickChestSign(Review, 1, "open:ruong-on-2").Glyph == "O"   (không bị ép, giữ hạng)
[Test] public void Chest_Review_AfterNewDay_WeakFirst()    // học HELLO, YES, NO, O theo thứ tự; HELLO 1/3, O 1/3 (nhầm C), YES, NO 3/3; NewDay()
// rank 0, 1, 2 → "HELLO", "O", "HELLO"
[Test] public void Chest_Review_NoWeak_UsesDue()           // mọi ký hiệu 3/3, YES thử ở Day 0, HELLO thử ở Day 1, Day = 1
// rank 0 → "YES", Reason == SignQueue.DueReason
```

- [ ] **Step 2:** `sh "Tools~/EditModeTests/game-test.sh"` → COMPILE lỗi/FAIL ở các test mới.
- [ ] **Step 3:** Implement theo Interfaces.
- [ ] **Step 4:** Chạy lại → Game PASS hết (140 cũ + 6 mới).
- [ ] **Step 5:** Liệt kê file đã đổi.

---

### Task 2: Móc khởi động của `Game` + builder

**Files:**
- Create: `Game/GameStart.cs`
- Modify: `Game/Game.cs`, `Game/Editor/GameSceneBuilder.cs`

**Interfaces:**
- Produces:
  - `public sealed class GameStart { SaveData Progress; string SaveFile; bool HasPosition; Vector3 Position; int Level; ISignQueueOverride QueueOverride; string Label; }` — `Progress` null = đọc file save; `SaveFile` null = file của phiên hiện tại (mặc định `save.json`); `Level` = tầng `ElevationManager` cho `PlayerWarp`.
  - `Game`: `public const string DefaultSaveFile = "save.json"`; `public static GameStart Next` (đặt về null khi `Start` đọc, và ở `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` vì project tắt domain reload); `public static string DataDirectory` (= `persistentDataPath/SignQuest`); `public static readonly string[] TutorialIds = { "intro", "lesson" }` (CoachIntro/CoachLesson dùng hằng này); `public Transform Player`; `public string SaveFile` (tên file đang dùng); `public string StartLabel` (`Label` của lần khởi động này, có thể null); `public void Restart(GameStart start)` — `start.SaveFile ??= SaveFile`, `Next = start`, nạp lại scene như `NewGame` hiện nay; `NewGame()` = `_save.Delete()` + `Restart(new GameStart())`.
  - `Game.Start`: `start = Next ?? new GameStart(); Next = null`; save path = `DataDirectory/(start.SaveFile ?? DefaultSaveFile)`; `start.Progress != null` → `PlayerProgress.FromSave(start.Progress, signs)` thay cho `TryLoad`; `Queue = new SignQueue(progress, signs, start.QueueOverride)`; `DayClock.Login` vẫn chạy (preset có `LastLoginDate` trống → chỉ ghi ngày). `FindWorld`: sau `WakeAtShrine`, `start.HasPosition` → `PlayerWarp.To(_player, start.Position, start.Level)`.
  - `Game.Update`: bỏ F2, F5, F6 và hàm `Force`; bỏ field `debugPanel`. F1 giữ.
  - `GameSceneBuilder`: `public sealed class GameSceneParts { GameObject Root; Game Game; Transform HudCanvas; Transform ToastCanvas; GameObject Help; GameObject DebugPanel; }` và `public static event Action<GameSceneParts> SceneBuilt` — phát ngay trước `SaveScene`. `BuildDebugPanel` vẫn dựng panel (tắt sẵn), không gán cho `Game`. Help F1 bỏ dòng "Dự phòng: F5… F6… F2…", thêm dòng `"Esc · đóng popup     1 / 2 / 3 · chọn câu trả lời bằng phím"` giữ nguyên.

- [ ] **Step 1:** Implement theo Interfaces.
- [ ] **Step 2:** `game-test.sh` → COMPILE OK, Game PASS hết. `grep -rn "DemoTools" Assets/_GAME/Game --include=*.cs` → không có dòng nào ngoài `Game/Editor/`; `SignQuest.Game.asmdef` không đổi.
- [ ] **Step 3:** Unity: `refresh_unity` + `read_console` không lỗi biên dịch. (Dựng lại `Game.unity` ở Task 4.)
- [ ] **Step 4:** Liệt kê file đã đổi.

---

### Task 3: DemoTools thuần — preset, override, đo fps

**Files:**
- Create: `DemoTools/SignQuest.Game.DemoTools.asmdef` (references `SignQuest.Game`, `SignQuest.UI`, `SignQuest.Gameplay`, `ASL.Runtime`, `UnityEngine.UI`, `Unity.TextMeshPro`, `Unity.InputSystem`; `autoReferenced: false`), `PresetData.cs`, `PresetSave.cs`, `SavePreset.cs`, `DemoQueueOverride.cs`, `FpsMeter.cs`
- Create: `DemoTools/Tests/Editor/SignQuest.Game.DemoTools.Tests.Editor.asmdef` (như `SignQuest.Game.Tests.Editor.asmdef`, thêm `SignQuest.Game.DemoTools`, `SignQuest.Game.DemoTools.Editor`), `PresetSaveTests.cs`, `DemoQueueOverrideTests.cs`, `FpsMeterTests.cs`
- Modify (local): `Tools~/EditModeTests/game-test.sh` — biên dịch `SignQuest.Game.DemoTools` (`find "$P/Assets/_GAME/DemoTools" -name "*.cs" -not -path "*/Editor/*" -not -path "*/Tests/*"`, refs `$GR`), `SignQuest.Game.DemoTools.Editor` (sau Task 4/5 có file; refs `$GR $ED` + Game.Editor, UI.Editor, TestScenes, Demo, ASL.Editor), `SignQuest.Game.DemoTools.Tests.Editor`, chạy nó bằng Runner như Game (`== SignQuest.Game.DemoTools.Tests.Editor`), mã thoát tính cả nó.

**Interfaces:**
- Produces:
  - `[Serializable] class PresetSign { string Glyph; string Fallback; string Recent; int OlderCorrect; int OlderWrong; string ConfusedWith; int LastScore = 85; int LastDay; string LearnedAt; }` — `Recent`: ký tự cũ → mới, `o` = Ok, `x` = Wrong, `?` = Uncertain (tối đa 10, cắt bớt phần cũ nếu dài hơn).
  - `[Serializable] class PresetData { string Title; int Level = 1; int Exp; int Coins; int Day; string QuestId; int QuestStep; string RespawnId; bool SkipTutorials = true; List<string> Flags; List<PresetSign> Signs; bool HasPosition; Vector3 Position; int ElevationLevel; }`
  - `static class PresetSave`:
    - `List<T> Chain<T>(T start, Func<T, T> parentOf, out bool cyclic, int maxDepth = 8) where T : class` — cũ nhất trước; gặp lại phần tử hoặc vượt `maxDepth` → dừng, `cyclic = true`.
    - `PresetData Merge(IReadOnlyList<PresetData> chainOldestFirst)` — số đơn (Title…ElevationLevel) lấy của phần tử cuối; `Flags` hợp (không phân biệt hoa thường, giữ thứ tự gặp); `Signs` theo thứ tự gặp, cùng glyph (không phân biệt hoa thường) thì bản sau thay bản trước tại chỗ cũ.
    - `SaveData ToSaveData(PresetData d, SignCatalog catalog, List<string> warnings)` — `ExpMax = 100 + 50 * (Level - 1)`, `Hp = HpMax = 100`, `LastLoginDate = null`, `CoachSeen = SkipTutorials ? Game.TutorialIds : rỗng`; mỗi ký hiệu: `catalog.Resolve(Glyph, Fallback)`, null → `warnings.Add("[Demo] … không dùng được")` và bỏ; `Learned = true`, `LearnedOrder` = thứ tự trong danh sách (1-based, chỉ tính ký hiệu giữ lại), `LearnedAt ?? "Nạp sẵn (demo)"`, `Attempts = Recent.Length + OlderCorrect + OlderWrong`, `Correct = số 'o' + OlderCorrect`, `LastAttemptDay = Attempts > 0 ? LastDay : -1`, `LastScore = Attempts > 0 ? LastScore : -1`, `ConfusedWith` khác rỗng → khoá đó với số = số 'x' + `OlderWrong`.
  - `[CreateAssetMenu("SignQuest/Demo Save Preset")] SavePreset : ScriptableObject { SavePreset Base; PresetData Data; }` + `PresetData Flatten(List<string> warnings)` (= `Chain` qua `Base` → `Merge`; vòng → warning `"[Demo] Preset {name}: Base vòng, dừng ở …"`).
  - `[Serializable] class ForcedSign { string SpotId; string Glyph; }`; `sealed class DemoQueueOverride : ISignQueueOverride` — ctor `(IEnumerable<ForcedSign>)`; trả glyph của mục đầu tiên có `SpotId` trùng (OrdinalIgnoreCase) và `Glyph` khác rỗng; không bao giờ tiêu thụ.
  - `sealed class FpsMeter` — ctor `(float windowSeconds = 10f)`; `bool Add(float unscaledDeltaTime)` trả true khi vừa đủ một cửa sổ (rồi bắt đầu cửa sổ mới); `float Average` (số khung / thời gian của cửa sổ vừa xong), `float Min` (1 / khung chậm nhất của cửa sổ đó); `dt <= 0` bị bỏ qua.

- [ ] **Step 1: Test:**

```csharp
// PresetSaveTests
Merge_OwnSignReplacesBaseKeepsOrder   // base [HELLO "ooo", YES "ooo"], own [hello "oox", NO "ooo"] → HELLO, YES, NO; HELLO.Recent "oox"
Merge_FlagsUnion_ScalarsFromLast      // base Level 1, flags {a}; own Level 3, flags {A, b} → Level 3, flags {a, b}
Chain_FollowsParentsOldestFirst       // c→b→a → [a, b, c], cyclic false
Chain_Cycle_StopsAndReports           // a→b→a → 2 phần tử, cyclic true
ToSaveData_StatsFromRecent            // "oooxxo", OlderCorrect 2, OlderWrong 1, ConfusedWith "C" →
                                      // Attempts 9, Correct 6, Recent [2,2,2,3,3,2] (Ok=2, Wrong=3), ConfusionKeys ["C"], Counts [3], LearnedOrder 1
ToSaveData_ExpMaxFollowsLevel         // Level 3 → ExpMax 200, Hp 100, HpMax 100
ToSaveData_UnusableSignUsesFallback   // STUCK tắt, Fallback PLEASE → có PLEASE, không có STUCK, không warning
ToSaveData_UnknownSignSkippedWithWarning  // "HELO" → không có trong Signs, warnings.Count == 1, ký hiệu sau có LearnedOrder liền mạch
ToSaveData_NoAttempts_NeverTried      // Recent "" → LastAttemptDay -1, LastScore -1
ToSaveData_SkipTutorials_MarksTutorialIds // CoachSeen == Game.TutorialIds; SkipTutorials false → rỗng
ToSaveData_LoadsIntoPlayerProgress    // FromSave(...) → Contains("HELLO"), Weakest()[0].Glyph == "HELLO" (HELLO "oooxxo", YES "oooo"), Day, QuestId, Flags giữ nguyên
// DemoQueueOverrideTests
SameSpot_SameGlyphEveryTime, OtherSpot_NoForce, SpotIdIgnoresCase, EmptyGlyph_NoForce
// FpsMeterTests
NoReportBeforeWindow                  // 10 khung 0.05 s, cửa sổ 1 s → false hết
Window_At20fps_Average20              // 20 khung 0.05 s → lần thứ 20 trả true, Average ≈ 20 (±0.01)
Min_IsSlowestFrame                    // 19 × 0.05 + 1 × 0.25 (cửa sổ 1.2 s) → Min ≈ 4
```

- [ ] **Step 2:** `game-test.sh` → FAIL (chưa có type).
- [ ] **Step 3:** Implement theo Interfaces.
- [ ] **Step 4:** Chạy lại → Game PASS, DemoTools PASS hết.
- [ ] **Step 5:** Liệt kê file đã đổi (ghi rõ `game-test.sh` là local).

---

### Task 4: `DemoDirector` trong `Game.unity` + bảng phím + nút Inspector + build demo

**Files:**
- Create: `DemoTools/DemoDirector.cs`, `DemoTools/Editor/SignQuest.Game.DemoTools.Editor.asmdef` (Editor only; references DemoTools, Game, Game.Editor, UI, UI.Editor, Gameplay, ASL.Runtime, UnityEngine.UI, Unity.TextMeshPro, Unity.InputSystem), `DemoTools/Editor/DemoSceneSetup.cs`, `DemoDirectorEditor.cs`, `DemoBuild.cs`

**Interfaces:**
- Consumes: Task 2 (`Game.Next`, `Restart`, `NewDay`, `Flows.TryForce`, `Context`, `Player`, `DataDirectory`, `StartLabel`, `GameSceneBuilder.SceneBuilt`), Task 3 (`SavePreset`, `PresetSave`, `DemoQueueOverride`, `FpsMeter`).
- Produces:
  - `DemoDirector : MonoBehaviour` — fields `Game game; SavePreset[] scenes = new SavePreset[9]; List<ForcedSign> forcedSigns` (mặc định `defeat:goblin-1 → B`, `defeat:goblin-2 → O`, `open:ruong-chu → L`); `string presetSaveFile = "save.demo.json"; GameObject keysPanel; GameObject debugPanel; TMP_Text status; float fpsLogSeconds = 10f`.
  - `OnEnable`: `#if !UNITY_EDITOR && !SIGNQUEST_DEMO` → `enabled = false; return;`. Rồi `Game.Next ??= new GameStart(); Game.Next.QueueOverride = new DemoQueueOverride(forcedSigns)`. (OnEnable của scene mới chạy trước mọi `Start`, nên `Game.Start` thấy override; giữ `SaveFile`/`Progress` mà lần nhảy trước đặt.)
  - `Start`: `game.StartLabel` khác null → toast nó (sau 1 s, khi HUD đã lên). `keysPanel`/`debugPanel` tắt sẵn.
  - `Update` (Input System `Keyboard.current`): Ctrl (trái/phải) + `digit1…9` → `JumpToScene(n)`; F5/F6 → `ForceAttempt(true/false)`; F7 → `NewDay()`; F8 → `OpenLogFolder()`; F1 → bật/tắt `keysPanel`; F2 → bật/tắt `debugPanel`. Mỗi 0,5 s khi `debugPanel` bật: `status.text = "Pim ({x:0.0}, {y:0.0}) · tầng {L}\nfps game {avg:0} (min {min:0}) · camera {Live.Fps}"` (tầng: `CurrentLevel` của component tên `ElevationManager`, qua reflection như `PlayerWarp`). `FpsMeter.Add(unscaledDeltaTime)` true → `Debug.Log("[Demo] fps game {avg:0.0} (min {min:0.0}) · camera {Live.Fps} · mode {Live.Mode}")`.
  - `public void JumpToScene(int scene)` — 1…9; preset null → toast `"Chưa có preset cho cảnh {n}"`; else `Flatten` + `ToSaveData` (warning → `Debug.LogWarning`), `game.Restart(new GameStart { Progress, HasPosition, Position, Level = ElevationLevel, SaveFile = presetSaveFile, Label = $"Cảnh {n} · {Title}" })`.
  - `public void ForceAttempt(bool correct)` — `game.Flows.TryForce(correct)`; false → toast `"Không có popup nào đang chờ ký"`; true → `Debug.Log("[Demo] Keyboard attempt (F5/F6): right|wrong")`.
  - `public void NewDay()` → `game.NewDay()`; `public void OpenLogFolder()` → `Application.OpenURL(new Uri(Game.DataDirectory).AbsoluteUri)`.
  - `DemoSceneSetup` (`[InitializeOnLoad]`, đăng ký `GameSceneBuilder.SceneBuilt`): tạo GameObject `DemoDirector` trong scene, gán `game`, `scenes` (nạp `Assets/_GAME/DemoTools/Presets/C{n}_*.asset`, thiếu thì để trống + `Debug.LogWarning`), `debugPanel = parts.DebugPanel`, thêm `status` (TMP con của debug panel, đặt dưới text cũ; nới panel cao thêm 40 px), dựng `DemoKeys` panel trên `HudCanvas` (cùng kiểu panel help, 600 × 84, ngay dưới help) với text:
    `"<b>DEMO</b>  (F1 ẩn/hiện)\nCtrl+1…9 · nhảy tới cảnh 1–9     F5 · ép ký ĐÚNG     F6 · ép ký SAI\nF7 · login mới (sang ngày)     F8 · mở thư mục log     F2 · bảng debug"`.
  - `DemoDirectorEditor` (`[CustomEditor(typeof(DemoDirector))]`): Inspector mặc định + khi Play: 9 nút "Cảnh N · {Title}", nút "F7 Ngày mới", "F8 Thư mục log", "F5 Ép đúng", "F6 Ép sai".
  - `DemoBuild`: menu `Tools/SignQuest/Demo/Build Demo Player (Windows)` → `BuildPipeline.BuildPlayer` với scenes `Game.unity`, `Map.unity`, `Chapter01_Content.unity`, `StandaloneWindows64`, `extraScriptingDefines = { "SIGNQUEST_DEMO" }`, output `<thư mục cha của project>/Builds/SignQuestDemo/Tiny_Swords_ASL.exe`; log kết quả + kích thước; không đụng `EditorBuildSettings`.

- [ ] **Step 1:** Implement; `game-test.sh` (đã có dòng DemoTools.Editor từ Task 3) → COMPILE OK, PASS.
- [ ] **Step 2:** Unity: `refresh_unity` + `read_console` không lỗi; chạy `Tools/SignQuest/Build Game Scene` → Hierarchy có `DemoDirector` với `game`, `debugPanel`, `status`, `keysPanel` đã gán (đọc bằng `execute_code` qua reflection); `scenes` còn trống (Task 5) — console có 9 cảnh báo thiếu preset.
- [ ] **Step 3:** Liệt kê file đã đổi (kèm `Scenes/Game.unity`).

---

### Task 5: Nội dung preset C1–C9 + đo tầng

**Files:**
- Create: `DemoTools/Editor/DemoPresetTable.cs` (dữ liệu + menu `Tools/SignQuest/Demo/Build Presets`: tạo asset còn thiếu, giữ asset đã chỉnh tay, rồi gán vào `DemoDirector` của `Game.unity` nếu scene đang mở), `DemoTools/Tests/Editor/DemoPresetsUnityTests.cs` (`[Category("NeedsUnity")]`)
- Create (bằng menu): `DemoTools/Presets/C1_S0.asset` … `C9_So.asset`

**Interfaces:**
- Consumes: `PresetData`/`PresetSign`/`SavePreset` (Task 3), `Chapter01Layout` (Game.Editor).
- Produces: 9 asset, `Base` nối như bảng; `DemoSceneSetup` nạp theo tên file.

Ký hiệu viết `GLYPH "recent"` (mặc định `LastDay` = 0, `LastScore` 85); `+` = thêm vào preset Base. Vị trí = điểm của `Chapter01Layout` + độ lệch; tầng ghi "đo" thì đo ở Step 1.

| File · Title | Base | Lv · EXP · coin · Day | Quest | Ký hiệu (+) | Cờ (+) | Pim |
|---|---|---|---|---|---|---|
| C1_S0 · "S0 · Đầu M01" | — | 1 · 0 · 0 · 0 | M01/0 | — | — | không đặt (chỗ map để); `SkipTutorials = false` |
| C2_M02 · "Sau M01" | C1 | 1 · 40 · 10 · 0 | M02/0 | HELLO "oooo", YES "oooo" (LearnedAt "Bà Vú") | `met:talk:ba-vu`, `visited:lang-khoi-dau` | Villager1 + (−1.2, 0), tầng 0 |
| C3_M03 · "Sau M02 · HELLO vừa sai" | C2 | 1 · 70 · 15 · 0 | M03/0 | HELLO "oooxxo" (4/6, yếu); NO "oooo" (LearnedAt "Người bán hàng") | `met:talk:dan-lang-1`, `met:talk:dan-lang-2` | TrainingChest + (1.2, 0), tầng 0 |
| C4_S1 · "S1 · Sau M03" | C3 | 2 · 20 · 35 · 0 | M04/0 | HELLO "oooxxoxo" (5/8, yếu); OPEN "oooo", THANK-YOU "oooo" (LearnedAt "Rương Tập Sự") | `done:open:ruong-tap-su` | Guard + (0, −1.5), tầng đo |
| C5_S2 · "S2 · Sau M05" | C4 | 2 · 120 · 60 · 1 | M06/0 | B, C, L, I "oooo" (LearnedAt "Học Viện"); F, H, P, A, E, T, N "ooooo" (LearnedAt mặc định) | `done:open:cong-lau-dai`, `met:talk:le-chon-ke-vi`, `met:talk:phap-su-lam`, `visited:lau-dai` | ShrineRespawn, tầng 0 |
| C6_M07 · "Đã lưu ở Đền" | C5 | 2 · 130 · 60 · 1 | M07/0 | — | — ; `RespawnId = save:den-ghi-nho` | NannyBesieged + (1.2, 0), tầng đo |
| C7_S3 · "S3 · Trước D1, thiếu 1 Lv" | C6 | 3 · 40 · 95 · 2 | M08/0 | STUCK→PLEASE "oooo" `LastDay 1` (LearnedAt "Bà Vú"); B "oooooo" `LastDay 1`; O "oooxxo" nhầm C `LastDay 1` (LearnedAt "Goblin", yếu 4/6); L "oooooooo" `LastDay 1` (chữ chắc nhất) | `met:talk:ba-vu-bi-vay`, `done:defeat:goblin-1`, `done:defeat:goblin-2`, `visited:bia-lang`, `done:open:ruong-on-1:day2`, `done:open:ruong-on-2:day2`, `done:open:ruong-on-3:day2`; `RespawnId = save:den-ghi-nho` | LetterChest + (1.2, 0), tầng 0 |
| C8_D1 · "Trước cửa hầm D1" | C7 | 3 · 40 · 105 · 2 | M08/0 | — | `done:open:ruong-chu` | DungeonDoor + (1.2, 0), tầng 0 |
| C9_So · "Sau Ấn Đất · mở Sổ" | C8 | 4 · 140 · 205 · 2 | M08/4 | F "oooooo", A "oooooo", T "ooooxo" `LastDay 2`; O "oxoooxoooo" + `OlderCorrect 3`, nhầm C `LastDay 2` | `done:enter:d1`, `done:open:cua-rune`, `done:open:phong-cap-at`, `done:seal:an-dat`, `visited:ham-d1` | DungeonArrival, tầng 2 (`DungeonArrivalLevel`) |

Kiểm nhanh bảng: ở C7 sau F7 (Day 3) ký hiệu yếu = HELLO (5/8), O (4/6) → Rương Ôn HELLO, O, HELLO; ở C6 B có `LastDay 0` < Day 1 → goblin 1 ghi "ĐẾN HẠN"; C7 Lv 3 < 4 (hầm D1) → cảnh báo vàng.

- [ ] **Step 1: Đo tầng** cho các ô "tầng đo" (C4, C6) và kiểm lại tầng 0/2 của các ô khác: Play `Game.unity`, qua `execute_code` lấy `ElevationManager` (reflection: field private `ground` (Tilemap[]), method private `TopLevel(Vector3Int)`), `cell = ground[0].WorldToCell(pos)`; mỗi vị trí phải có `TopLevel ≥ 0` và không nằm trên ô vách (`cliff` của tầng cao hơn); ô xấu → dời 0,5 đơn vị tới ô tốt gần nhất. Ghi kết quả vào `DemoPresetTable`. Thoát Play.
- [ ] **Step 2: Test** `DemoPresetsUnityTests` (NeedsUnity): `AllNinePresetsExist_AndChainResolves` (Flatten không warning vòng), `Signs_AllResolveInCatalog` (`ToSaveData` với catalog thật không warning), `Positions_InsideARegion` (mỗi preset có vị trí nằm trong một Rect của `Chapter01Layout`: Village, Outskirts, Castle, Island, Dungeon).
- [ ] **Step 3:** Implement `DemoPresetTable`; Unity: `Tools/SignQuest/Demo/Build Presets`, rồi `Tools/SignQuest/Build Game Scene` (không còn cảnh báo thiếu preset); `run_tests` EditMode → PASS hết (427 + test mới).
- [ ] **Step 4:** Liệt kê file đã đổi (kèm 9 asset + `Game.unity`).

---

### Task 6: Play check trong Editor

Sao lưu `save.json` trước, ghi hash. Mỗi lần nhảy: đọc `Time.timeScale`, `GameplayInput.Blocked`, số scene đang nạp (`SceneManager.sceneCount` = 3, mỗi tên một lần), quest hiện tại, vị trí Pim (bằng `execute_code`).

- [ ] **6.1 Nhảy cảnh:** lần lượt `JumpToScene(1…9)` (gọi qua `execute_code` hoặc nút Inspector); thử phím Ctrl+1 với Game view focus — ghi lại Unity có nuốt phím hay không. Mỗi cảnh: toast "Cảnh N · …", quest + bước đúng bảng Task 5, mũi tên chỉ việc tiếp theo, Pim đi được 4 hướng (đặt `Rigidbody2D` velocity vài khung qua `execute_code`, vị trí đổi), Sổ đúng số ký hiệu, coach intro chỉ hiện ở cảnh 1.
- [ ] **6.2 Override + luật:** C6 → Bà Vú bị vây (PLEASE) → goblin 1: mọi đòn B, nhãn "ĐẾN HẠN" ở đòn đầu (F5 ×2–3) → goblin 2: O dạy tại trận, các đòn sau đều O; F6 một lần = đòn tịt. C7 → Rương Chữ ra L; 3 Rương Ôn đang xám ("đã mở hôm nay") → F7 → toast ngày mới, Rương Ôn ra HELLO, O, HELLO.
- [ ] **6.3 Phím:** F1 hiện cả hai bảng; F2 hiện debug + dòng Pim/tầng/fps; F5/F6 khi không có popup → toast "Không có popup nào đang chờ ký"; F8 mở thư mục `SignQuest` (Explorer); console có dòng `[Demo] fps …` mỗi 10 s.
- [ ] **6.4 Nhảy giữa chừng (Review Focus 1):** Ctrl+N khi (a) popup hội thoại chờ ký, (b) giữa trận goblin (timeScale chậm), (c) bài học đang mở, (d) 0,2 s sau một lần nhảy khác. Sau mỗi lần: kiểm các giá trị ở đầu task; `SignInputService` không còn `Owner` cũ (đọc qua reflection).
- [ ] **6.5 Save (Review Focus 2):** C5 → Đền: C → YES → file `save.demo.json` có mặt, `save.json` hash không đổi. Thoát Play, Play lại thường → đọc `save.json` (quest của người dùng).
- [ ] **6.6:** Lỗi tìm được → sửa (lỗi phần thuần có test trước), chạy lại `game-test.sh` + Unity Test Runner. Trả `save.json`, xoá `save.demo.json` thử nghiệm (giữ bản sao trong scratchpad).
- [ ] **6.7:** Liệt kê file đã đổi.

---

### Task 7: Bản build demo + đo fps

- [ ] **Step 1:** Đảm bảo `ASLServer~/dist/asl_server/asl_server.exe` có (hook build tự chép vào StreamingAssets; thiếu thì dừng, báo người dùng chạy `build.ps1`). Chạy `Tools/SignQuest/Demo/Build Demo Player (Windows)` (qua MCP `execute_menu_item`; nếu MCP hết giờ thì chờ file exe xuất hiện). Ghi thời gian build, dung lượng.
- [ ] **Step 2:** Sao lưu `save.json`. Chạy `Tiny_Swords_ASL.exe -screen-fullscreen 0 -logFile <scratchpad>/player.log` (Bash, nền); chờ `ASL_SERVER_READY`/HUD (≤ 3 phút), để chạy 2 phút ở làng (không popup), rồi 2 phút trong một popup chữ cái và một popup từ (mở bằng Ctrl+3 → Rương Tập Sự / Ctrl+2 → dân làng — nếu nhảy được bằng phím, đây cũng là kiểm Review Focus 4 trên bản build). Đóng exe và `asl_server.exe`. Trả `save.json`.
- [ ] **Step 3:** Đọc các dòng `[Demo] fps …` trong `player.log`: bảng trung bình/min game fps và camera fps theo 3 trạng thái (khám phá, chữ cái, từ). So với mốc kịch bản "pipeline ≥ 20 fps". Không có người ký trước camera nên số đo là cận trên; ghi chú để người dùng đo lại khi ký thật (đọc bảng F2 hoặc `player.log`).
- [ ] **Step 4:** Báo kết quả cho người dùng (bảng số); không sửa gì về hiệu năng trong kế hoạch này.

---

### Task 8: Cập nhật tài liệu kịch bản

**Files:**
- Modify: `Docs/SignQuest — Kịch bản demo trước hội đồng.md`

Sửa cho khớp game, giữ giọng và bố cục tài liệu, không viết lại cốt truyện:
- [ ] **Step 1: Toạ độ** theo `Chapter01Layout`: cảnh 0 Pim thức dậy cạnh Bà Vú (22.8, −7.4); cảnh 3 Rương Tập Sự (17.6, −9.9), Trạm (23.5, 2.6); cảnh 4 lính gác ở cổng lâu đài (18.5, 4.5) thay "Lên stairs (29–30, 25)"; cảnh 5 Đền (25.5, −4.5); cảnh 6 Bà Vú bị vây (5.5, −5.5), goblin (3.5, −7.5) và (1.5, −10.5) ở Bìa Làng; cảnh 7 Rương Chữ (13.5, −4.5), Rương Ôn (12.5–16.5, −11.5); cảnh 8 cửa hầm (10.5, −14.5) ở rìa tây nam làng, **Hầm D1 là đảo đông nam (≈ 40…66, −52…−28), chỉ vào bằng cửa hầm dịch chuyển**, có cổng về làng.
- [ ] **Step 2: Tên hàm, phím:** `pickEncounterSign` → `SignQueue.PickEncounterSign`; cảnh 6 "bấm F" → "bấm E"; bảng phím: Ctrl+1…9 nhảy cảnh (kèm bảng cảnh → preset C1…C9, S0–S3 đặt đúng chỗ), F5/F6 ép đúng/sai ("đi qua đúng handler của model: `GameFlows.TryForce` → popup đang chờ ký" thay "SignInput.expect"), F7 login mới, F8 thư mục log, F1 bảng phím, F2 debug; ghi chú Inspector `DemoDirector` có nút nhảy cảnh khi chạy trong Editor; seed hàng đợi = `DemoDirector.forcedSigns` (goblin 1 → B, goblin 2 → O, Rương Chữ → L).
- [ ] **Step 3: Bảng Save state:** S0 = Ctrl+1; S1 = Ctrl+4 (5 từ lõi, HELLO yếu, Trạm đã mở); S2 = Ctrl+5 (sau M05: + B, C, L, I; F, H, P, A, E, T, N nạp sẵn; thiếu O; đứng ở Đền); S3 = Ctrl+7 (Lv 3 so với Lv 4 của D1, HELLO và O yếu, Rương Ôn đã mở hôm nay — F7 để hồi). Ghi: preset ghi vào `save.demo.json`, không đụng save thật.
- [ ] **Step 4: STUCK → PLEASE (tạm thời):** bảng từ lõi, thứ tự học (#6), cảnh 6 và cảnh 8 ghi "xin giúp — PLEASE (tạm thay STUCK: model chưa bắt được động tác nhỏ của STUCK; bật lại khi sửa bộ cắt đoạn)"; lời thoại trung tính "ký xin giúp".
- [ ] **Step 5: Phòng A/T 2 dòng (cảnh 8):** dòng 1 là bia đá — ký xin giúp (PLEASE) để hiện gợi ý mức 3 mẹo A/T, hoặc OPEN để vào; dòng 2 hai cửa T và A — chọn T thì cửa đứng im, chọn A thì mở. Ghi lý do: máy nhận diện nghe một loại (từ / chữ) mỗi lúc.
- [ ] **Step 6: Lệch khác với game hiện tại:** cảnh 3 Góc Tranh chưa có trong bản demo (P2) — bỏ đoạn đó khỏi diễn biến, giữ trong bảng như "tuỳ chọn, chưa làm"; cảnh 5 lời dẫn "Đền lưu tiến trình; lần sau Pim xuất hiện ở Đền đã lưu" (lệch 5 của kế hoạch 2); cảnh 1–8 ký hiệu mở rộng không có trong nội dung mặc định (lệch 3 của kế hoạch 2). Checklist "Máy và phòng": ghi số fps đo ở Task 7 kèm ngày đo.
- [ ] **Step 7:** Đọc lại toàn file, đối chiếu từng tên/phím/toạ độ với code (`grep` các eventId, phím trong `DemoDirector`); liệt kê file đã đổi.

---

### Task 9: Review cuối

- [ ] **Step 1:** `game-test.sh` + Unity Test Runner EditMode → PASS hết; `Validate Content` → 0 lỗi.
- [ ] **Step 2:** Một reviewer mới (model mạnh nhất, không đọc kết luận của người làm) đọc toàn bộ diff của kế hoạch 3 theo spec §8, §11 + kế hoạch này; sửa các lỗi được xác nhận (có test nếu thuộc phần thuần), chạy lại Step 1.
- [ ] **Step 3:** Liệt kê toàn bộ file đã đổi, chia nhóm: đề nghị commit (code, asset, scene, tài liệu) / chỉ local (`Tools~/EditModeTests/game-test.sh`). Nhắc người dùng: tổng duyệt trọn kịch bản bằng ký thật trên laptop demo (spec §13 tuần 3), rồi mới xoá Demo.

---

## Ngoài kế hoạch này

- Góc Tranh (P2), sửa lỗi sau tổng duyệt, tối ưu fps.
- Sửa `GameSegmenter` cho STUCK (người dùng chưa quyết), train lại model chữ cái F/W, T/A — khi xong: `STUCK.asset EnabledInGame = true`, preset tự dùng STUCK (fallback vẫn còn), sửa lại mục STUCK → PLEASE trong kịch bản.
- Xoá Demo sau tổng duyệt (danh sách việc ở cuối kế hoạch 2).
