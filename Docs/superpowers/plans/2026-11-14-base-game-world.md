# SignQuest base game — Kế hoạch 2: thế giới mở dần + M04–M08 — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Chơi trọn kịch bản S0 → hết M08 trong `Game.unity`: vùng (banner, tên vùng, cảnh báo Lv), cổng lâu đài, Học Viện (popup mới), Đền lưu save, Rương Chữ / Rương Ôn + "login mới", goblin M07, Hầm D1 (cửa hầm, cửa rune, phòng A/T, Ấn Đất), việc phụ mỗi vùng, validator nội dung; trả hết nợ review kế hoạch 1. `Demo.unity` giữ nguyên (xoá sau tổng duyệt, xem cuối file).

**Nhánh:** `base-game-plan2` (tách từ `Quynh` ngày 2026-11-16). `Quynh` giữ bản đang chạy ổn (Demo + Game M01–M03).

**Architecture:** Thêm vào `SignQuest.Game` các loại điểm tương tác mới (`GateSpot`, `DoorSpot`, `ShrineSpot`, `AcademySpot`, `DungeonGateSpot`) và ba flow (`ShrineFlow`, `AcademyFlow`, `DungeonGateFlow`), theo đúng khuôn kế hoạch 1: logic thuần trên class dữ liệu (test ngoài Unity), MonoBehaviour chỉ cấu hình + gọi flow. **Map mở, khoá bằng nội dung:** Pim đi tự do khắp map; điểm tương tác chỉ hoạt động khi quest đã tới bước của nó (`activeFromQuest/Step` có sẵn), và cổng lâu đài là một lính gác phải ký OPEN thì quest mới đi tiếp. Vùng là `RegionDefinition` + các hộp `AreaTrigger`; `RegionTracker` chỉ báo tên vùng, banner lần đầu, cảnh báo Lv — không chặn, không đẩy lùi. Nội dung M04–M08 do `Chapter01ContentBuilder` sinh, toạ độ lấy từ một bảng duy nhất (`Chapter01Layout`) mà Tân duyệt trước.

**Tech Stack:** Unity 6000.3, C# 9, UGUI + TMP, Input System 1.18, NUnit EditMode, Newtonsoft.Json (save).

**Spec:** `Docs/superpowers/specs/2026-11-13-signquest-base-game-design.md` (§6–§10, đọc kèm) · kịch bản `Docs/SignQuest — Kịch bản demo trước hội đồng.md` (cảnh 4–9) · kế hoạch 1 `Docs/superpowers/plans/2026-11-13-base-game-core.md` (tên type đã có).

### Lệch khỏi spec (người dùng đã đồng ý 2026-11-16)

1. **Map mở, khoá bằng nội dung, không chặn đường.** Map bật `climbWalls: 1` (`TinySwordsMap.prefab`): Pim nhảy lên được mọi vách, nên vật cản không chặn kín được vùng nào (spec §9.0 cho phép báo lại). Người dùng chọn không đẩy lùi Pim (khoá mềm gây mất tự do). Thay vào đó: lính gác `GateSpot` ở cổng lâu đài nói lời nhắc trước M04, ký OPEN thì cổng mở và quest đi tiếp; vào lâu đài sớm bằng cách leo vách thì không có gì để làm vì Pháp sư Lam, Học Viện… chỉ hiện khi quest tới bước. Ra ngoài mọi vùng Chương 0–1 → banner "Chương 2 — chưa mở", vẫn đi tiếp được.
2. **Hầm D1 là đảo đông nam** (x 40…66, y −56…−30: House3_Red, House1_Red, House2_Purple), chỉ tới được bằng cửa hầm dịch chuyển; trong hầm có cổng về làng. Các phòng trong hầm mở theo bước quest (không chặn vật lý).
3. **Ký hiệu mở rộng không đưa vào nội dung mặc định.** Mọi thẻ/khoá dùng từ lõi; thêm biến thể mở rộng sau bằng Inspector (`Sign` = từ mở rộng, `FallbackSign` = từ lõi). Lý do: mọi asset đang `EnabledInGame = true`, nếu đặt từ mở rộng làm chính thì buổi demo sẽ hỏi từ chưa tổng duyệt.
4. **Việc phụ không có dòng tracker riêng.** Việc phụ liệt kê trên banner vùng ("Ở ĐÂY CÓ") và có phím E như mọi điểm khác; tracker chỉ hiện quest chính.
5. **Đền:** lần sau vào game Pim xuất hiện ở điểm hồi sinh của Đền đã lưu (spec §7); dòng ghi chú trên popup đổi thành "Không lưu vị trí: lần sau Pim xuất hiện ở Đền này."

## Global Constraints

- **Không git commit / push.** Mỗi task kết thúc bằng bước "Liệt kê file đã đổi" thay cho commit; người dùng tự commit.
- Không sửa `Assets/_GAME/Scenes/Map.unity`, `Assets/_GAME/Prefabs/Map/*`, `ProjectSettings/` (Build Settings chỉ sửa local và báo người dùng), `Packages/`, `ASLServer~/`, `Assets/_GAME/ASLRecognition/`. `Tools~/` không sửa trong kế hoạch này.
- Không có chuỗi ký hiệu cụ thể hay `if (glyph == …)` trong `Assets/_GAME/Game/` ngoài `Content/` và các file nội dung của Editor (`Chapter01Assets.cs`, `SignSeed.cs`).
- Không `UnityEngine.Random` / `System.Random` trong game logic.
- Chuỗi hiện cho người chơi: tiếng Việt có dấu; LiberationSans không có ✓/✕ (dùng √).
- UI dùng unscaled time; mọi popup đóng xong thì `Time.timeScale == 1` và `GameplayInput.Blocked == false`.
- Cờ "đã xong" của điểm tương tác: `done:{eventId}` (ví dụ `done:open:ruong-tap-su`); theo ngày: `done:{eventId}:day{Day}`; vùng đã khám phá: `visited:{regionId}`.
- Ngưỡng "đến hạn": 1 ngày chơi (`PlayerProgress.Day`).
- Thưởng học lần đầu giữ nguyên (+15 EXP, +5 coin, `LessonFlow`); ôn lại ở Học Viện không thưởng.
- Sau mỗi lần sửa `.cs`: `sh "Tools~/EditModeTests/game-test.sh"` (Game PASS hết; 10 test UI luôn fail ngoài Unity là bình thường) và, khi Unity mở, `refresh_unity` + `read_console` không lỗi biên dịch. Trước mỗi lệnh UnityMCP: `AppActivate(<pid Unity>)`.

## Review Focus

1. **Dịch chuyển sai chỗ / banner nhấp nháy:** điểm hồi sinh Đền hay điểm đến của cửa hầm đặt sai tầng (Pim đứng trên vách, sorting sai), hoặc Pim đi dọc mép hai vùng → banner "Chương 2" / tên vùng bật tắt liên tục. Mong đợi: sau dịch chuyển Pim đứng đúng tầng và đi được; banner "Chương 2" không hiện lại trong 30 s; điểm tương tác + điểm đến nằm trong một vùng. Test: `RegionMap` + luật giãn cách banner (Task 4), luật validator "điểm nằm ngoài mọi vùng" (Task 10), Play check (Task 11).
2. **Thoát giữa chừng:** Esc ở Đền trước khi ký YES (không lưu), ở cảnh báo hầm (không dịch chuyển), ở cửa rune sau ký F (cửa chưa mở, lần sau hỏi lại từ F), ở Học Viện khi bài học đang mở (quay lại bảng). Mong đợi: không lưu/không dịch chuyển/không đổi bước quest, không kẹt `timeScale`. Kiểm ở Play check Task 11 (các flow trả `onDone(false)`).
3. **Rương Ôn khi Sổ ít ký hiệu:** 3 rương mà chỉ 2 ký hiệu yếu, hoặc Sổ trống. Mong đợi: hạng vượt số ký hiệu thì quay vòng (HELLO, O, HELLO — đúng "khoá bằng HELLO và O" của kịch bản); Sổ trống → toast, không mở popup rỗng. Test ở Task 3.
4. **Save cũ của kế hoạch 1:** cờ `chest:open:…`, `defeated:defeat:…`, QuestStep âm, M03 đã xong mà chưa có M04. Mong đợi: cờ cũ đổi sang `done:…`, bước âm về 0, M03 xong tự sang M04. Test ở Task 2.
5. **Học Viện khi ký hiệu trong bộ bài đã học ở chỗ khác / bị tắt:** B học từ goblin trước, hoặc L tắt. Mong đợi: B nằm ở mục Ôn lại, L bị bỏ qua, xong hết thì vẫn phát `academy:hoc-vien` (kể cả khi mở lại). Test ở Task 7.

---

## Cấu trúc file

```
Assets/_GAME/Game/
  Progress/DayClock.cs                       (mới) login theo ngày thật + NewDay
  Progress/PlayerProgress.cs, SaveData.cs, SaveService.cs        (sửa: LastLoginDate, cờ cũ, bước âm, lỗi IO)
  Review/SignQueue.cs                        (sửa: ReasonFor, PickChestSign rank, nhãn TỪ MỚI)
  Quests/QuestLog.cs                         (sửa: StepRewarded, kẹp bước)
  Dialogue/DialogueData.cs                   (sửa: HintSign/HintLevel trên DialogueChoice)
  Regions/RegionData.cs, RegionDefinition.cs, RegionMap.cs, RegionRules.cs     (mới)
  Signs/SignSequence.cs                      (mới) chuỗi ký hiệu + fallback cho cổng/cửa
  Flows/ShrineFlow.cs, AcademyFlow.cs, DungeonGateFlow.cs        (mới)
  Flows/EncounterFlow.cs, PracticeFlow.cs, BookFlow.cs, DialogueFlow.cs, GameFlows.cs   (sửa)
  World/AreaTrigger.cs, RegionTracker.cs, PlayerWarp.cs          (mới)
  World/GateSpot.cs, DoorSpot.cs, ShrineSpot.cs, AcademySpot.cs, DungeonGateSpot.cs     (mới)
  World/Interactable.cs, ChestSpot.cs, MonsterSpot.cs, NpcSpot.cs, InteractionController.cs (sửa)
  Validation/ContentValidator.cs, ContentSnapshot.cs             (mới, thuần)
  Game.cs                                    (sửa)
  Content/Quests/M04…M08.asset, Content/Dialogue/*.asset, Content/Regions/*.asset
  Editor/Chapter01Layout.cs                  (mới) toạ độ đã duyệt, một chỗ
  Editor/Chapter01Assets.cs                  (mới, tách từ Chapter01ContentBuilder) quest/hội thoại/vùng
  Editor/Chapter01ContentBuilder.cs          (sửa) chỉ dựng scene + nâng cấp v1→v2
  Editor/ContentValidatorMenu.cs             (mới) Tools/SignQuest/Validate Content
  Editor/GameSceneBuilder.cs, SignCatalogSync.cs, SignSeed.cs, SignQuest.Game.Editor.asmdef (sửa)
  Tests/Editor/*Tests.cs                     (thêm/sửa)
Assets/_GAME/UI/Runtime/Academy/AcademyModel.cs, AcademyScreen.cs                       (mới)
Assets/_GAME/UI/Editor/AcademyBuilder.cs → UI/Prefabs/Popup_Academy.prefab             (mới)
Không xoá gì trong kế hoạch này: Demo giữ tới sau tổng duyệt.
```

---

### Task 1: Khảo sát map và đề xuất bố cục — DỪNG chờ Tân duyệt

Không viết code commit. Làm trước để Tân duyệt trong lúc các task 2–9 (không phụ thuộc toạ độ) chạy.

**Files:**
- Create (scratchpad, không nằm trong repo): `map_layout.png`, `map_layout.md`

**Interfaces:**
- Produces: bảng toạ độ đã duyệt, Task 9 chép vào `Chapter01Layout.cs`.

- [ ] **Step 1:** Qua UnityMCP `execute_code` (CodeDom C# 6, reflection): mở `Map.unity` additive, vẽ PNG 1 ô = 4 px cho vùng x −40…66, y −56…40: màu theo tầng ground cao nhất `L0…L4_Ground`, nước, vách `L*_Cliff`; chấm các prop (Castle_Purple (8.5, 15.2), Monastery_Black (17.5, 10.2), Barracks_Red (23.5, 3.2) / (24.5, 14.2), House*, MonsterArea_*), Pim (20.1, −7.8) và các điểm hiện có của `Chapter01_Content.unity`; đóng scene không lưu.
- [ ] **Step 2:** Đề xuất trên ảnh (khung chữ nhật + nhãn) và trong `map_layout.md` (bảng toạ độ + tầng):
  - Vùng `lang-khoi-dau` (Pim, Bà Vú, Rương Tập Sự, Trạm, Đền, Rương Chữ, 3 Rương Ôn, cửa hầm), `bia-lang` (phía tây làng: Bà Vú bị vây, goblin 1–2, goblin lang thang), `lau-dai` (lâu đài, Học Viện = Monastery_Black (17.5, 10.2), Pháp sư Lam, quan chủ lễ, rương ẩn), `ham-d1` (đảo đông nam: điểm đến, cửa rune, phòng A/T, Ấn Đất, quái hầm, cổng về làng). Mỗi vùng 1–3 hộp; hộp các vùng liền nhau nên chạm nhau dọc đường đi (khe hở chỉ làm hiện banner "Chương 2", không chặn).
  - Chỗ đặt lính gác `GateSpot` ở lối làng → lâu đài (đầu cầu thang gần nhất trên đường từ (20, −8) tới (17.5, 10.2)).
  - Mỗi điểm: toạ độ + tầng (ground cao nhất tại ô đó) — tầng dùng cho `PlayerWarp`.
- [ ] **Step 3:** Gửi ảnh + bảng cho người dùng, hỏi duyệt. **Dừng task này tới khi được duyệt** (tiếp tục Task 2–8 trong lúc chờ). Ghi bảng đã duyệt vào scratchpad.

---

### Task 2: Trả nợ review kế hoạch 1

**Files:**
- Modify: `Game/Flows/EncounterFlow.cs`, `PracticeFlow.cs`, `BookFlow.cs`, `DialogueFlow.cs`, `Game/Progress/PlayerProgress.cs`, `SaveService.cs`, `Game/Quests/QuestLog.cs`, `Game/Review/SignQueue.cs`, `Game/World/Interactable.cs`, `ChestSpot.cs`, `MonsterSpot.cs`, `NpcSpot.cs`, `Game/Game.cs`, `Game/Editor/SignCatalogSync.cs`
- Test: `PlayerProgressTests.cs`, `SaveServiceTests.cs`, `QuestLogTests.cs`, `SignQueueTests.cs`, `SignCatalogSyncTests.cs`

**Interfaces:**
- Produces:
  - `static string Interactable.DoneFlag(string eventId)` → `"done:" + eventId`; `ChestSpot` (Fixed/Letter) và `MonsterSpot` dùng nó; Rương Ôn `DoneFlag(id) + ":day" + Day`; `NpcSpot` giữ `met:`.
  - `PlayerProgress.FromSave`: đổi cờ cũ `chest:X` (không có `:day`) → `done:X`, `defeated:X` → `done:X`; `QuestStep < 0` → 0.
  - `QuestLog` ctor: `QuestStep > Steps.Count` → kẹp về `Steps.Count` (coi như xong). Event mới `event Action<QuestStepDef, bool> StepRewarded` (bool = lên cấp), phát khi trả thưởng bước.
  - `bool SaveService.Save(PlayerProgress p)` — bắt `IOException`/`UnauthorizedAccessException`, warning, trả `false`; xoá file `.tmp` sót.
  - `string SignQueue.ReasonFor(string glyph)` — đến hạn → `DueReason`; yếu → `Mastery.WhyReview`; chưa học → `NewReasonFor(kind)`; còn lại → `ReviewReason`. `static string SignQueue.NewReasonFor(SignKind k)` → `"CHỮ MỚI"` / `"TỪ MỚI"`; `PickEncounterSign` và `TryForced` dùng nó.
  - `SignCatalogSync.Plan(...)` ném `InvalidDataException("model has no labels")` khi `modelGlyphs` rỗng; menu `Sync()` bắt, `Debug.LogError`, không đổi asset nào. Dictionary asset trong `Sync()`: glyph trống → bỏ + warning; trùng → giữ asset đầu + warning (không `ToDictionary`).
- Sửa hành vi (không đổi chữ ký):
  - `EncounterFlow`: thêm `int _runId` tăng ở `Run` và `End`; callback `ctx.After` bắt id lúc hẹn và bỏ qua nếu id đã đổi. `OnClosed` khi `_busy` và `_model.TargetHp <= 0` → `End(true)` (Esc ngay sau đòn kết liễu vẫn thắng).
  - `PracticeFlow.NextTurn`: đặt `_nextTurnAt = -1f` đầu hàm (bấm "Bỏ qua" lúc đang tự chuyển lượt không nhảy 2 lượt).
  - `BookFlow`: trước `practice.OpenSingle` đặt `ctx.Source = "book"`, `ctx.Progress.Place = "Sổ Ký Hiệu"`.
  - `DialogueFlow.ShowLine`: khi thẻ đầu chưa học, `_screen.Show(_model)` (dòng mới) **rồi** mới `_lessons.Require` — dưới bài học không còn dòng cũ.
  - `MonsterSpot.NextSign`: ký hiệu cố định dùng nhãn `ctx.Queue.ReasonFor(glyph)`.
  - `Game`: giữ handler `FreeSignRecognized` trong field, gỡ ở `OnDestroy`; nghe `StepRewarded` → `ctx.Reward`-style toast `"+{exp} EXP · +{coins} coin"` và `"Lên cấp {Level}!"` khi bool = true (thưởng vẫn chỉ trả trong `QuestLog`).

- [ ] **Step 1: Test** (viết mới):
  - `FromSave_LegacyFlags_BecomeDoneFlags` (`chest:open:ruong-tap-su` → `done:open:ruong-tap-su`; `defeated:defeat:goblin-1` → `done:defeat:goblin-1`; `chest:open:x:day2` giữ nguyên).
  - `FromSave_NegativeQuestStep_IsZero`.
  - `QuestLog_StepBeyondEnd_IsFinished` (QuestStep 9 trên quest 2 bước → `IsFinished`, `CurrentStep == null`, không ném).
  - `StepReward_RaisesStepRewarded_WithLevelUp` (Exp 95, bước thưởng 10 → event với `true`).
  - `Save_DirectoryIsAFile_ReturnsFalse` (đường dẫn có thư mục cha là một file tạm).
  - `ReasonFor_DueWeakNewReview` (4 case) và `NewReason_WordSaysTuMoi`.
  - `Plan_NoModelLabels_Throws`.
- [ ] **Step 2:** `sh "Tools~/EditModeTests/game-test.sh"` → các test mới FAIL.
- [ ] **Step 3:** Implement theo Interfaces.
- [ ] **Step 4:** Chạy lại → Game PASS hết.
- [ ] **Step 5:** Liệt kê file đã đổi.

---

### Task 3: Ngày chơi, "login mới", Rương Chữ / Rương Ôn

**Files:**
- Create: `Game/Progress/DayClock.cs`
- Modify: `PlayerProgress.cs`, `SaveData.cs` (thêm `string LastLoginDate`), `SignQueue.cs`, `ChestSpot.cs`, `MonsterSpot.cs`, `InteractionController.cs`, `Game.cs`
- Test: `DayClockTests.cs`, `SignQueueTests.cs`

**Interfaces:**
- Produces:
  - `PlayerProgress.LastLoginDate` (chuỗi `yyyy-MM-dd`, lưu trong save); `void PlayerProgress.NewDay()` → `Day++`.
  - `static class DayClock { bool Login(PlayerProgress p, DateTime today); }` — lần đầu (chuỗi trống): ghi ngày, **không** tăng Day, trả false; khác ngày: `NewDay()`, ghi ngày, trả true; cùng ngày: false.
  - `SignPick SignQueue.PickChestSign(ChestMode mode, int rank = 0)` — Review: phần tử `rank % count` của danh sách yếu nhất (đã lọc usable); Letter bỏ qua rank.
  - `ChestSpot`: field `int reviewRank` (Inspector, chỉ dùng khi `Review`); `SetupLock(..., int rank = 0)`.
  - `MonsterSpot`: field `bool respawnDaily`; cờ thua = `DoneFlag(id) + ":day" + Day` khi bật.
  - `InteractionController.Rescan()` tìm cả object inactive (`FindObjectsInactive.Include`) để `Restore` bật lại quái hồi theo ngày; danh sách tương tác giữ các object đang active.
  - `void Game.NewDay()` — `progress.NewDay()`, `interaction.Rescan()`, `RefreshHud()`, toast `"Ngày mới! Rương Ôn đã hồi, ký hiệu cũ đến hạn ôn"`. Gọi từ `Start` khi `DayClock.Login(progress, DateTime.Today)` trả true. (Phím F7 thuộc kế hoạch 3.)

- [ ] **Step 1: Test:** `Login_FirstTime_NoNewDay`, `Login_NextDay_IncrementsDay`, `Login_SameDay_NoChange`, `Chest_ReviewRank_PicksNthWeakest` (3 ký hiệu yếu, rank 1 → thứ hai), `Chest_ReviewRank_WrapsAround` (2 ký hiệu, rank 2 → thứ nhất), `Chest_Review_EmptyBook_NullGlyph`, `Save_RoundTrip_KeepsLastLoginDate`.
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Liệt kê file đã đổi.

---

### Task 4: Vùng — `RegionDefinition`, `AreaTrigger`, `RegionTracker`, `PlayerWarp`

**Files:**
- Create: `Game/Regions/RegionData.cs`, `RegionDefinition.cs`, `RegionMap.cs`, `RegionRules.cs`, `Game/World/AreaTrigger.cs`, `RegionTracker.cs`, `PlayerWarp.cs`
- Test: `RegionTests.cs`

**Interfaces:**
- Consumes: `QuestLog.HasReached`, `NewAreaBanner`/`NewAreaModel`/`AreaPoint` (UI), `DungeonWarningModel.RiskFor`.
- Produces:
  - `[Serializable] class RegionPoint { AreaPointKind Kind; string Name; string Detail; bool Hidden; }`
  - `class RegionData { string Id, Name, Subtitle, Chapter; int RecommendedLevel; List<RegionPoint> Points; }`; `RegionDefinition : ScriptableObject` cùng field + `ToData()` (`[CreateAssetMenu("SignQuest/Region")]`).
  - `sealed class RegionMap` — ctor `RegionMap(IEnumerable<(RegionData region, Rect area)> areas)`; `RegionData Locate(Vector2 p)` — hộp nhỏ nhất chứa p, null nếu không hộp nào.
  - `static class RegionRules`: `const string OutsideName = "Chương 2 — chưa mở"`, `const string OutsideSubtitle = "Vùng này chưa có nội dung trong bản demo"`, `const float OutsideRepeatSeconds = 30f`; `bool ShowOutsideBanner(float now, float lastShownAt)` (lần đầu, hoặc đã qua 30 s); `string LevelWarning(RegionData r, int level)` → null khi đủ cấp, else `"{Name} đề nghị Lv {n} · Pim đang Lv {m} ({HƠI KHÓ|RẤT NGUY HIỂM})"`; `NewAreaModel Banner(RegionData r)`; `NewAreaModel OutsideBanner()`.
  - `AreaTrigger : MonoBehaviour` — `RegionDefinition region; Vector2 size`; `Rect WorldRect`; vẽ gizmo khung + tên vùng (để Tân kéo chỉnh trong multi-scene editing).
  - `static class PlayerWarp` — `void To(Transform player, Vector3 position, int level)` (đặt transform + `Rigidbody2D.position`, gọi `SetLevel(int)` của component tên `ElevationManager` bằng reflection vì nó ở Assembly-CSharp). Dùng cho cửa hầm và hồi sinh ở Đền.
  - `RegionTracker : MonoBehaviour` — `Init(GameContext ctx, Transform player, NewAreaBanner banner, Action<string> setAreaName)`; mỗi khung: `Locate`; đổi vùng → `setAreaName(Name)`, lần đầu (cờ `visited:{Id}`) banner + phát `enter:{Id}`, `LevelWarning` khác null → toast; ra ngoài mọi vùng → `setAreaName(OutsideName)` + `OutsideBanner()` khi `ShowOutsideBanner` cho phép. Không bao giờ đổi vị trí Pim.

- [ ] **Step 1: Test:** `Locate_PicksSmallestContainingRect`, `Locate_Outside_Null`, `OutsideBanner_FirstTime_Shows`, `OutsideBanner_Within30s_Hidden`, `OutsideBanner_After30s_Shows`, `LevelWarning_OneShort_HoiKho`, `LevelWarning_Enough_Null`, `Banner_CopiesPointsAndHidden`.
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Liệt kê file đã đổi.

---

### Task 5: `GateSpot` và `DoorSpot` (cổng lâu đài, cửa rune, phòng A/T)

**Files:**
- Create: `Game/Signs/SignSequence.cs`, `Game/World/GateSpot.cs`, `DoorSpot.cs`
- Modify: `Game/Dialogue/DialogueData.cs`, `DialogueAsset.cs` (copy field mới trong `ToData`), `Game/Flows/DialogueFlow.cs`
- Test: `SignSequenceTests.cs`, `DialogueRunnerTests.cs`

**Interfaces:**
- Consumes: `EncounterRequest.Locks`, `EncounterFlow.Run`, `DialogueFlow.Run`, `Interactable.DoneFlag`.
- Produces:
  - `[Serializable] class SignSequence { string[] Signs; string[] Fallback; }` + `IReadOnlyList<string> Resolve(SignCatalog c)` — `Signs` nếu tất cả usable, else `Fallback` nếu tất cả usable, else rỗng.
  - `DialogueChoice` thêm `string HintSign; int HintLevel = 3`. `DialogueFlow.OnPicked`: choice có `HintSign` → toast `"Gợi ý: " + SignHints.For(def, HintLevel).Text`, không phát event/thưởng, rồi `Advance` như thường (nội dung đặt `NextLine` về dòng hiện tại).
  - `GateSpot : Interactable` — `SignSequence signs; string openFromQuest; int openFromStep; string lockedHint; GameObject blocker; Sprite picture; string sub`; luôn hiện E tới khi mở (`IsAvailable` = chưa có `DoneFlag`); `Run`: chưa tới bước → toast `lockedHint`; tới rồi → `EncounterFlow.Run` (Kind Chest, `Locks = seq.Count`, `NextSign = turn => seq[turn]` nhãn `"KHOÁ BẰNG KÝ HIỆU"`); mở → cờ, `blocker.SetActive(false)`, phát `EventId`; `Restore` ẩn blocker nếu đã mở. `Source => "gate"`.
  - `enum DoorMode { Sequence, Choices }`; `DoorSpot : Interactable` — `DoorMode mode; SignSequence signs; DialogueAsset riddle; GameObject blocker; Sprite picture`. Sequence: như GateSpot (không cần điều kiện riêng — dùng `activeFromQuest/Step` của base). Choices: `flows.Dialogue.Run(riddle.ToData(), false, completed => …)`; `completed` → mở. Đã mở → `ReplayIfDone`. `Source => "door"`.
- [ ] **Step 1: Test:** `Sequence_AllUsable_ReturnsSigns`, `Sequence_OneUnusable_UsesFallback`, `Sequence_NothingUsable_Empty`, `DialogueAsset_ToData_CopiesHintSign`.
- [ ] **Step 2–4:** FAIL → implement → PASS (`GateSpot`/`DoorSpot` chỉ cần biên dịch; kiểm ở Play check Task 11).
- [ ] **Step 5:** Liệt kê file đã đổi.

---

### Task 6: Đền Ghi Nhớ — `ShrineSpot`, `ShrineFlow`, save ở Đền

**Files:**
- Create: `Game/World/ShrineSpot.cs`, `Game/Flows/ShrineFlow.cs`
- Modify: `Game/Flows/GameFlows.cs` (+ `Shrine`, `TryForce`), `Game/Game.cs`
- Test: `ShrineFlowTests.cs`

**Interfaces:**
- Consumes: `ShrineScreen`/`ShrineModel`/`SaveSummary` (UI), `PopupSignLink.ForScreen`, `SignInputApply.Choices`, `SaveService.Save`, `Mastery.ReviewTag`.
- Produces:
  - `static SaveSummary ShrineFlow.Summary(PlayerProgress p, QuestLog q, int chestsOpened, int chestsTotal)` — Letters/Words = số ký hiệu đã học theo loại; Seals = số cờ bắt đầu `done:seal:`, SealsTotal = 6; Review = số ký hiệu đã học có `ReviewTag` khác rỗng; Quest = `q.Current` (Id, Title).
  - `class ShrineFlow : IDisposable` — ctor `(GameContext ctx, ShrineScreen screen, EncounterFlow encounter, Func<bool> save)`; `void Run(ShrineRequest r, Action<bool> onDone)`; `bool TryForce(bool correct)`.
  - `sealed class ShrineRequest { string Name = "ĐỀN GHI NHỚ"; string Location; string ActivationSign; string EventId; int ChestsOpened, ChestsTotal; }`
  - Luồng: `encounter.Run` (Kind Chest, Name "Đền Ghi Nhớ", 1 khoá = `ActivationSign`) → mở `Popup_Shrine` với `ActivationGlyph/Score` (`LastScore` của ký hiệu), `Title = "Lưu tiến trình?"`, `Stats = ShrineModel.Summary(...)`, `Note` theo mục "Lệch khỏi spec" 5, Choices `YES "Lưu tiến trình"` + `GOODBYE "Lưu và thoát game"` (bỏ thẻ không resolve được). YES → `save()`; true → `Title = "Đã lưu tiến trình"`, toast `"Đã lưu ở Đền Ghi Nhớ"`, `RespawnId = EventId`, phát `EventId`, đóng sau 1,2 s (`ctx.After`, có kiểm popup còn mở); false → toast `"Không lưu được — xem Console"`. GOODBYE → như YES rồi thoát (`Application.Quit`; trong Editor `EditorApplication.isPlaying = false` qua `#if UNITY_EDITOR`). Esc → `onDone(false)`, không lưu.
  - `ShrineSpot : Interactable` — `string activationSign = "C"; Transform respawnPoint; int respawnLevel; string location`; `Run` đếm `ChestSpot` trong `InteractionController.All` (opened = `IsOpened(ctx)`, thêm `bool ChestSpot.IsOpened(GameContext)`). `Source => "shrine"`.
  - `Game`: **bỏ** save ở `OnApplicationQuit`; `Start`: nếu `RespawnId` trùng `EventId` của một `ShrineSpot` → `PlayerWarp.To(player, respawnPoint, respawnLevel)` (sau `FindWorld`); `public void NewGame()` — `SaveService.Delete()` rồi nạp lại `Game.unity` (kế hoạch 3 dùng).
- [ ] **Step 1: Test:** `Summary_CountsLettersWordsSealsReview`, `Summary_NoQuest_EmptyQuestFields`.
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Liệt kê file đã đổi.

---

### Task 7: Học Viện — `Popup_Academy`, `AcademyFlow`, `AcademySpot`

**Files:**
- Create: `UI/Runtime/Academy/AcademyModel.cs`, `AcademyScreen.cs`, `UI/Editor/AcademyBuilder.cs` (→ `UI/Prefabs/Popup_Academy.prefab`, menu `Tools/SignQuest/UI/Build Popup_Academy`), `Game/Flows/AcademyFlow.cs`, `Game/World/AcademySpot.cs`
- Modify: `GameFlows.cs`
- Test: `AcademyFlowTests.cs`

**Interfaces:**
- Consumes: `SignBookCard` + `SignBookBuilder.BuildCard()` (dùng lại thẻ Sổ), `SignQueue.NextNewSign`, `LessonFlow.Require`, `PracticeFlow.OpenSingle`.
- Produces:
  - `sealed class AcademyModel { string Title; string Teacher; string NewCaption = "Học lần đầu · +15 EXP · +5 coin"; string ReviewCaption = "Ôn lại · không có coin, EXP"; List<SignBookEntry> New; List<SignBookEntry> Review; string NextGlyph; }`
  - `AcademyScreen : UIScreen<AcademyModel>` — tiêu đề, tên thầy, hai cột thẻ (`MỚI` / `ÔN LẠI`) mỗi cột kèm caption, `event Action<SignBookEntry> NewPicked`, `event Action<SignBookEntry> ReviewPicked`; Enter = chọn `NextGlyph`. Thẻ mới đang mở khoá có `ReviewTag = "HỌC TIẾP"`, thẻ sau đó `"KHOÁ"`. Bố cục theo builder hiện có (giấy Tiny Swords, `ThemeToken`), không màu mockup.
  - `static AcademyModel AcademyFlow.BuildModel(IReadOnlyList<string> lessonSet, SignCatalog c, PlayerProgress p, SignQueue q, string title, string teacher)` — bỏ ký hiệu không usable; đã học → Review; chưa học → New theo thứ tự; `NextGlyph = q.NextNewSign(lessonSet)`.
  - `static bool AcademyFlow.IsComplete(IReadOnlyList<string> lessonSet, SignCatalog c, PlayerProgress p)` — mọi ký hiệu usable của bộ đã học.
  - `class AcademyFlow` — ctor `(GameContext ctx, AcademyScreen screen, LessonFlow lessons, PracticeFlow practice)`; `void Open(AcademyRequest r)`; `sealed class AcademyRequest { string[] LessonSet; string Title; string Teacher; string EventId; }`. Chọn thẻ mới: chỉ `NextGlyph` (thẻ khoá → toast `"Học {NextGlyph} trước đã"`) → `lessons.Require(g, "Pháp sư Lam dạy chữ {g}.", reopen, reopen)`; chọn thẻ ôn → `practice.OpenSingle(g)` (không thưởng), đóng practice → mở lại bảng. Sau mỗi lần bảng mở: `IsComplete` → phát `EventId` (lặp lại vô hại).
  - `AcademySpot : Interactable` — `string[] lessonSet; string title; string teacher`. `Source => "academy"`.
- [ ] **Step 1: Test:** `BuildModel_SplitsNewAndReview`, `BuildModel_LearnedElsewhere_InReview`, `BuildModel_SkipsUnusable`, `IsComplete_AllUsableLearned`, `IsComplete_IgnoresUnusable`.
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** Trong Unity chạy `Tools/SignQuest/UI/Build Popup_Academy`; chụp prefab (UnityMCP screenshot) gửi người dùng xem bố cục.
- [ ] **Step 6:** Liệt kê file đã đổi.

---

### Task 8: Cửa hầm — `DungeonGateSpot`, `DungeonGateFlow`

**Files:**
- Create: `Game/World/DungeonGateSpot.cs`, `Game/Flows/DungeonGateFlow.cs`
- Modify: `GameFlows.cs`

**Interfaces:**
- Consumes: `DungeonWarningScreen`/`DungeonWarningModel` (`SignYes`, `YesRequired`, `YesChoice`, `NoChoice`), `PlayerWarp`.
- Produces:
  - `class DungeonGateFlow : IDisposable` — ctor `(GameContext ctx, DungeonWarningScreen screen)`; `void Run(DungeonWarningModel m, Action<bool> onDone)` (true = vào); thẻ YES/NO nhận diện qua `PopupSignLink` (targets `YES`, `NO`); mỗi YES → `m.SignYes()`, đủ → đóng + `onDone(true)`; NO/Esc → `onDone(false)`; `bool TryForce(bool correct)`.
  - `DungeonGateSpot : Interactable` — `bool warn = true; string dungeonName, questLabel, reward, rewardExtra, signsNeeded; int recommendedLevel; Transform destination; int destinationLevel`. `warn` → flow; vào → cờ `DoneFlag`, phát `EventId` **trước**, rồi `PlayerWarp.To`. `warn = false` (cổng về làng) → dịch chuyển ngay, toast `"Về " + DisplayName`. `Source => "dungeon"`.
- [ ] **Step 1:** Implement; `game-test.sh` → COMPILE OK, Game PASS. (Logic mức cảnh báo đã có test `DungeonWarningModelTests`; phần còn lại kiểm ở Task 11.)
- [ ] **Step 2:** Liệt kê file đã đổi.

---

### Task 9: Nội dung M04–M08, vùng, việc phụ

Cần bảng toạ độ đã duyệt từ Task 1.

**Files:**
- Create: `Game/Editor/Chapter01Layout.cs` (mọi `Vector3` + tầng, từ bảng đã duyệt), `Game/Editor/Chapter01Assets.cs` (chuyển `Quests()`/`Dialogues()` ra đây, thêm vùng)
- Modify: `Game/Editor/Chapter01ContentBuilder.cs`, `Game/Editor/GameSceneBuilder.cs` (Popup_Shrine, Popup_DungeonWarning, Popup_Academy, Banner_NewArea, `RegionTracker`; danh sách quest M01–M08; bảng phím F1 theo luồng mới), `Game/Game.cs` (nối Shrine/Academy/Dungeon flow, `RegionTracker.Init`, `areaName` lấy từ vùng)
- Create (bằng menu, đưa vào danh sách đề nghị commit): `Content/Quests/M04…M08.asset`, `Content/Dialogue/{LeChonKeVi, PhapSuLam, BaVu_BiVay, PhongCap_AT}.asset`, `Content/Regions/{lang-khoi-dau, bia-lang, lau-dai, ham-d1}.asset`, `Scenes/Chapter01_Content.unity`, `Scenes/Game.unity`

**Interfaces:**
- Consumes: mọi task trước.
- Produces:
  - `Chapter01ContentBuilder`: root `Chapter01` có component `ContentVersion { int Version }`. Bản 1 → 2 chạy một lần: `Goblin1` → `activeFromQuest = "M07"`, `fixedSigns {B}`, chuyển tới `Chapter01Layout.Goblin1At` (chỉ khi vị trí còn đúng toạ độ cũ (13.0, −3.8), tức Tân chưa kéo); `M03.Next = M04` nếu đang trống. Sau đó Version = 2. Object mới chỉ thêm khi thiếu (giữ nguyên luật kế hoạch 1).
  - Vùng (`RegionDefinition` + `AreaTrigger` theo bảng đã duyệt):

  | Id | Tên · phụ đề | Lv đề nghị | Ở ĐÂY CÓ |
  |---|---|---|---|
  | lang-khoi-dau | Làng Khởi Đầu · Chương 0 | 1 | Bà Vú; Trạm Luyện Tập; Đền Ghi Nhớ; Rương Ôn (hồi mỗi ngày) |
  | bia-lang | Bìa Làng · Chương 0 | 2 | Goblin; Goblin lang thang (mỗi ngày) |
  | lau-dai | Lâu Đài Bình Minh · Chương 1 | 2 | Học Viện; Pháp sư Lam; Rương ẩn (Hidden) |
  | ham-d1 | Hầm D1 · Hầm Rễ Cây | 4 | Cửa rune; Phòng cặp dễ nhầm; Ấn Đất |

  - Quest (Text → `CompleteOn`, thưởng). Chương: M04–M08 `"CHƯƠNG 1"`.

  | Quest | Bước |
  |---|---|
  | M04 "Lâu đài Bình Minh" | "Mở cổng lâu đài (OPEN)" → `open:cong-lau-dai`; "Dự Lễ Chọn Kế Vị (HELLO)" → `talk:le-chon-ke-vi`, 10 EXP |
  | M05 "Học Viện" | "Gặp Pháp sư Lam ở Học Viện" → `talk:phap-su-lam`; "Học chữ B, C, L, I" → `academy:hoc-vien`, 20 EXP |
  | M06 "Đền Ghi Nhớ" | "Kích hoạt Đền (C) và lưu (YES)" → `save:den-ghi-nho` |
  | M07 "Goblin ở bìa làng" | "Ra bìa làng giúp Bà Vú (STUCK)" → `talk:ba-vu-bi-vay`; "Đuổi goblin thứ nhất" → `defeat:goblin-1`; "Đuổi goblin thứ hai" → `defeat:goblin-2`, 20 EXP |
  | M08 "Hầm D1 · Thử thách thứ nhất" | "Vào Hầm D1 (YES)" → `enter:d1`; "Mở cửa rune (F rồi OPEN)" → `open:cua-rune`; "Chọn đúng cửa: A hay T?" → `open:phong-cap-at`; "Nhận Ấn Đất" → `seal:an-dat`; "Xem lại Sổ Ký Hiệu (phím B)" → `book:open` |

  - Điểm tương tác (vị trí = `Chapter01Layout`; prefab nhân vật như kế hoạch 1; quái = `Goblin.prefab`):

  | Object | Loại · cấu hình | eventId | Hiện từ |
  |---|---|---|---|
  | LinhGac | GateSpot · `signs {OPEN}`, openFrom M04/0, `lockedHint` "Lính gác: “Lâu đài không mở cho người lạ. Xong việc ở làng đã nhé.”", blocker = chính lính gác (mở xong thì lính đứng sang bên — ẩn object lính ở cổng) | open:cong-lau-dai | luôn |
  | QuanChuLe | NpcSpot · LeChonKeVi | talk:le-chon-ke-vi | M04/1 |
  | PhapSuLam | NpcSpot · PhapSuLam | talk:phap-su-lam | M05/0 |
  | HocVien | AcademySpot · `{B, C, L, I}`, "HỌC VIỆN · LÂU ĐÀI BÌNH MINH", "Pháp sư Lam" | academy:hoc-vien | M05/1 |
  | DenGhiNho | ShrineSpot · activation C, respawn cạnh Đền | save:den-ghi-nho | M06/0 |
  | BaVuBiVay | NpcSpot · BaVu_BiVay | talk:ba-vu-bi-vay | M07/0 |
  | Goblin1 | MonsterSpot · fixed {B}, pool {} | defeat:goblin-1 | M07/1 |
  | Goblin2 | MonsterSpot · fixed {O}, pool {C} | defeat:goblin-2 | M07/2 |
  | RuongChu | ChestSpot · Letter | open:ruong-chu | M07/0 |
  | RuongOn1–3 | ChestSpot · Review rank 0/1/2 | open:ruong-on-1…3 | M07/0 |
  | CuaHam | DungeonGateSpot · "D1 · Hầm Rễ Cây", "M08 · Thử thách thứ nhất", Lv 4, "100 coin · 300 EXP", "Ấn Đất", "F, OPEN, A/T" → điểm đến trong hầm | enter:d1 | M08/0 |
  | CuaRune | DoorSpot Sequence · `{F, OPEN}` | open:cua-rune | M08/1 |
  | PhongCapAT | DoorSpot Choices · PhongCap_AT | open:phong-cap-at | M08/2 |
  | AnDat | ChestSpot Fixed OPEN, thưởng 300 EXP + 100 coin | seal:an-dat | M08/3 |
  | CongVeLang | DungeonGateSpot `warn = false` → cạnh cửa hầm | exit:d1 | M08/1 |
  | *Việc phụ* GoblinLangThang | MonsterSpot · pool {F, H, P}, respawnDaily | defeat:goblin-lang-thang | M07/0 |
  | *Việc phụ* RuongAn | ChestSpot · Letter (lâu đài) | open:ruong-an | M05/0 |
  | *Việc phụ* BoRe | MonsterSpot · pool {E, N}, respawnDaily (hầm) | defeat:bo-re | M08/1 |

  - Hội thoại (giọng kịch bản; `TeachContext` khi thẻ chưa học):
    - `LeChonKeVi` (Quan chủ lễ): "“Lễ Chọn Kế Vị bắt đầu! Hoàng tử út Pim… hạng 50 trên 50. Chào các vị đi chứ?”" — HELLO "“Kính chào các vị”", toast "Hạng 50/50 · Pim đứng chót bảng".
    - `PhapSuLam`: (0) "“Ta là Lam. Người ta bảo cháu không học nổi chữ nào… Chào ta xem.”" — HELLO → 1; (1) "“Học Viện dạy chữ cái bằng tay. Cháu muốn học chứ?”" — YES "“Cháu muốn ạ”", toast "Pháp sư Lam: “Vào Học Viện, bắt đầu từ chữ B.”".
    - `BaVu_BiVay`: "“Pim! Goblin chặn đường bà rồi. Lúc nào bí quá, ký STUCK — ‘cháu bị kẹt’ — là có gợi ý.”" (TeachContext "Bà Vú dạy STUCK: ký khi bí để mở gợi ý.") — STUCK "“Cháu bị kẹt”", toast "Bà Vú: “Giỏi! Giờ đuổi bọn goblin đi!”".
    - `PhongCap_AT` (NpcName "Phòng cặp dễ nhầm"): "Hai cánh cửa khắc A và T. Trên tường: “Ngón cái dựng ngoài nắm tay mới là lối ra.”" — A "Cửa A" (kết thúc); T "Cửa T" `NextLine 0`, toast "Cửa T đứng im. Sai cửa rồi!"; STUCK "“Bí quá, gợi ý đi”" `HintSign A`, `NextLine 0`.

- [ ] **Step 1:** Implement các file trên; `game-test.sh` → COMPILE OK, PASS.
- [ ] **Step 2:** Trong Unity: `Build Popup_Academy` (nếu chưa), `Build Chapter 0–1 Content`, `Build Game Scene`; `read_console` không lỗi; console in toạ độ từng điểm mới.
- [ ] **Step 3:** Mở `Map.unity` + `Chapter01_Content.unity` (multi-scene), chụp Scene view thấy khung vùng + điểm; gửi người dùng.
- [ ] **Step 4:** Liệt kê file đã đổi (code + asset + 2 scene).

---

### Task 10: Validator nội dung

**Files:**
- Create: `Game/Validation/ContentSnapshot.cs`, `ContentValidator.cs`, `Game/Editor/ContentValidatorMenu.cs`
- Modify: `Interactable.cs` và các spot (khai báo ký hiệu/event cho validator)
- Test: `ContentValidatorTests.cs` (thuần), `ContentValidatorUnityTests.cs` (`[Category("UnityOnly")]`, mở scene thật)

**Interfaces:**
- Produces:
  - `readonly struct SignRef { string Sign; string Fallback; bool Optional; }` (`Optional` = pool của quái/Học Viện: thiếu chỉ là warning).
  - `virtual IEnumerable<SignRef> Interactable.SignRefs()` (mặc định rỗng); `virtual IEnumerable<string> Interactable.RaisedEvents()` (mặc định `{EventId}`; `NpcSpot`/`DoorSpot` thêm `RaiseEvent` của các choice).
  - `sealed class SpotInfo { string Name; string Type; string EventId; Vector2 Position; List<SignRef> Signs; List<string> Raises; }`, `sealed class ContentSnapshot { List<QuestData> Quests; List<SpotInfo> Spots; List<(RegionData, Rect)> Areas; SignCatalog Catalog; List<Vector2> Destinations; }`
  - `enum IssueLevel { Error, Warning }`, `sealed class ContentIssue { IssueLevel Level; string Where; string Message; }`
  - `static List<ContentIssue> ContentValidator.Validate(ContentSnapshot s)` — luật: (1) `SignRef` không `Resolve` được → Error (Warning nếu `Optional`); (2) `CompleteOn` trống hoặc không thuộc {mọi `Raises`} ∪ {`book:open`, `station:done`} ∪ {`learn:{G}` với G usable} ∪ {`enter:{regionId}`} → Error; (3) `EventId` trùng giữa hai spot → Error; (4) Id quest trùng, hoặc chuỗi `NextId` vòng → Error; (5) spot hay điểm đến nằm ngoài mọi vùng → Warning.
  - Menu `Tools/SignQuest/Validate Content`: mở content scene additive (nếu chưa mở), dựng snapshot, in từng issue (`LogError`/`LogWarning`), dòng cuối `"[Validate] N lỗi, M cảnh báo"`.
- [ ] **Step 1: Test** `ContentValidatorTests`: mỗi luật một test với nội dung lỗi cố ý (`UnusableSignNoFallback_Error`, `OptionalPoolSign_Warning`, `CompleteOnNobodyRaises_Error`, `LearnEventOfUsableSign_Ok`, `DuplicateEventId_Error`, `QuestCycle_Error`, `SpotOutsideRegions_Warning`), và `CleanContent_NoIssues`.
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5:** `ContentValidatorUnityTests.RealContent_NoErrors` (Unity Test Runner qua UnityMCP `run_tests`) → PASS; chạy menu → `0 lỗi`.
- [ ] **Step 6:** Liệt kê file đã đổi.

---

### Task 11: Play check S0 → hết M08, review cuối

- [ ] **Step 1:** Xoá `save.json` (New Game). Play `Game.unity` bằng F5 (Editor focus, `AppActivate` trước mỗi lệnh MCP), chụp ảnh mỗi bước vào scratchpad: M01–M03 như cũ → nói chuyện lính gác **trước** M04 → lời nhắc, cổng không mở → M04 lính gác OPEN → lính ẩn, banner "Lâu Đài Bình Minh" lần đầu vào → Lễ Chọn Kế Vị (toast hạng 50/50) → M05 Pháp sư Lam → Học Viện học B, C, L, I; mở một chữ ở Ôn lại (không có coin/EXP) → M06 Đền: C → YES → `save.json` có mặt → M07 Bà Vú dạy STUCK → goblin 1 (B) → goblin 2 (O, dạy tại trận) → Rương Chữ, 3 Rương Ôn → `Game.NewDay()` (qua `execute_code`) → Rương Ôn mở lại được → M08 cửa hầm (cảnh báo vàng nếu thiếu Lv) → cửa rune F, OPEN → phòng A/T (STUCK hiện gợi ý mức 3 phân biệt A/T; chọn T thì không mở) → Ấn Đất → Sổ.
- [ ] **Step 2:** Kiểm từng mục Review Focus 1–2: đi bộ làng ↔ lâu đài ↔ bìa làng, tên vùng trên HUD đổi đúng, đi ra ngoài các vùng → banner "Chương 2 — chưa mở" một lần, Pim vẫn đi tiếp được; sau dịch chuyển vào/ra hầm Pim đứng đúng tầng; Esc ở Đền/hầm/cửa rune/Học Viện; sau mọi lần đóng popup `Time.timeScale == 1`, `GameplayInput.Blocked == false` (đọc bằng `execute_code`). Thoát Play, vào lại: Pim ở Đền, quest và Sổ khôi phục; `learning_log.jsonl` có `source` `academy`, `shrine`, `door`, `gate`, `book`.
- [ ] **Step 3:** Ghi lỗi tìm được, sửa (mỗi lỗi có test nếu thuộc phần thuần), chạy lại `game-test.sh` + Unity Test Runner.
- [ ] **Step 4:** Review cuối: một reviewer (model mạnh nhất) đọc toàn bộ thay đổi của kế hoạch 2 theo spec + kế hoạch này; sửa các lỗi được xác nhận.
- [ ] **Step 5:** Nhắc người dùng thử ký thật bằng webcam các cảnh 4–8 (OPEN, HELLO, YES, B, C, L, I, STUCK, O, F, A/T). Liệt kê toàn bộ file đã đổi của kế hoạch 2, chia nhóm: đề nghị commit / chỉ local (`ProjectSettings/EditorBuildSettings.asset`, `Tools~/…`).

---

## Sau kế hoạch này

- **Xoá Demo** (đã dời khỏi kế hoạch này theo yêu cầu người dùng): chỉ làm sau buổi tổng duyệt bằng ký thật mà `Game.unity` chạy trọn kịch bản. Việc cần làm: xoá `Assets/_GAME/Demo/`, `Scenes/Demo.unity`, `UI/Editor/DemoSceneBuilder.cs`; bỏ ref `SignQuest.Demo` trong `SignQuest.Game.Editor.asmdef` và `SignQuest.UI.Editor.asmdef`; bỏ phần đọc `DemoSigns` trong `SignSeed.cs` (9 ký hiệu đó đã có văn bản trong asset); bỏ biên dịch Demo trong `Tools~/EditModeTests/game-test.sh`; Build Settings để `Game.unity` đứng đầu (local).
- Kế hoạch 3: `SignQuest.Game.DemoTools` — preset S0–S3 (`SavePreset`: Sổ, chỉ số từng ký hiệu, level, quest + bước, vị trí), `Ctrl+1…9`, F5/F6 chuyển khỏi `Game.cs`, F7 = `Game.NewDay()`, F8 mở thư mục log, `ISignQueueOverride` (goblin ra B rồi O, Rương Chữ ra chữ đã chắc); cập nhật tài liệu kịch bản (tên hàm, phím, toạ độ mới, vị trí hầm).
