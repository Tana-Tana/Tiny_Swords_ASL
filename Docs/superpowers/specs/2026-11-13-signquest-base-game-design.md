# SignQuest base game — Design Spec

**Ngày:** 2026-11-13
**Trạng thái:** Chờ review
**Hạn:** buổi bảo vệ trước hội đồng khoảng 2026-12-13 (≈ 1 tháng). Tuần cuối dành cho tổng duyệt và viết báo cáo.
**Phạm vi:** Thay `Demo.unity` (một controller 971 dòng ôm toàn bộ quest) bằng một bộ khung game thật. Kịch bản `Docs/SignQuest — Kịch bản demo trước hội đồng.md` (Chương 0–1, M01–M08, cảnh 0–9) trở thành **nội dung** chạy trên bộ khung đó.

---

## 1. Ý định

- Chạy **đủ kịch bản demo**, không cắt cảnh.
- Thêm ký hiệu mới (model train lại có thêm từ, thêm video) hoặc thêm cảnh mới **không phải sửa lõi game**.
- Nội dung (NPC, rương, quái, cửa, quest) do người không code (Tân) thêm được trong Unity Inspector.
- Không còn file "demo" khổng lồ: mỗi hệ thống một chỗ, file ngắn, test được.
- Thể loại: **phiêu lưu nhập vai nhẹ** (kiểu Zelda đời đầu / Pokémon). Thế giới chia vùng, quest chính dắt người chơi từ vùng này sang vùng khác, việc phụ rải khắp vùng để ôn. **Ký hiệu là chìa khoá:** học thêm ký hiệu thì mở thêm bản đồ, nên học trở thành động lực khám phá. Thế giới **mở dần** (người dùng chọn): cầu/cổng sang vùng mới khoá bằng ký hiệu của quest chính.
- Giữ nguyên map hiện tại và các hướng dẫn lần đầu (coach marks, mũi tên) — người dùng thấy đã ổn.

## 2. Mục tiêu, phi mục tiêu, phản mục tiêu

**Mục tiêu**
- Danh mục ký hiệu dạng dữ liệu, đồng bộ từ model và thư mục video, có cảnh báo khi thiếu thông tin.
- Các hệ thống chung: tiến trình + Sổ, save, log học, bộ chọn ký hiệu (học mới / ôn), quest, điểm tương tác.
- Đổ nội dung cảnh 0–9 của kịch bản bằng asset và component, không viết code riêng cho từng cảnh (trừ các *loại* điểm tương tác mới).
- Lớp "chỉ dành cho buổi demo" (save S0–S3, phím nhảy cảnh, ép kết quả, ép thứ tự ký hiệu) tách riêng, bật/tắt được.

**Phi mục tiêu**
- Không làm Chương 2 trở đi, boss D6, nhiều slot save, cửa hàng.
- Không viết lại pipeline AI (Sentis/GPU), không train lại model.
- Không làm tool dạng node graph hay dùng Yarn Spinner (xem §4).
- Góc Tranh chỉ làm nếu còn thời gian (§9, P2); kịch bản ghi nó là tuỳ chọn.

**Phản mục tiêu (làm được nhưng vẫn coi là thất bại)**
- Logic game gọi tên ký hiệu cụ thể trong code (`if (glyph == "HELLO")`). Ký hiệu chỉ xuất hiện trong asset nội dung.
- Buổi demo chỉ chạy được nhờ phím debug: luồng chính phải chơi được bằng ký thật từ S0 tới cuối M08.
- Phá `Demo.unity` trước khi scene mới thay được nó (§10).
- Sửa `Map.unity` / prefab map của Tân theo cách gây xung đột git với Tân.
- Còn ngẫu nhiên trong lúc demo (kịch bản: "không để random quyết định").

## 3. Ràng buộc (từ code hiện tại)

- **Giữ nguyên, dùng lại:** `ASL.Runtime` (recognizer, server, webcam), toàn bộ `SignQuest.UI` (popup, builder, `UIScreenStack`, `Toast`, `KeyPrompt`), `SignInputService.Expect/Release`, `PopupSignLink`, `SignInputApply`, `LearnSignGate`, `SignVideoLibrary`, `SignScoreTiers` (Pass 60 / Strong / Perfect 90), `GameplayInput.Blocked`.
- **Màn hình UI đã có:** HUD_Explore, KeyPrompt, Toast, Popup_Encounter (quái/rương), Popup_LearnSign, Popup_Dialogue, Popup_SignBook (tab Chữ/Từ/Cần ôn), Popup_Practice, Banner_NewArea, Popup_Shrine, Popup_DungeonWarning. **Chưa có:** bảng bài học Học Viện (Mới / Ôn lại), Góc Tranh.
- **Model:** words_v4 có 100 từ + NONE (`ASLServer~/models/words_v4/labels.json`, có trường `tier`); alphabet 26 chữ + del/nothing/space (`ASLServer~/labels/alphabet.json`). 128 video trong `Assets/_GAME/Gameplay/Runtime/Videos`. Mọi ký hiệu của kịch bản (lõi và mở rộng) đều có trong model và có video.
- **Map:** sinh tự động (`TinySwordsMap.prefab`), có 1 Castle_Purple, 1 Tower, ~8 nhà, 3 Barracks, 4 Monastery, 11 MonsterArea, **không có hầm**. Toạ độ trong kịch bản ((30, 38)…) không khớp map này; Pim xuất phát gần (20, −8).
- **Assembly:** `SignKind` và các model popup nằm trong `SignQuest.UI`; `SignQuest.Gameplay` không tham chiếu gì. Code mới cần thấy cả UI lẫn ASL, nên ở assembly mới (§5).
- **Hiệu năng:** đo gần nhất ~12 fps (Editor), nhận diện từ có lúc 6–7 fps; checklist kịch bản đòi ≥ 20 fps. Không thuộc thiết kế này, nhưng nằm trong kế hoạch tuần 3 (đo trên bản build).
- Unity 6000.3.7f1, Input System 1.18, UGUI. Builder Editor sinh prefab/scene (`Tools/SignQuest/...`).

## 4. Các cách đã cân nhắc

| Cách | Mô tả | Đánh đổi | Kết quả |
|---|---|---|---|
| **1. Điểm tương tác trên map + quest là danh sách bước** | Component đặt lên object (NPC, Rương, Quái…), điền trong Inspector; quest là asset liệt kê bước | Cảnh có logic lạ cần thêm *loại* component bằng code, nhưng dùng lại được | **Được chọn** (người dùng chọn) |
| 2. Yarn Spinner cho hội thoại + lệnh | Kịch bản dạng chữ, gần tài liệu demo | Thêm thư viện, học cú pháp; rương/quái vẫn cần cách 1 → hai hệ thống | Loại; có thể ghép sau nếu hội thoại dài ra |
| 3. Một bảng kịch bản tuyến tính | Một asset liệt kê M01→M08 như dòng thời gian | Game thành "tàu trên ray", không đi lại tự do, không quay lại rương ôn | Loại |

Người dùng cũng chọn: nội dung thêm bằng Unity Inspector, không cần code (thay vì mỗi cảnh một class C#).

## 5. Kiến trúc

```
ASL.Runtime ◄── SignQuest.Gameplay ◄── SignQuest.UI ◄── SignQuest.Game ◄── SignQuest.Game.Editor
 (AI, không đổi)  (ISignBook, input lock) (popup, không đổi)   (MỚI: khung game)    (MỚI: sync, validate)
                                                              ▲
                                                SignQuest.Game.DemoTools (MỚI: lớp chỉ dành cho demo)
```

`SignQuest.Game` (thư mục `Assets/_GAME/Game/`) chia theo hệ thống:

| Thư mục | Nội dung |
|---|---|
| `Signs/` | `SignDefinition`, `SignCatalog` (§6) |
| `Progress/` | `PlayerProgress`, `SignStats`, `SaveService`, `LearningLog` (§7) |
| `Review/` | `SignQueue` — mọi luật chọn ký hiệu (§8) |
| `Quests/` | `QuestDefinition`, `QuestLog`, `GameEvents` (§9.1) |
| `World/` | Các loại điểm tương tác + `InteractionController` (tìm điểm gần nhất, KeyPrompt, phím E) + `QuestGuide` (mũi tên, từ `DemoGuide`) (§9.2) |
| `Flows/` | Mỗi popup một "flow" bọc `PopupSignLink` + xử lý lượt ký: `LessonFlow`, `DialogueFlow`, `EncounterFlow`, `PracticeFlow`, `BookFlow`, `ShrineFlow`, `DungeonGateFlow`, `AcademyFlow` — tách từ `DemoGameController` |
| `Game.cs` | Điểm vào: tạo service, nạp save, nạp map + scene nội dung, nối HUD |

Nguyên tắc: điểm tương tác **không** gọi popup trực tiếp; nó gọi flow (`EncounterFlow.Run(request, onDone)`), flow lo popup + AI + ghi tiến trình. Nhờ vậy rương, cửa rune, rương ôn dùng chung `EncounterFlow`.

**Scene:**
- `Game.unity` — hệ thống + UI + `SignInput` prefab (thay `Demo.unity`).
- `Map.unity` — của Tân, nạp additive, không sửa (như Demo hiện nay).
- `Chapter01_Content.unity` — các điểm tương tác của Chương 0–1, nạp additive. Tân mở cùng `Map.unity` (multi-scene editing) để đặt điểm đúng chỗ, mà không đụng file map → không xung đột git.

## 6. Danh mục ký hiệu

**`SignDefinition` (ScriptableObject, một asset mỗi ký hiệu)**, ở `Assets/_GAME/Signs/Catalog/`:
- `Glyph`, `Kind` (Letter/Word), `Meaning` (tiếng Việt).
- `Handshape`, `Location`, `Movement` (văn bản cách ký, chuyển từ `DemoSigns`).
- `Hints[3]` — tuỳ chọn; trống thì sinh như `DemoSigns.Hint` hiện tại (mức 1 hình tay, mức 2 vị trí + chuyển động, mức 3 phân biệt với ký hiệu hay nhầm).
- `Confusables` — danh sách {ký hiệu, mẹo phân biệt} (thay `ConfusableGlyph/Note`; một ký hiệu có thể nhầm với nhiều cái, ví dụ A ↔ T, S, E).
- `Video` — lấy qua `SignVideoLibrary` như hiện nay (không nhân đôi dữ liệu).
- `Tier` — Core / Extension (lấy từ `tier` trong labels.json, sửa tay được).
- `EnabledInGame` — công tắc "bật từ mở rộng" mà checklist tổng duyệt cần ("dưới 9/10 thì tắt ở phía game").
- `ModelSupported` — chỉ do sync ghi.

**`SignCatalog` (ScriptableObject)**: danh sách định nghĩa, tra theo glyph, `IsUsable(glyph)` = có định nghĩa ∧ `ModelSupported` ∧ `EnabledInGame`.

**Sync (menu `Tools/SignQuest/Sync Sign Catalog`)**:
1. Đọc labels.json của words + alphabet.json (bỏ `NONE`, `del`, `nothing`, `space`).
2. Tạo `SignDefinition` cho nhãn mới, đặt `ModelSupported`; nhãn biến mất khỏi model → `ModelSupported = false` (không xoá asset).
3. Chạy lại `SignVideoLibraryBuilder` để nhận video mới.
4. In bảng thiếu sót: không video, không cách ký, không nghĩa tiếng Việt.

**Quy tắc khi một ký hiệu không dùng được** (`IsUsable` = false):
- `SignQueue` không bao giờ chọn nó.
- Nội dung nào trỏ tới nó thì dùng `FallbackSign` của nội dung đó (đúng ý kịch bản: "nếu từ mở rộng tắt, lời thoại NPC vẫn chạy bằng từ lõi").
- Validator Editor (§9.4) báo lỗi nếu nội dung trỏ tới ký hiệu không dùng được mà không có fallback.

## 7. Tiến trình, save, log

**`PlayerProgress`** — nâng cấp từ `DemoProgress`, giữ nguyên `SignStats` (Attempts, Correct, Recent 10, Confusions, LearnedAt/Order), medal (`MedalSteps`), `Weakest`, `ReviewTag`, `Reward`/level. Thêm:
- `Quest` (id quest hiện tại + chỉ số bước), `Flags` (tập chuỗi: `chest:ruong-tap-su:opened`, `goblin-1:defeated`, …), `LastLoginDate`, `ReviewChestDay`.
- `LastAttemptAt` mỗi ký hiệu (cho luật "đến hạn" ở §8).
- `ToSaveData()` / `FromSaveData()` (JSON qua `JsonUtility`, kiểu dữ liệu phẳng).

**`SaveService`**: một file `persistentDataPath/SignQuest/save.json`. Ghi khi ký YES ở Đền (đúng kịch bản: "Đền chỉ lưu tiến trình, không lưu vị trí"). Nạp: vào game ở điểm hồi sinh của Đền cuối cùng (hoặc nhà Bà Vú nếu chưa lưu). Có "New Game" xoá save.

**`LearningLog`**: tách khỏi save, ghi liên tục như hiện nay, nhưng **một file theo người chơi** (`learning_log.jsonl`, nối thêm) thay vì một file mỗi lần chạy, để log của lần chơi trước còn dùng được. Thêm trường `quest`, `source` (npc/chest/monster/station/academy/door). Định dạng dòng giữ tương thích với file hiện tại.

## 8. Bộ chọn ký hiệu — `SignQueue`

Gom mọi luật đang rải trong `DemoGameController` về một class thuần (không MonoBehaviour), có test. Kịch bản lời dẫn cảnh 6 nhắc `pickEncounterSign`, nên đặt đúng tên này để lời dẫn đúng với code:

- `PickEncounterSign(kind, context) → (glyph, reason)` — cho quái: ưu tiên ký hiệu **đến hạn ôn** → **hay sai/hay nhầm** → **chưa học** (sẽ được dạy tại trận qua `LearnSignGate`). `reason` là nhãn hiện trên thẻ: "ĐẾN HẠN", "HAY NHẦM C · đúng 2/5", "CHỮ MỚI".
- `PickChestSign(mode)` — Rương Chữ: một chữ đã chắc; Rương Ôn: ký hiệu yếu nhất.
- `BuildStationPlan()` — 1 khởi động + 2 điểm yếu + 2 kiểm tra nhanh, như hiện tại nhưng **xác định**: tie-break theo thứ tự học, không `Random`.
- `NextNewSign(lessonSet)` — ký hiệu chưa học kế tiếp trong một bộ bài (Học Viện).
- **"Đến hạn":** đã học, và `LastAttemptAt` cách đây ≥ ngưỡng (mặc định 1 ngày chơi; trong demo dùng phím "login mới" để sang ngày). Luật if/else trên log, đúng lời dẫn cảnh 7: "không cần thêm AI".
- Chỉ trả về ký hiệu có `SignCatalog.IsUsable`.
- **Ép thứ tự:** `SignQueue` nhận một `ISignQueueOverride` tuỳ chọn (hàng đợi glyph cho từng ngữ cảnh). Chỉ lớp DemoTools cài nó (§11).

## 9. Nội dung

### 9.0 Vùng và mở dần

**`RegionDefinition` (ScriptableObject)**: `Id`, tên hiển thị ("Làng Khởi Đầu"), `Chapter`, Lv đề nghị, điểm hồi sinh mặc định. Mỗi vùng có một `AreaTrigger` (collider phủ vùng) → Banner_NewArea lần đầu vào, tên vùng trên HUD, cảnh báo khi Lv người chơi thấp hơn Lv đề nghị (dùng `DungeonWarningModel` cho mức lệch). `PlayerProgress` nhớ vùng đã khám phá.

Bố cục Chương 0–1 trên map hiện tại (người dựng chọn đảo cụ thể, Tân duyệt):

```
        [Đảo phía bắc]──cổng rune──[Hầm D1]          Chương 1 · M08
              │
   [Lâu đài + Học Viện]                              Chương 1 · M04–M05
              │ cổng cầu
 [Bìa làng: goblin] ── [LÀNG KHỞI ĐẦU] ── đảo nhỏ: rương ẩn
      M07                Bà Vú, Trạm, Đền             việc phụ
                         Chương 0 · M01–M03, M06
```

**Mở dần — `GateSpot`:** chặn đường tại chỗ thắt (đầu cầu, cổng) bằng một vật cản có collider: lính gác (prefab Warrior có sẵn), đống đá, cổng gỗ. Điểm này có `RequiredSign` (+ fallback), `OpenWhen` (điều kiện quest, ví dụ "M03 xong") và `Hint` khi chưa đủ điều kiện ("Lính gác: Pim cần học OPEN ở chỗ Bà Vú trước đã"). Ký đúng (qua EncounterFlow, kiểu Chest) → vật cản biến mất, ghi flag, phát `EventId`. Một cổng đã mở thì luôn mở (lưu trong save). Chỗ map có nhiều lối vào một vùng thì đặt cổng ở mỗi lối; nếu không chặn kín được bằng vài vật cản, người dựng báo lại thay vì sửa tilemap của Tân.

Vùng ngoài Chương 0–1 bị khoá bằng cổng chưa có điều kiện mở ("Đường này chưa thông — Chương 2"), để người chơi không lạc khỏi kịch bản.

### 9.1 Quest

Hai loại: **chính** (M01–M08, nối nhau, dạy ký hiệu mới, mở cổng) và **phụ** (tuỳ chọn, làm lại được: rương ẩn, quái lang thang, Rương Ôn, lượt Trạm). Tracker trên HUD hiện quest chính; việc phụ hiện một dòng nhỏ khi người chơi đang ở gần.

**`QuestDefinition` (ScriptableObject)**: `Id` (M01), `Type` (Main/Side), `Chapter`, `Region`, `Title`, `NextQuest`, `Steps[]`. Mỗi bước có:
- `Text` hiện trên quest tracker ("Mở Rương Tập Sự (OPEN)").
- `CompleteOn` — một **event id** dạng chuỗi (`talk:ba-vu`, `open:ruong-tap-su`, `defeat:goblin-1`, `learn:B`, `enter:d1`).
- `OnStart` tuỳ chọn: toast ("Hạng 50/50"), banner khu vực.
- `Reward` tuỳ chọn (EXP, coin).

**`GameEvents`**: `Raise(string id)`. Điểm tương tác và flow phát event; `QuestLog` nghe, chuyển bước, cập nhật HUD tracker, lưu vào `PlayerProgress.Quest`.

**`QuestGuide`** (từ `DemoGuide`): mũi tên chỉ tới điểm tương tác có `EventId` trùng `CompleteOn` của bước hiện tại. Không còn chuỗi `if` cứng như `UpdateGuide()`.

### 9.2 Các loại điểm tương tác

Base `Interactable`: `DisplayName`, `PromptAction`, `Radius`, `EventId`, `ActiveWhen` (điều kiện quest: "từ M03 bước 1", hoặc flag), `HiddenWhen` (flag, ví dụ goblin đã thua).

| Component | Cấu hình trong Inspector | Flow | Cảnh kịch bản |
|---|---|---|---|
| `NpcSpot` | `DialogueAsset` | DialogueFlow | Bà Vú, dân làng, Pháp sư Lam, Trưởng làng (1, 2, 4, 6) |
| `ChestSpot` | Khoá: `Fixed` (sign + fallback) / `Letter` (SignQueue) / `Review` (yếu nhất, hồi mỗi ngày); `ThankSign` tuỳ chọn; thưởng | EncounterFlow (Chest) | Rương Tập Sự (3), Rương Chữ, Rương Ôn (7) |
| `MonsterSpot` | HP, sát thương, giây mỗi đòn, Lv; nguồn ký hiệu: danh sách cố định hoặc `PickEncounterSign`; dạy tại trận khi chưa học | EncounterFlow (Monster) | Goblin 1, 2 (6) |
| `DoorSpot` | `Signs[]` ký theo thứ tự (F rồi OPEN); hoặc `Choices[]` + đáp án (phòng A/T: thẻ hai lựa chọn, xác minh trên tập 2 ứng viên) | EncounterFlow / DialogueFlow | Cổng lâu đài (4), cửa rune, phòng cặp dễ nhầm (8) |
| `StationSpot` | — | PracticeFlow | Trạm Luyện Tập (3) |
| `ShrineSpot` | ký hiệu kích hoạt (C), điểm hồi sinh | ShrineFlow (`Popup_Shrine`, YES = lưu) | Đền Ghi Nhớ (5) |
| `AcademySpot` | `LessonSet` (B, C, L, I) | AcademyFlow (**popup mới** `Popup_Academy`: Mới / Ôn lại; ôn lại không có thưởng) | Học Viện (4) |
| `DungeonGateSpot` | Lv đề nghị, điểm đến | DungeonGateFlow (`Popup_DungeonWarning`, YES vào) | Cửa hầm D1 (8) |
| `GateSpot` | vật cản, `RequiredSign`, `OpenWhen`, lời nhắc khi chưa đủ điều kiện | EncounterFlow (Chest) | cổng cầu giữa các vùng (§9.0) |
| `AreaTrigger` | `RegionDefinition` | Banner_NewArea + HUD + cảnh báo Lv | vào vùng mới |
| `PictureCornerSpot` | (P2) | popup mới | Góc Tranh (3), chỉ khi còn thời gian |

**`DialogueAsset` (ScriptableObject)**: tên NPC, chân dung, thẻ giới thiệu lần gặp đầu, danh sách `Line`. Mỗi line: lời thoại, `Choices[]` {sign, fallback sign, nghĩa hiển thị, line kế tiếp hoặc kết thúc, event phát ra, thưởng}. Lựa chọn chưa học thì `LearnSignGate` dạy trước (hành vi hiện tại của `OnDialoguePicked`). Ký sai trong hội thoại dùng **gợi ý tăng dần** giống rương/quái (kịch bản cảnh 2; hiện chỉ có toast) và gợi ý mức 2 phát video 0,5x.

### 9.3 Nội dung Chương 0–1

Chuyển kịch bản cảnh 0–9 thành: 8 `QuestDefinition` (M01–M08), các `DialogueAsset`, và điểm tương tác đặt trong `Chapter01_Content.unity`. Thứ tự ký hiệu theo bảng "Thứ tự học ký hiệu" của kịch bản: B, C, L, I ở Học Viện; O dạy ở goblin 2; A, E, T, N ở Trạm/D1; STUCK ở M07; THANK-YOU ngay sau Rương Tập Sự.

Ngoài các điểm của kịch bản, mỗi vùng có vài việc phụ (quái lang thang lấy ký hiệu từ `PickEncounterSign`, rương ẩn ở đảo nhỏ) để thưởng cho người chịu khám phá.

**Ai đặt nội dung:** người dựng đặt toàn bộ, bằng một builder Editor sinh `Chapter01_Content.unity` (giống cách `DemoSceneBuilder` đang làm), bám các công trình có sẵn trên map (lâu đài = Castle_Purple, Học Viện = một Monastery, Trạm = Barracks_Red như hiện nay, quái ở các MonsterArea). Tân duyệt và kéo lại vị trí trong scene nội dung. Sau khi Tân đã chỉnh tay, không chạy lại builder đè lên (builder chỉ dùng lần đầu, hoặc có cờ "chỉ thêm cái còn thiếu"). **Hầm D1:** map chưa có hầm; dùng một vùng tách biệt của map hiện tại (ví dụ một đảo có MonsterArea), cửa hầm dịch chuyển Pim tới đó. Tân có thể thay bằng map hầm thật sau mà không đổi nội dung.

### 9.4 Validator

Menu `Tools/SignQuest/Validate Content`: duyệt mọi `QuestDefinition`, `DialogueAsset`, điểm tương tác trong scene nội dung; báo ký hiệu không dùng được thiếu fallback, `CompleteOn` không có điểm nào phát, `EventId` trùng nhau, quest nối vòng. Chạy cả trong EditMode test để CI/terminal bắt được.

## 10. Chuyển từ Demo

- Logic tái dùng đi từ `DemoGameController` vào các flow (§5); `DemoProgress` → `PlayerProgress`; `DemoSigns` → asset `SignDefinition` (sync đọc văn bản cũ một lần); `DemoGuide`, `DemoCoach`, `DemoWorldLabel` → `World/` (giữ hành vi).
- `Demo.unity` giữ chạy được cho tới khi `Game.unity` chơi trọn M01–M03 bằng ký thật; sau đó xoá `Assets/_GAME/Demo/` và builder demo, Build Settings trỏ `Game.unity`.
- Coach marks hướng dẫn lần đầu (intro, bài học đầu) giữ nguyên, nhớ "đã xem" trong save.

## 11. Lớp demo (`SignQuest.Game.DemoTools`)

Một component `DemoDirector` trong `Game.unity`, tắt được bằng một checkbox (và tự tắt ở bản build không bật define `SIGNQUEST_DEMO`). Game không tham chiếu lớp này.

- **Preset S0–S3** (ScriptableObject `SavePreset`): Sổ, chỉ số từng ký hiệu (để HELLO và O "yếu" như kịch bản), level/EXP, quest + bước, vị trí Pim. Nạp = thay `PlayerProgress` + dịch chuyển.
- **Phím** (đề xuất, sửa lại bảng trong kịch bản cho khớp):
  - `Ctrl+1…9` nhảy tới cảnh 1–9 (mỗi cảnh = một preset + vị trí).
  - `F5` / `F6` ép đúng / sai trên popup đang chờ ký (giữ như hiện tại, đi qua đúng handler của model).
  - `F7` "login mới" (sang ngày: Rương Ôn hồi, ký hiệu đến hạn).
  - `F8` mở thư mục log học. `F1` bảng phím, `F2` bảng debug (giữ).
  - Vào trận bằng `E` như mọi điểm tương tác khác (kịch bản ghi F, sửa kịch bản).
- **Ép thứ tự:** cài `ISignQueueOverride` để goblin ra B rồi O, Rương Chữ ra một chữ đã chắc.

## 12. Kiểm thử

- EditMode test cho phần thuần: parse labels + sync (thêm/bớt nhãn), `SignCatalog.IsUsable` + fallback, `SignQueue` (từng luật, xác định, có override), `QuestLog` chuyển bước, save round-trip, `LearningLog` định dạng dòng, validator với nội dung lỗi cố ý.
- Chạy được ngoài Unity bằng `Tools~/EditModeTests/run.sh` như các test hiện có.
- Play check: chơi S0 → hết M08 bằng F5 (luồng), rồi bằng ký thật từng cảnh; mỗi preset S1–S3 nạp đúng.

## 13. Lịch (≈ 4,5 tuần tới 2026-12-13)

| Tuần | Việc | Kết thúc khi |
|---|---|---|
| 1 (13–20/11) | Catalog + sync, PlayerProgress/save/log, SignQueue, quest core, tách flows, `Game.unity` | M01–M03 chơi được trong `Game.unity` ngang Demo hiện tại |
| 2 (21–28/11) | Vùng + cổng mở dần, các điểm tương tác còn lại, `Popup_Academy`, Đền, cửa hầm, cửa rune, phòng A/T, rương chữ/ôn; đổ nội dung M04–M08 + việc phụ; validator; Tân duyệt vị trí | Chơi S0 → hết M08 bằng F5; xoá Demo |
| 3 (29/11–5/12) | DemoTools (preset, phím, override), cập nhật tài liệu kịch bản, đo fps trên bản build, sửa lỗi tổng duyệt; Góc Tranh nếu còn thời gian | Tổng duyệt trọn kịch bản bằng ký thật trên laptop demo |
| 4 (6–13/12) | Đóng băng code, chỉ sửa lỗi; viết báo cáo; quay video dự phòng | — |

## 14. Để lại cho người dựng

- Tên class/field cụ thể ngoài các tên đã nêu; cách vẽ Inspector (custom editor hay mặc định).
- Bố cục `Popup_Academy` (theo pattern builder hiện có, dùng lại SignBookCard nếu hợp).
- Vị trí cụ thể từng điểm tương tác, đảo nào là vùng nào, chỗ đặt cổng (đề xuất rồi để Tân duyệt).
- Số lượng và loại việc phụ mỗi vùng (vài cái là đủ cho demo).
- Ngưỡng "đến hạn" và trọng số giữa các luật trong `SignQueue`, miễn đúng thứ tự ưu tiên ở §8 và xác định.
- Dữ liệu nội dung ngoài lời thoại kịch bản (lời thoại dân làng, Trưởng làng) viết theo giọng kịch bản.
