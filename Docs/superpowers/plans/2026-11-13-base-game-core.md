# SignQuest base game — Kế hoạch 1: bộ khung + M01–M03 — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Dựng bộ khung game thật (`SignQuest.Game`) — danh mục ký hiệu dạng asset, tiến trình + save + log, `SignQueue`, quest, các flow popup, điểm tương tác — và chơi được M01–M03 cùng trận goblin + Trạm trong `Game.unity`, ngang `Demo.unity` hiện tại nhưng không còn code riêng cho từng cảnh.

**Architecture:** Assembly mới `SignQuest.Game` (tham chiếu UI, Gameplay, ASL) chia thư mục theo hệ thống. Phần thuần C# (catalog, progress, queue, quest, dialogue traversal) có EditMode test chạy ngoài Unity. Logic lượt ký đi từ `DemoGameController` sang các flow (`LessonFlow`, `DialogueFlow`, `EncounterFlow`, `PracticeFlow`, `BookFlow`); điểm tương tác chỉ cấu hình và gọi flow. Nội dung (quest, hội thoại, ký hiệu) là ScriptableObject; scene nội dung do builder Editor sinh.

**Tech Stack:** Unity 6000.3.7f1, C# 9, UGUI + TMP, Input System 1.18, NUnit EditMode, `JsonUtility`.

**Spec:** `Docs/superpowers/specs/2026-11-13-signquest-base-game-design.md` (đọc kèm). Kế hoạch này phủ §5–§8, §9.1, §9.2 (các loại điểm của M01–M03 + quái + trạm), §10 phần đầu, §12 cho phần đã làm. Kế hoạch 2 (vùng, cổng, Học Viện, Đền, hầm, M04–M08, validator, xoá Demo) và kế hoạch 3 (DemoTools) viết sau khi kế hoạch này xong.

## Global Constraints

- Không sửa `Assets/_GAME/Scenes/Map.unity`, `Assets/_GAME/Prefabs/Map/*`; map nạp additive như `DemoGameController.LoadMap()`.
- Không sửa `Assets/_GAME/Demo/*` và `Demo.unity` ngoài việc đọc; Demo phải còn chạy được tới hết kế hoạch 2.
- Không có `if (glyph == "...")` hay chuỗi ký hiệu cụ thể trong `Assets/_GAME/Game/` ngoài thư mục `Content/` (asset) và file seed của Editor (Task 3).
- Không dùng `UnityEngine.Random` / `System.Random` trong `SignQueue` và các flow.
- Mọi chuỗi hiện cho người chơi bằng tiếng Việt có dấu; LiberationSans không có ✓/✕ (dùng √).
- UI chạy main thread, dùng unscaled time (Sign Stance đặt `Time.timeScale = 0.25`).
- `SignScoreTiers`: Pass 60, Strong 75, Perfect 90 — dùng hằng có sẵn, không chép số.
- Ngưỡng ký hiệu ôn "đến hạn": 1 ngày chơi (`PlayerProgress.Day`, tăng khi "login mới").
- Commit chỉ các file của task; không đưa vào commit: `ProjectSettings/`, `Packages/`, `ASLServer~/`, `Assets/_GAME/ASLRecognition/` (đang có thay đổi hiệu năng chưa commit của người dùng), `Tools~/`, `Docs/ASL_HANDOFF.md`, file kịch bản demo.
- Commit message kết thúc bằng `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **Save cũ / hỏng:** `save.json` rỗng, sai JSON, hoặc trỏ tới ký hiệu đã bị tắt → game vào New Game (hoặc bỏ qua ký hiệu đó) và ghi warning, không ném lỗi. Test ở Task 4.
2. **Ký hiệu nội dung không dùng được:** lựa chọn hội thoại / khoá rương trỏ tới ký hiệu `EnabledInGame = false` hay không có trong model → dùng fallback; không có fallback → ẩn lựa chọn đó (hội thoại) hoặc dùng ký hiệu đã học chắc nhất (rương). Test ở Task 2 và Task 8.
3. **Sổ trống / ít ký hiệu:** `BuildStationPlan` với 0–1 ký hiệu, `PickEncounterSign` khi chưa học gì, `PickChestSign(Review)` khi chưa sai lần nào → kết quả xác định, không vòng vô hạn, không trùng lặp vô nghĩa. Test ở Task 6.
4. **Thoát giữa chừng:** Esc khi bài học mở trong trận / trong hội thoại → không kẹt `Time.timeScale`, không kẹt `GameplayInput.Blocked`, quest không nhảy bước. Kiểm ở Task 11 (Play check) — các flow phải trả callback `onCancel`.
5. **Event quest phát hai lần** (mở lại rương đã mở, nói chuyện lại với Bà Vú) → quest không nhảy quá bước, thưởng không nhân đôi. Test ở Task 7.

---

## Cấu trúc file

```
Assets/_GAME/Game/
  SignQuest.Game.asmdef                 refs: SignQuest.UI, SignQuest.Gameplay, ASL.Runtime, UnityEngine.UI, Unity.TextMeshPro, Unity.InputSystem
  AssemblyInfo.cs                       InternalsVisibleTo("SignQuest.Game.Tests.Editor")
  Signs/SignDefinition.cs, SignCatalog.cs, SignHints.cs
  Progress/SignStats.cs, PlayerProgress.cs, SaveData.cs, SaveService.cs, LearningLog.cs, Mastery.cs
  Review/SignQueue.cs, ISignQueueOverride.cs, SignPick.cs
  Quests/QuestDefinition.cs, QuestLog.cs, GameEvents.cs
  Dialogue/DialogueAsset.cs, DialogueRunner.cs
  Flows/GameContext.cs, LessonFlow.cs, DialogueFlow.cs, EncounterFlow.cs, EncounterRules.cs, PracticeFlow.cs, BookFlow.cs
  World/Interactable.cs, NpcSpot.cs, ChestSpot.cs, MonsterSpot.cs, StationSpot.cs, InteractionController.cs,
        QuestGuide.cs, CoachMarks.cs, WorldLabel.cs
  Game.cs
  Content/Signs/*.asset, Content/Quests/*.asset, Content/Dialogue/*.asset, SignCatalog.asset
  Editor/SignQuest.Game.Editor.asmdef   refs: SignQuest.Game + UI + UI.Editor + Gameplay + ASL.Runtime + SignQuest.Demo (chỉ cho seed, bỏ ở kế hoạch 2)
  Editor/SignLabels.cs, SignCatalogSync.cs, SignSeed.cs, GameSceneBuilder.cs, Chapter01ContentBuilder.cs
  Tests/Editor/SignQuest.Game.Tests.Editor.asmdef + *Tests.cs
Assets/_GAME/Scenes/Game.unity, Chapter01_Content.unity
Tools~/EditModeTests/game-test.sh
```

---

### Task 1: Assembly, thư mục, runner test

**Files:**
- Create: `Assets/_GAME/Game/SignQuest.Game.asmdef`, `Assets/_GAME/Game/AssemblyInfo.cs`, `Assets/_GAME/Game/Editor/SignQuest.Game.Editor.asmdef` (Editor only), `Assets/_GAME/Game/Tests/Editor/SignQuest.Game.Tests.Editor.asmdef` (Editor only, `UNITY_INCLUDE_TESTS`, refs nunit + Game + UI + Gameplay + ASL.Runtime), `Assets/_GAME/Game/Tests/Editor/SmokeTests.cs`
- Create: `Tools~/EditModeTests/game-test.sh` — chép `.superpowers/sdd/2026-10-28-recognizer-popups/ui-test.sh`, thêm biên dịch `SignQuest.Demo` (`$G/Demo`), `SignQuest.Game` (`$(find "$G/Game" -name "*.cs" -not -path "*/Editor/*" -not -path "*/Tests/*")`), `SignQuest.Game.Editor` (refs như UI.Editor + Demo + Game) và `SignQuest.Game.Tests.Editor` (refs Game + Game.Editor + UI + Gameplay + ASL.Runtime + nunit), chạy Runner trên DLL test Game. Đối số `$1` lọc tên test như bản gốc.

**Interfaces:**
- Produces: assembly `SignQuest.Game` (namespace `SignQuest.Game`), test assembly `SignQuest.Game.Tests.Editor`, lệnh `sh "Tools~/EditModeTests/game-test.sh"`.

- [ ] **Step 1:** Viết `SmokeTests.Assembly_Loads()` — `Assert.Pass()`.
- [ ] **Step 2:** Tạo asmdef + script; chạy `sh "Tools~/EditModeTests/game-test.sh"`. Expected: `COMPILE OK` và `1 passed`.
- [ ] **Step 3:** Commit `Assets/_GAME/Game` (không commit `Tools~`): `chore(game): add SignQuest.Game assemblies`.

---

### Task 2: `SignDefinition`, `SignCatalog`, gợi ý

**Files:**
- Create: `Game/Signs/SignDefinition.cs`, `Game/Signs/SignCatalog.cs`, `Game/Signs/SignHints.cs`
- Test: `Game/Tests/Editor/SignCatalogTests.cs`

**Interfaces:**
- Produces:
  - `enum SignTier { Core, Extension }`
  - `[Serializable] class Confusable { public string Glyph; public string Note; }`
  - `class SignDefinition : ScriptableObject` — public fields `Glyph`, `SignKind Kind`, `Meaning`, `Handshape`, `Location`, `Movement`, `string[] Hints` (độ dài 0 hoặc 3), `List<Confusable> Confusables`, `SignTier Tier`, `bool EnabledInGame = true`, `bool ModelSupported`, `string SeenAt`.
  - `SignLessonInfo SignDefinition.ToLesson(string firstReward = "+5 coin · +15 EXP")` — điền như `DemoSigns.Lesson`; `ConfusableGlyph/Note` lấy phần tử đầu của `Confusables`.
  - `static HintInfo SignHints.For(SignDefinition d, int level)` — kẹp level 1..3; dùng `Hints[level-1]` nếu có, không thì sinh như `DemoSigns.Hint` (mức 3: "Đừng nhầm với {G}: {Note}" với confusable đầu).
  - `class SignCatalog : ScriptableObject` — `List<SignDefinition> Signs`; `SignDefinition Find(string glyph)` (không phân biệt hoa thường, trim); `bool IsUsable(string glyph)` = có định nghĩa ∧ `ModelSupported` ∧ `EnabledInGame`; `string Resolve(string glyph, string fallback)` → glyph nếu usable, else fallback nếu usable, else `null`; `IEnumerable<SignDefinition> Usable(SignKind? kind = null)`.

- [ ] **Step 1: Test** (tạo definition bằng `ScriptableObject.CreateInstance`):
  - `Find_IgnoresCaseAndSpaces` — `Find(" hello ")` trả về HELLO.
  - `IsUsable_FalseWhenDisabledOrNotInModel` — 3 case.
  - `Resolve_UsesFallbackWhenPrimaryUnusable` — HUNGRY tắt, fallback YES → `"YES"`; cả hai tắt → `null`.
  - `Hints_Level3_NamesFirstConfusable` — C với confusable O "đầu các ngón chạm ngón cái…" → text bắt đầu `"Đừng nhầm với O:"`.
  - `Hints_ClampLevel` — level 0 → Level 1; level 7 → Level 3.
  - `Hints_OverrideWins` — `Hints = {"a","b","c"}`, level 2 → `"b"`.
- [ ] **Step 2:** Chạy `sh "Tools~/EditModeTests/game-test.sh" SignCatalog` → FAIL (chưa có type).
- [ ] **Step 3:** Implement theo Interfaces.
- [ ] **Step 4:** Chạy lại → PASS.
- [ ] **Step 5:** Commit `feat(game): sign definitions and catalog`.

---

### Task 3: Đồng bộ danh mục từ model + seed nội dung

**Files:**
- Create: `Game/Editor/SignLabels.cs`, `Game/Editor/SignCatalogSync.cs`, `Game/Editor/SignSeed.cs`
- Create (bằng menu, commit): `Game/Content/SignCatalog.asset`, `Game/Content/Signs/<GLYPH>.asset`
- Test: `Game/Tests/Editor/SignCatalogSyncTests.cs` (test asmdef thêm ref `SignQuest.Game.Editor`)

**Interfaces:**
- Consumes: Task 2.
- Produces:
  - `static class SignLabels`: `IReadOnlyList<string> ParseWords(string labelsJson)` — chỉ đọc mảng chuỗi `"labels"` (file có thêm `tier`, `gdd_idx`… dạng dict mà `JsonUtility` không đọc được → tách mảng `labels` bằng regex/scan chuỗi, không thêm thư viện), bỏ `NONE`, giữ thứ tự. `tier` của model (`"story"`/…) **không** phải lớp Lõi/Mở rộng của kịch bản: `Tier` mặc định Extension; `SignSeed` đặt Core cho 6 từ HELLO, YES, NO, OPEN, THANK-YOU, STUCK và 12 chữ A, B, C, E, F, H, I, L, N, O, P, T. `IReadOnlyList<string> ParseLetters(string alphabetJson)` — bỏ `del`, `nothing`, `space`, giữ một ký tự A–Z.
  - `sealed class SyncPlan { List<string> Create; List<string> MarkSupported; List<string> MarkUnsupported; List<string> MissingVideo; List<string> MissingText; }`
  - `static SyncPlan SignCatalogSync.Plan(IEnumerable<SignDefinition> existing, IEnumerable<string> modelGlyphs, ISet<string> videoGlyphs)` — thuần, không đụng AssetDatabase. `MissingText` = có trong model nhưng `Meaning` hoặc `Handshape` trống.
  - Menu `Tools/SignQuest/Sync Sign Catalog`: đọc `ASLServer~/models/words_v4/labels.json` + `ASLServer~/labels/alphabet.json`, video từ `SignVideoLibrary` (chạy `SignVideoLibraryBuilder.Build()` trước), áp `SyncPlan` (tạo asset, đặt `ModelSupported`), áp `SignSeed` cho asset có text trống, ghi `SignCatalog.asset` (sắp Letter trước rồi Word, theo glyph), in bảng thiếu sót bằng `Debug.LogWarning` (một dòng mỗi nhóm).
  - `static class SignSeed`: `IReadOnlyDictionary<string, SeedText> All` — 9 ký hiệu lấy từ `SignQuest.Demo.DemoSigns.All` + bảng dưới; `SeenAt` lấy từ Demo cho 9 ký hiệu cũ.

  Văn bản seed cho các ký hiệu lõi chưa có trong `DemoSigns` (copy cố định, người dùng duyệt lại sau):

  | Glyph | Meaning | Handshape | Location | Movement | Confusables |
  |---|---|---|---|---|---|
  | O | Chữ O | Các ngón cong, đầu ngón chạm đầu ngón cái thành vòng tròn | Trước vai | Giữ yên | C: "C hở, các ngón không chạm ngón cái." |
  | A | Chữ A | Nắm tay, ngón cái dựng sát cạnh ngón trỏ | Trước vai | Giữ yên | T: "T kẹp ngón cái giữa ngón trỏ và ngón giữa."; S: "S để ngón cái vắt ngang trước các ngón." |
  | T | Chữ T | Nắm tay, ngón cái kẹp giữa ngón trỏ và ngón giữa | Trước vai | Giữ yên | A: "A để ngón cái dựng ngoài, sát ngón trỏ."; N: "N kẹp ngón cái sâu hơn, giữa ngón giữa và ngón áp út." |
  | N | Chữ N | Nắm tay, ngón cái kẹp giữa ngón giữa và ngón áp út | Trước vai | Giữ yên | T: "T kẹp ngón cái giữa ngón trỏ và ngón giữa." |
  | E | Chữ E | Các ngón gập xuống, đầu ngón đè lên ngón cái gập ngang lòng bàn tay | Trước vai | Giữ yên | A: "A để ngón cái dựng ngoài, các ngón nắm chặt." |
  | F | Chữ F | Ngón trỏ chạm ngón cái thành vòng, ba ngón còn lại duỗi thẳng | Trước vai | Giữ yên | O: "O cong cả bàn tay thành vòng." |
  | H | Chữ H | Ngón trỏ và ngón giữa duỗi khép nhau, chĩa ngang | Trước vai | Giữ yên | U: "U chĩa hai ngón lên trên." |
  | P | Chữ P | Ngón trỏ duỗi, ngón giữa chĩa xuống, ngón cái chạm giữa ngón giữa; cả bàn tay úp xuống | Trước vai | Giữ yên | K: "K giống P nhưng chĩa lên." |
  | STUCK | “bị kẹt” | Ngón trỏ và ngón giữa cong như chữ V | Trước cổ | Chạm nhẹ đầu hai ngón vào cổ | — |

- [ ] **Step 1: Test** `SignLabels` trên chuỗi JSON nhỏ viết tay trong test: `ParseWords` bỏ `NONE`, giữ thứ tự, không lẫn khoá của dict `tier` (`{"labels":["HELLO","NONE"],"tier":{"HELLO":"story"}}` → `["HELLO"]`); `ParseLetters` trả về đúng 26 chữ từ nội dung `alphabet.json` thật (chép vào test); `SyncPlan`: nhãn mới → `Create`; asset có sẵn nhưng nhãn bị bỏ → `MarkUnsupported`; nhãn không có video → `MissingVideo`; asset `Meaning` trống → `MissingText`.
- [ ] **Step 2:** Chạy → FAIL. **Step 3:** Implement. **Step 4:** Chạy → PASS.
- [ ] **Step 5: Chạy menu trong Unity** (Editor phải focus; UnityMCP `execute_menu_item` hoặc người dùng bấm). Expected console: `[SignCatalog] 126 signs (26 letters, 100 words)`, cảnh báo `MissingText` liệt kê các từ ngoài seed (dự kiến ~82 từ — bình thường). Kiểm `Content/Signs/O.asset` có Handshape đúng bảng.
- [ ] **Step 6:** Commit code + asset `feat(game): sync sign catalog from the models`.

---

### Task 4: `PlayerProgress`, `SaveData`, `SaveService`

**Files:**
- Create: `Game/Progress/SignStats.cs`, `Mastery.cs`, `PlayerProgress.cs`, `SaveData.cs`, `SaveService.cs`
- Test: `Game/Tests/Editor/PlayerProgressTests.cs`, `SaveServiceTests.cs`

**Interfaces:**
- Consumes: `SignCatalog` (Task 2), `ISignBook` (Gameplay), `SignAttempt`, `AttemptResult` (UI).
- Produces:
  - `SignStats` — như `DemoProgress.SignStats` + `int LastAttemptDay = -1`.
  - `static class Mastery` — `Medal(SignStats)`, `NextMedalNeeds(SignStats)`, `ReviewTag(SignStats)`, `WhyReview(SignStats)`: chép nguyên từ `DemoProgress` (bậc 5/60, 15/75, 30/85, 60/90).
  - `class PlayerProgress : ISignBook` — ctor `PlayerProgress(SignCatalog catalog)`. Thành viên giữ từ `DemoProgress`: `Level, Exp, ExpMax, Hp, HpMax, Coins, Place, LearnedSigns, Get, Contains, Add, Record(string target, SignAttempt a), Weakest(SignKind? kind), bool Reward(int exp, int coins)`. Thêm: `int Day`, `string QuestId`, `int QuestStep`, `HashSet<string> Flags`, `HashSet<string> CoachSeen`, `string RespawnId`; event `Action<string, SignStats> Learned`, `Action<string, SignAttempt> Recorded` (LearningLog nghe). `Record` đặt `LastAttemptDay = Day`. **Không** ghi file (log tách ở Task 5).
  - `[Serializable] class SaveData` (phẳng cho `JsonUtility`): `int Version = 1`, các số trên, `QuestId`, `QuestStep`, `List<string> Flags`, `CoachSeen`, `RespawnId`, `List<SignSave> Signs` (`Glyph, Learned, LearnedOrder, LearnedAt, Attempts, Correct, LastScore, LastAttemptDay, List<int> Recent, List<string> ConfusionKeys, List<int> ConfusionCounts`).
  - `SaveData PlayerProgress.ToSave()`, `static PlayerProgress PlayerProgress.FromSave(SaveData data, SignCatalog catalog)` — ký hiệu không còn trong catalog: giữ stats nhưng `Contains` vẫn đúng (Sổ không mất dữ liệu), queue lọc bằng `IsUsable`.
  - `class SaveService` — ctor `SaveService(string path)`; `bool TryLoad(SignCatalog c, out PlayerProgress p)` (file thiếu / rỗng / JSON hỏng / `Version` khác → false + `Debug.LogWarning`, không ném); `void Save(PlayerProgress p)` (ghi file tạm rồi `File.Replace`/move để không hỏng khi tắt giữa chừng); `void Delete()`. Đường dẫn mặc định `Path.Combine(Application.persistentDataPath, "SignQuest", "save.json")` do `Game.cs` truyền vào.

- [ ] **Step 1: Test** — port các test hành vi từ `DemoProgress` (chưa có test riêng; viết mới):
  - `Record_CountsConfusionOnlyForWrongWithRealSeen` (Seen `"?"` hay trùng target → không đếm).
  - `Recent_KeepsLast10`.
  - `Weakest_OrdersByAccuracyThenLastMissThenAttempts` (3 ký hiệu, kỳ vọng thứ tự cụ thể).
  - `Reward_LevelsUpAndRaisesExpMaxBy50` (Exp 90 + 20 → Level 2, Exp 10, ExpMax 150, Hp = HpMax).
  - `Medal_SilverAt15Correct75Percent`.
  - `Save_RoundTrip_KeepsStatsFlagsQuest` (so sánh từng trường quan trọng sau `FromSave(ToSave())`).
  - `TryLoad_CorruptFile_ReturnsFalse` (ghi `"{not json"` vào file tạm) và `TryLoad_EmptyFile_ReturnsFalse`.
  - `FromSave_UnknownGlyph_KeptInBook`.
- [ ] **Step 2:** Chạy → FAIL. **Step 3:** Implement. **Step 4:** Chạy → PASS.
- [ ] **Step 5:** Commit `feat(game): player progress and save file`.

---

### Task 5: `LearningLog`

**Files:**
- Create: `Game/Progress/LearningLog.cs`
- Test: `Game/Tests/Editor/LearningLogTests.cs`

**Interfaces:**
- Consumes: `PlayerProgress.Learned`, `PlayerProgress.Recorded` (Task 4).
- Produces: `class LearningLog` — ctor `LearningLog(string path)`; `void Attach(PlayerProgress p, Func<string> quest, Func<string> source)`; `void Report(string target, string seen)` (dòng `type:"report"`); `static string Line(DateTime time, string type, string place, string quest, string source, string target, SignKind kind, SignAttempt a)` — cùng định dạng `DemoProgress.Log` (khoá `time,type,place,target,kind,result,seen,score,confidence,stability,speed`) + `quest`, `source`. File: `persistentDataPath/SignQuest/learning_log.jsonl`, nối thêm, lỗi IO → warning.

- [ ] **Step 1: Test** `Line_HasAllKeysAndEscapesQuotes` (target có `"` → `\"`), `Line_OmitsScoreWhenNull`, `Line_NumbersUseInvariantCulture` (đặt `CultureInfo.CurrentCulture = vi-VN` trong test, confidence 0.5 → `0.5`).
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Commit `feat(game): learning log, one file per player`.

---

### Task 6: `SignQueue`

**Files:**
- Create: `Game/Review/SignPick.cs`, `ISignQueueOverride.cs`, `SignQueue.cs`
- Test: `Game/Tests/Editor/SignQueueTests.cs`

**Interfaces:**
- Consumes: `PlayerProgress`, `SignCatalog`, `Mastery.WhyReview`.
- Produces:
  - `readonly struct SignPick { string Glyph; string Reason; bool IsNew; }`
  - `enum ChestMode { Letter, Review }`, `enum PickContext { Encounter, Chest, Station }`
  - `interface ISignQueueOverride { bool TryNext(PickContext ctx, out string glyph); }`
  - `class SignQueue` — ctor `SignQueue(PlayerProgress p, SignCatalog c, ISignQueueOverride overrides = null)`.
  - `SignPick PickEncounterSign(SignKind kind, IReadOnlyList<string> newPool)` — thứ tự: override → **đến hạn** (đã học, `LastAttemptDay < Day`, ít nhất 1 lần thử; nhãn `"ĐẾN HẠN"`) → **yếu** (`Weakest(kind)` đầu tiên có Accuracy < 70 hoặc lần cuối sai; nhãn `Mastery.WhyReview`) → **mới** (glyph đầu tiên trong `newPool` usable và chưa học; nhãn `"CHỮ MỚI"`, `IsNew = true`) → ký hiệu đã học chắc nhất (nhãn `"ÔN LẠI"`) → `default` (Glyph null) khi Sổ trống và pool trống.
  - `SignPick PickChestSign(ChestMode mode)` — Letter: chữ đã học có Accuracy cao nhất (tie: LearnedOrder) nhãn `"CHỮ ĐÃ CHẮC"`; Review: `Weakest()` đầu tiên nhãn `WhyReview`. Không có gì → Glyph null.
  - `List<SignPick> BuildStationPlan()` — 5 lượt như `DemoGameController.BuildPlan` nhưng không Random: warm = Accuracy cao nhất (tie: Correct, rồi LearnedOrder); weak = 2 đầu `Weakest()` ≠ warm; quick = còn lại theo LearnedOrder; thiếu thì lặp lại từ đầu danh sách đã học. Reason giữ nguyên chuỗi Demo ("Khởi động · ký hiệu Pim chắc tay nhất", "Ôn điểm yếu · AI chọn vì …", "Kiểm tra nhanh · ẩn video, không gợi ý"). Sổ < 2 ký hiệu → danh sách rỗng.
  - Mọi kết quả chỉ chứa glyph `catalog.IsUsable`.

- [ ] **Step 1: Test:**
  - `Encounter_DueBeatsWeakBeatsNew` (B đến hạn, C yếu, O mới trong pool → B; tăng Day lại = LastAttemptDay → C; C hết yếu → O với `IsNew`).
  - `Encounter_SkipsUnusable` (O tắt → bỏ qua).
  - `Encounter_EmptyBookAndPool_ReturnsNullGlyph`.
  - `Encounter_OverrideFirst` (override trả `"O"` một lần rồi false).
  - `Station_IsDeterministic` (gọi 2 lần trên cùng progress → 2 danh sách bằng nhau).
  - `Station_TwoSigns_FillsFiveTurns`, `Station_OneSign_Empty`.
  - `Chest_Review_PicksWeakest`, `Chest_Letter_IgnoresWords`.
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Commit `feat(game): SignQueue with PickEncounterSign`.

---

### Task 7: Quest — `QuestDefinition`, `GameEvents`, `QuestLog`

**Files:**
- Create: `Game/Quests/QuestDefinition.cs`, `GameEvents.cs`, `QuestLog.cs`
- Test: `Game/Tests/Editor/QuestLogTests.cs`

**Interfaces:**
- Consumes: `PlayerProgress.QuestId/QuestStep/Reward/Flags`, `QuestTrackerInfo`, `QuestStep`, `QuestStepState` (UI HUD).
- Produces:
  - `enum QuestType { Main, Side }`
  - `[Serializable] class QuestStepDef { string Text; string CompleteOn; string StartToast; int RewardExp; int RewardCoins; }`
  - `class QuestDefinition : ScriptableObject { string Id; QuestType Type; string Chapter; string Title; QuestDefinition Next; List<QuestStepDef> Steps; }`
  - `class GameEvents { event Action<string> Raised; void Raise(string id); }` (instance, không static — tránh rò giữa các lần Play).
  - `class QuestLog` — ctor `QuestLog(PlayerProgress p, GameEvents events, IReadOnlyList<QuestDefinition> all)`; `QuestDefinition Current`; `QuestStepDef CurrentStep`; `string CurrentTarget` (= `CurrentStep?.CompleteOn`); `QuestTrackerInfo Tracker()` (Category `"QUEST CHÍNH · " + Chapter`, Id, Title, bước Done/Current/Upcoming như `BuildQuest`); `void Start(string questId)`; events `Action<QuestStepDef> StepStarted`, `Action<QuestStepDef> StepCompleted`, `Action<QuestDefinition> QuestCompleted`, `Action Changed`.
  - Luật: chỉ event trùng `CompleteOn` của **bước hiện tại** mới chuyển bước; thưởng bước trả đúng một lần (đánh dấu flag `quest:{Id}:{index}`); hết bước → `Next` tự bắt đầu; khôi phục từ `PlayerProgress.QuestId/QuestStep` khi khởi tạo.

- [ ] **Step 1: Test:** `Event_AdvancesOnlyCurrentStep`, `RepeatedEvent_DoesNotSkipOrRewardTwice`, `LastStep_StartsNextQuest`, `Restore_FromProgress`, `Tracker_MarksDoneCurrentUpcoming` (3 bước, đang ở bước 2 → Done, Current, Upcoming).
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Commit `feat(game): quests driven by game events`.

---

### Task 8: Hội thoại dạng asset — `DialogueAsset`, `DialogueRunner`

**Files:**
- Create: `Game/Dialogue/DialogueAsset.cs`, `DialogueRunner.cs`
- Test: `Game/Tests/Editor/DialogueRunnerTests.cs`

**Interfaces:**
- Consumes: `SignCatalog.Resolve`, `ISignBook.Contains`, `DialogueModel`, `SignChoiceInfo`, `NpcIntroInfo` (UI).
- Produces:
  - `[Serializable] class DialogueChoice { string Sign; string FallbackSign; string Meaning; int NextLine = -1; string RaiseEvent; int RewardExp; int RewardCoins; string RewardToast; }` (`NextLine = -1` = kết thúc)
  - `[Serializable] class DialogueLine { string Text; string TeachContext; List<DialogueChoice> Choices; }` — `TeachContext`: câu ở bài học khi lựa chọn chưa học (ví dụ "Bà Vú hỏi “Cháu có đói không?”. Học YES để trả lời bà.").
  - `class DialogueAsset : ScriptableObject { string NpcName; Sprite Portrait; string IntroChapter, IntroDescription, IntroLocation; string QuestLabel; List<DialogueLine> Lines; DialogueAsset AfterFirstTime; }` (`AfterFirstTime`: hội thoại ngắn khi nói chuyện lại).
  - `class DialogueRunner` — ctor `DialogueRunner(DialogueAsset asset, SignCatalog catalog, ISignBook book, bool firstMeet)`; `int LineIndex`; `DialogueModel BuildModel()` (Step `"{i+1} / {n}"`, `FirstMeet` chỉ ở dòng 0 khi `firstMeet`, choices đã `Resolve` — choice không resolve được thì bỏ, `Learned = book.Contains`); `DialogueChoice ChoiceAt(int modelIndex)` (ánh xạ chỉ số sau khi bỏ choice); `bool Advance(DialogueChoice c)` (true = còn dòng tiếp); `string ResolvedSign(DialogueChoice c)`.

- [ ] **Step 1: Test:** `Model_DropsUnusableChoiceWithoutFallback`, `Model_UsesFallbackGlyph` (HUNGRY tắt → thẻ YES, meaning giữ), `ChoiceAt_MapsAfterDrop`, `Advance_EndsOnMinusOne`, `FirstMeet_OnlyOnFirstLine`.
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Commit `feat(game): dialogue assets`.

---

### Task 9: Các flow popup

Tách từ `DemoGameController` (đọc file đó; giữ hành vi, đổi nguồn dữ liệu). Mỗi flow là class thường (không MonoBehaviour), tạo trong `Game.cs`, giữ `PopupSignLink` của mình và `Dispose()`.

**Files:**
- Create: `Game/Flows/GameContext.cs`, `LessonFlow.cs`, `DialogueFlow.cs`, `EncounterRules.cs`, `EncounterFlow.cs`, `PracticeFlow.cs`, `BookFlow.cs`
- Test: `Game/Tests/Editor/EncounterRulesTests.cs`

**Interfaces:**
- Consumes: Tasks 2–8; `ISignInput`, `PopupSignLink.ForScreen`, `SignInputApply`, `SignFeedback`, `LearnSignGate`, `SignVideoLibrary`, các `*Screen`.
- Produces:
  - `class GameContext` — giữ `ISignInput Input`, `SignCatalog Catalog`, `PlayerProgress Progress`, `SignQueue Queue`, `QuestLog Quests`, `GameEvents Events`, `LearningLog Log`, `SignVideoLibrary Videos`, `Action RefreshHud`, `void Reward(int exp, int coins, string toast)` (toast "Lên cấp N!" khi lên cấp — chuyển từ `DemoGameController.Reward`), `string Source` (cho log).
  - `class LessonFlow` — `LessonFlow(GameContext ctx, LearnSignScreen screen)`; `void Require(string glyph, string context, Action onReady, Action onCancel = null)` (thưởng lần đầu 15 EXP + 5 coin như `OnLearned`; phát event `learn:{glyph}`); `LearnSignGate Gate`.
  - `class DialogueFlow` — `DialogueFlow(GameContext ctx, DialogueScreen screen, LessonFlow lessons, PracticeFlow practice)`; `void Run(DialogueAsset asset, bool firstMeet, Action onDone)`. Hành vi: chọn thẻ chưa học → `lessons.Require(sign, line.TeachContext ?? "Học {G} để trả lời {Npc}.", …)` rồi hiện lại dòng; chọn thẻ đã học → `RaiseEvent`, thưởng, `Advance`; **ký sai → gợi ý tăng dần** (`SignHints.For(def, level)`, level +1 mỗi lần Wrong, tối đa 3, reset khi sang dòng) hiện bằng `Toast`; khi level ≥ `HintInfo.VideoLevel` toast thêm " · V: xem video chậm" và phím V (chỉ khi dialogue là top) gọi `practice.OpenSingle(glyph, halfSpeed: true)`.
  - `static class EncounterRules` — `int Damage(int score)` (≥ Perfect 14, ≥ Strong 10, còn lại 7); `bool IsHit(SignAttempt a)` (Ok ∧ score ≥ Pass); `int NextHintLevel(int level, AttemptResult r)` (Wrong → min(3, level+1), khác → giữ).
  - `sealed class EncounterRequest { EncounterKind Kind; string Name, Sub; Sprite Picture; int Hp; int AttackSeconds = 12; int AttackDamage = 10; string Reward; Func<int, SignPick> NextSign; Action<bool> Done; }` — `NextSign(turn)` trả ký hiệu cho lượt `turn` (0-based); `Done(true)` = thắng/mở.
  - `class EncounterFlow` — `EncounterFlow(GameContext ctx, EncounterScreen screen, LessonFlow lessons, PracticeFlow practice)`; `void Run(EncounterRequest r)`. Chuyển nguyên `StartEncounter`, `SetEncounterSign`, `ConfusionText`, `OnEncounterAttempt`, `NextFightSign` (thay bằng `r.NextSign`; `IsNew` → `lessons.Require` trước, huỷ → lấy `ctx.Queue.PickEncounterSign` lần nữa với pool rỗng), `UpdateGoblinAttack` (cần `Tick(float unscaledDt)` gọi từ `Game.Update`), `OnEncounterClosed` (luôn trả `Time.timeScale = 1`). Rương: thắng ở lần trúng đầu tiên.
  - `class PracticeFlow` — `PracticeFlow(GameContext ctx, PracticeScreen screen)`; `void OpenStation(Action onFinished)` (dùng `ctx.Queue.BuildStationPlan()`; rỗng → toast "Trạm Luyện Tập: học ít nhất 2 ký hiệu rồi quay lại nhé"; xong → thưởng 5 EXP × đúng, coin = số đúng như Demo, phát `station:done`); `void OpenSingle(string glyph, bool halfSpeed = false)`; `void Tick()` (độ trễ lượt tiếp 1,5 s); `void Report()` → `ctx.Log.Report`.
  - `class BookFlow` — `BookFlow(GameContext ctx, SignBookScreen screen, PracticeFlow practice)`; `void Open()` (phát `book:open`); model dựng từ `ctx.Catalog.Usable()` + progress như `BuildBookModel`.
  - Phím ép F5/F6 **không** nằm ở đây (kế hoạch 3); nhưng mỗi flow expose `bool TryForce(bool correct)` dựng `SignAttempt` giả như `DemoGameController.Force` và đưa qua chính handler của mình, để Game.cs nối F5/F6 tạm thời.

- [ ] **Step 1: Test** `EncounterRules`: `Damage_Tiers` (90→14, 75→10, 60→7), `IsHit_RequiresOkAndPass` (Ok 59 → false), `NextHintLevel_CapsAt3`.
- [ ] **Step 2–4:** FAIL → implement `EncounterRules` → PASS.
- [ ] **Step 5:** Implement các flow; chạy `game-test.sh` → `COMPILE OK`, toàn bộ test PASS.
- [ ] **Step 6:** Commit `feat(game): popup flows extracted from the demo controller`.

---

### Task 10: Điểm tương tác, dẫn đường, hướng dẫn lần đầu

**Files:**
- Create: `Game/World/Interactable.cs`, `NpcSpot.cs`, `ChestSpot.cs`, `MonsterSpot.cs`, `StationSpot.cs`, `InteractionController.cs`, `QuestGuide.cs`, `CoachMarks.cs`, `WorldLabel.cs`
- Test: `Game/Tests/Editor/InteractableRulesTests.cs`

**Interfaces:**
- Consumes: Task 9 flows, `GameContext`, `QuestLog.CurrentTarget`.
- Produces:
  - `abstract class Interactable : MonoBehaviour` — `[SerializeField] string displayName, promptAction, eventId, activeFromQuest; int activeFromStep; string hiddenWhenFlag; float radius = 1.6f`; `bool IsAvailable(PlayerProgress p, QuestLog q)` (thuần, test được qua method tĩnh `Available(string activeFromQuest, int activeFromStep, string hiddenFlag, PlayerProgress p, IReadOnlyList<QuestDefinition> order)` — quest đã qua hoặc đang ở bước ≥ activeFromStep); `abstract void Interact(GameContext ctx, GameFlows flows)`; `string EventId`.
  - `class GameFlows { LessonFlow Lessons; DialogueFlow Dialogue; EncounterFlow Encounter; PracticeFlow Practice; BookFlow Book; }`
  - `NpcSpot` — `DialogueAsset dialogue`; lần đầu `firstMeet` (flag `met:{eventId}`); xong hội thoại chính phát `eventId`, các lần sau chạy `AfterFirstTime`.
  - `ChestSpot` — `ChestLock lockMode {Fixed, Letter, Review}`, `string sign, fallbackSign, thankSign, picture (Sprite)`, `int rewardExp = 10, rewardCoins = 5`, `string openedFlag` (mặc định `chest:{eventId}`). Fixed: `Resolve` → null thì `Queue.PickChestSign(Letter)`. Mở xong: nếu `thankSign` resolve được → `lessons.Require` + một lượt Encounter rương "Ký {G} để nhận quà" (thưởng +5 coin), rồi phát `eventId`, tô xám sprite, đặt flag.
  - `MonsterSpot` — `int hp = 20, attackSeconds = 12, attackDamage = 10, level = 1; string[] fixedSigns; string[] newPool; int rewardExp = 25, rewardCoins = 5`. `NextSign(turn)`: `turn < fixedSigns.Length` → ký hiệu cố định (resolve, nhãn "CHỮ MỚI HỌC" nếu vừa học, else "ĐẾN HẠN"/WhyReview) else `Queue.PickEncounterSign(Letter, newPool)`. Thắng → ẩn object, flag `defeated:{eventId}`, phát `eventId`.
  - `StationSpot` → `flows.Practice.OpenStation`.
  - `InteractionController : MonoBehaviour` — chuyển `UpdatePrompt` + phím E (khi `!GameplayInput.Blocked`) từ Demo; danh sách điểm lấy bằng `FindObjectsByType<Interactable>` sau khi scene nội dung nạp.
  - `QuestGuide` — port `DemoGuide` (giữ API `Follow`, `Point`, `Clear`, `Arrow`); mục tiêu = `Interactable` có `EventId == QuestLog.CurrentTarget`; target `book:open` → trỏ `SignBookButton`.
  - `CoachMarks` — port `DemoCoach` + `CoachStep`; "đã xem" lưu ở `PlayerProgress.CoachSeen`.
  - `WorldLabel` — port `DemoWorldLabel`.

- [ ] **Step 1: Test** `Available_BeforeQuest_False`, `Available_FromStep`, `Available_HiddenByFlag`, `Available_LaterQuest_True`.
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Commit `feat(game): interactables, guide and coach marks`.

---

### Task 11: `Game.cs`, scene, nội dung M01–M03, Play check

**Files:**
- Create: `Game/Game.cs`, `Game/Editor/GameSceneBuilder.cs`, `Game/Editor/Chapter01ContentBuilder.cs`
- Create (bằng builder/tay, commit): `Game/Content/Quests/M01.asset`, `M02.asset`, `M03.asset`; `Game/Content/Dialogue/BaVu_M01.asset`, `BaVu_Again.asset`, `DanLang1.asset`, `DanLang2.asset`; `Assets/_GAME/Scenes/Game.unity`, `Chapter01_Content.unity`
- Modify: `ProjectSettings/EditorBuildSettings.asset` — **không commit** (người dùng giữ ProjectSettings ngoài commit); chỉ thêm `Game.unity` + `Chapter01_Content.unity` local và báo người dùng.

**Interfaces:**
- Consumes: mọi task trước.
- Produces:
  - `Game : MonoBehaviour` — serialized: các screen (như `DemoGameController`), `SignCatalog catalog`, `SignVideoLibrary videos`, `List<QuestDefinition> quests`, `string firstQuest = "M01"`, `string mapScenePath`, `string contentScenePath`, `GameObject help`, `debugPanel`, `QuestGuide guide`, `CoachMarks coach`, `InteractionController interaction`. Awake: nạp map + content additive. Start: `SaveService.TryLoad` hoặc progress mới; tạo `LearningLog`, `SignQueue`, `GameEvents`, `QuestLog` (bắt đầu `firstQuest` nếu chưa có), flows; nối HUD (tracker = `QuestLog.Tracker()`, fps, camera toggle, menu Sổ) như Demo; F1 help, F2 debug, F5/F6 → `TryForce` trên flow có popup top (tạm, kế hoạch 3 thay). Update: `encounter.Tick`, `practice.Tick`, guide. **Save ở kế hoạch này:** chỉ ghi khi `OnApplicationQuit` (Đền ở kế hoạch 2).
  - `GameSceneBuilder` menu `Tools/SignQuest/Build Game Scene` — như `DemoSceneBuilder.Build` nhưng gắn `Game` + `InteractionController`, không đặt điểm nào; ghi `Game.unity`.
  - `Chapter01ContentBuilder` menu `Tools/SignQuest/Build Chapter 0–1 Content` — tạo `Chapter01_Content.unity` (chỉ nếu chưa tồn tại; có rồi thì chỉ thêm object còn thiếu theo tên, không đè vị trí) với các điểm ở toạ độ Demo: Bà Vú `NpcSpot` (22.8, −7.4) `eventId talk:ba-vu`; 2 dân làng `NpcSpot` (Pawn/Warrior prefab có sẵn, đặt gần nhà phía nam làng — chọn chỗ trống quanh (20, −8), ghi toạ độ vào log để Tân duyệt) `talk:dan-lang-1/2`; Rương Tập Sự `ChestSpot` (17.6, −9.9) Fixed OPEN, thankSign THANK-YOU, `open:ruong-tap-su`; Goblin `MonsterSpot` (13.0, −3.8) fixedSigns {B}, newPool {O, C}, `defeat:goblin-1` (tạm làm việc phụ; kế hoạch 2 chuyển sang M07); Trạm `StationSpot` (23.5, 2.6) + ribbon `WorldLabel` (23.5, 4.95).

  Nội dung quest (Text là copy hiện trên tracker):

  | Quest | Bước (Text → CompleteOn) | Thưởng bước |
  |---|---|---|
  | M01 "Buổi sáng ở làng" (Chương 0) | "Chào Bà Vú (HELLO, YES)" → `talk:ba-vu` | 10 EXP |
  | M02 "Không ai hiểu" | "Chào dân làng (HELLO)" → `talk:dan-lang-1`; "Trả lời dân làng (NO)" → `talk:dan-lang-2` | 10 EXP |
  | M03 "Rương Tập Sự" | "Mở Rương Tập Sự bên hồ (OPEN)" → `open:ruong-tap-su`; "Luyện ở Trạm Luyện Tập (nhà lính)" → `station:done`; "Mở Sổ Ký Hiệu (phím B)" → `book:open` | — |

  Hội thoại: `BaVu_M01` chép hai dòng hiện có trong `DemoGameController.ShowTalk` (Greet: HELLO; Hungry: YES / NO, fallback HUNGRY→YES) + thẻ giới thiệu; `BaVu_Again` chép nhánh `Talk.Again`. `DanLang1`: "“Ơ, cậu bé này làm gì vậy?”" — HELLO; `DanLang2`: "“Cậu muốn mua gì à?”" — NO (TeachContext "Dân làng hỏi “Cậu muốn mua gì à?”. Học NO để trả lời."), lời đáp sau đó "Dân làng lắc đầu, không hiểu Pim." qua `RewardToast`.

- [ ] **Step 1:** Implement `Game.cs` + 2 builder; `game-test.sh` → COMPILE OK, test PASS.
- [ ] **Step 2:** Trong Unity: chạy `Sync Sign Catalog`, `Build Game Scene`, `Build Chapter 0–1 Content`; tạo asset quest/hội thoại (builder content tạo luôn nếu chưa có). Console không lỗi (`read_console` qua UnityMCP).
- [ ] **Step 3: Play check bằng F5** (Editor focus; `Application.runInBackground = true`): Bà Vú → học HELLO → YES → tracker M01 √ → M02 dân làng 1, 2 (học NO) → M03 rương OPEN → THANK-YOU (+5 coin) → Trạm 5 lượt → B mở Sổ. Ghi ảnh màn hình mỗi bước vào scratchpad. Kiểm: mũi tên luôn chỉ đúng điểm tiếp theo; Esc trong bài học giữa trận goblin → `Time.timeScale == 1`, `GameplayInput.Blocked == false` sau khi đóng hết popup; nói chuyện lại với Bà Vú không cộng thưởng M01 lần nữa.
- [ ] **Step 4: Play check ký thật** với người dùng (HELLO, YES, NO, OPEN, THANK-YOU, B, O) — người dùng ký; ghi kết quả.
- [ ] **Step 5:** Thoát Play rồi vào lại: tiến trình và quest khôi phục từ `save.json`; `learning_log.jsonl` có dòng của cả hai lần.
- [ ] **Step 6:** Commit code + asset + 2 scene (không ProjectSettings): `feat(game): Game scene with chapter 0 content (M01–M03)`. Báo người dùng: Build Settings cần `Game.unity` + `Chapter01_Content.unity` (đã thêm local).

---

## Sau kế hoạch này

- Kế hoạch 2: `RegionDefinition`, `AreaTrigger`, `GateSpot`, `DoorSpot`, `ShrineSpot` + SaveService ở Đền, `AcademySpot` + `Popup_Academy`, `DungeonGateSpot`, Rương Chữ/Ôn + "login mới" (`Day++`), việc phụ, nội dung M04–M08, validator, xoá `Assets/_GAME/Demo` + bỏ ref `SignQuest.Demo` khỏi `SignQuest.Game.Editor` (seed đã nằm trong asset).
- Kế hoạch 3: `SignQuest.Game.DemoTools` (preset S0–S3, `Ctrl+1…9`, F5/F6/F7/F8, `ISignQueueOverride`), cập nhật tài liệu kịch bản, đo fps bản build.
