# SignQuest — Hiệu ứng phản hồi đúng/sai và chuyển lượt (Phần 1) — Design Spec

**Ngày:** 2026-12-18
**Trạng thái:** Chờ review
**Hạn:** buổi bảo vệ trước hội đồng. Đây là phần 1 trong 4 phần hiệu ứng, làm theo thứ tự: (1) phản hồi đúng/sai + chuyển lượt, (2) phần thưởng + rương, (3) hội thoại, (4) không khí map (khung camera, mây, âm thanh).
**Nhánh:** `base-game-plan2`. Không tự commit (người dùng tự commit).

---

## 1. Ý định

Khi người chơi ký trước camera, hiện game chưa cho biết rõ là đúng hay sai. Kết quả chỉ nằm ở một Toast, một dòng nhận xét và chấm √ nhỏ ở góc. Thêm nữa, lúc đề bài đổi (sang lượt đánh mới, mở rương xong chuyển qua "Lời cảm ơn", sang lượt luyện mới) chỉ có chữ trên thẻ thay đổi. Người chơi không nhận ra đã đổi đề nên tiếp tục ký chữ cũ và bị tính sai.

Mục đích: trong buổi bảo vệ, người ký và hội đồng nhìn vào là biết ngay ký đúng hay sai, biết đề vừa đổi sang ký hiệu nào. Phong cách vui, kiểu cartoon: stamp chữ to, emoji, sao.

## 2. Mục tiêu, phi mục tiêu, phản mục tiêu

**Mục tiêu**
- Mỗi lần ký có kết quả (đúng / sai / không chắc) đều có một phản hồi to, rõ, ngay chỗ người chơi đang nhìn (khung camera của popup).
- Mỗi lần đề đổi sang ký hiệu khác có một màn giới thiệu ký hiệu mới thật rõ. Trong lúc đó game không nhận ký, nên động tác cũ không bị tính.
- Trạm Luyện Tập có combo: đếm số lần đúng liên tiếp, câu khen tăng dần, tung hoa ở các mốc.
- Dùng art có sẵn trong project: ảnh emoji, chữ và biểu tượng của Epic Toon FX, font và màu của game.

**Phi mục tiêu** (để các phần sau)
- Hiệu ứng mở rương, kho báu bay ra, EXP/vàng bay lên HUD (phần 2).
- Chữ chạy trong hội thoại và màn ăn mừng làm kỹ khi trả lời đúng để qua câu thoại (phần 3). Phần 1 chỉ cho hội thoại phản hồi đúng/sai cơ bản.
- Khung camera mới, mây, âm thanh nền (phần 4).
- Hạt (particle) Epic Toon FX thật đè lên popup. Phần này để dành cho phần 2.
- Sửa các builder UI hay prefab popup.

**Phản mục tiêu** (chạy được nhưng vẫn là thất bại)
- Hiệu ứng làm tụt fps nhận diện hoặc giật khung camera.
- Hiệu ứng che thẻ ký hiệu hay khung camera lâu tới mức người chơi không thấy đề tiếp theo, hoặc không thấy tay mình khi ký lại.
- Hiệu ứng của lần ký trước còn trên màn hình khi lần ký sau đã có kết quả (chồng lên nhau, khó đọc).
- Chữ tiếng Anh trên popup. Riêng màn đánh goblin vẫn giữ chữ tiếng Anh có sẵn ("PERFECT!", "MISS!").
- Trận đánh goblin bị trùng hiệu ứng: phản hồi mới chồng lên màn trình diễn đòn đánh vốn đã có.

## 3. Cách làm (Approaches)

Mọi popup vẽ trên Canvas **Screen Space Overlay** (`PopupCanvas` order 10). Hạt Epic Toon FX vẽ trong world nên không thể hiện đè lên popup.

| | Cách | Đánh đổi |
|---|---|---|
| **A (chọn)** | Dựng bằng UI. Một canvas Overlay riêng nằm trên popup. Dùng ảnh PNG của Epic Toon FX làm sprite UI, chuyển động bằng DOTween. | Chạy được ở mọi popup, nét, nhẹ, không ảnh hưởng fps nhận diện. Hoa giấy phải giả lập bằng sprite, không đẹp bằng hạt thật. |
| B | Hạt thật qua RenderTexture. Một camera riêng quay hiệu ứng Epic Toon FX rồi hiện bằng RawImage trên popup. | Đẹp nhất. Tốn thêm một camera, hạt cộng sáng hay bị viền đen hoặc bạc màu trên RenderTexture, mất thời gian chỉnh. |
| C | Kết hợp: A cho phản hồi, B cho màn ăn mừng lớn. | Để quyết định ở phần 2. |
| (loại) | Đổi canvas popup sang Screen Space Camera. | Phải sửa mọi builder UI, quá rủi ro khi sát hạn. |

Người dùng chọn **A**. Vấn đề hiện tại là thiếu rõ ràng, không phải thiếu hạt.

## 4. Thiết kế

### 4.1 Vị trí code và lớp hiển thị

- Code mới ở `Assets/_GAME/UI/Runtime/Fx/` trong assembly **`SignQuest.UI`**. Các flow của `SignQuest.Game` và code combat (Assembly-CSharp) đều gọi được.
- **`SignFxLayer`** (MonoBehaviour): tự tạo canvas lần đầu được gọi, giống cách `CombatHud` tạo canvas trong code, không cần builder.
  - Canvas Overlay, `sortingOrder = 18`: trên `PopupCanvas` (10) và `CombatHud_Front` (15), dưới `ToastCanvas` (20).
  - `CanvasScaler` 1920×1080 như các canvas khác.
  - Không chặn raycast.
  - Sống độc lập với popup: popup đóng ngay sau lần ký đúng cuối (bài học đủ 3/3, chọn thẻ ở Đền) thì hiệu ứng vẫn chạy hết.
- **`SignFx`** (API tĩnh, gọi ở mọi nơi; không có layer hay đang thoát game thì không làm gì):
  - `SignFx.Result(SignFxResult r, UIScreen screen)`: phản hồi một lần ký (§4.3).
  - `SignFx.NewSign(string glyph, string meaning, UIScreen screen, Action done)`: giới thiệu ký hiệu mới (§4.4), gọi `done` khi xong.
  - `SignFx.Combo(int streak, UIScreen screen)`: combo (§4.5).
  - `SignFx.Clear()`: xoá ngay mọi hiệu ứng đang chạy.
- **Vị trí hiệu ứng:** giữa khung camera của popup. Lấy `CameraFeedView` đầu tiên đang bật trong `screen`, đổi rect của nó sang toạ độ canvas của layer. Không tìm thấy thì dùng giữa màn hình.
- **Thời gian:** mọi tween dùng `SetUpdate(true)` (thời gian thật), vì trận đánh chạy `timeScale` 0,25.
- **Chống chồng:** một hiệu ứng `Result` mới thì `Kill` hiệu ứng `Result` cũ trước khi chạy. Object tạo một lần rồi dùng lại (pool), không tạo mới mỗi lần ký.

### 4.2 Art

- Copy các PNG cần dùng từ `Assets/Epic Toon FX/Textures/{Emojis,Text,Symbols}` sang `Assets/_GAME/UI/Sprites/Fx/`, import dạng Sprite **Single** (dùng `UIAssetSetup.ConfigureSprite`, vì PNG mới trong project tự import dạng Multiple). Không sửa file gốc của Epic Toon FX, vì các material hạt đang dùng chúng.
- Danh sách tối thiểu:
  - Emoji: `happy`, `bigsmile`, `cool`, `starstruck`, `sad`, `disappoint`, `shocked`, `expressionless`, `thumbsup`, `heart`.
  - Biểu tượng: `sym_star`, `sym_question`, `sym_heart`.
- Stamp chữ dùng font sẵn có của popup (TMP, preset viền ở `UI/Fonts`). Màu lấy từ theme: xanh cho đúng, đỏ cho sai, xám (`Unsure` #9AA3B0) cho không chắc.

### 4.3 Phản hồi một lần ký (`SignFx.Result`)

`SignFxResult` gồm: kết quả (Ok / Wrong / Unsure), điểm, chữ máy thấy (`Seen`), và một dòng phụ tuỳ chọn (ví dụ "1/3").

| Kết quả | Stamp | Emoji (chọn theo điểm hoặc ngẫu nhiên) | Kèm theo |
|---|---|---|---|
| Ok ≥ 90 | **HOÀN HẢO!** | `starstruck` | viền camera chớp xanh 2 nhịp, 6–8 sao `sym_star` bắn ra |
| Ok ≥ 75 | **TUYỆT!** | `cool` | viền chớp xanh, 4–5 sao |
| Ok ≥ 60 | **ĐÚNG RỒI!** | `happy` / `bigsmile` | viền chớp xanh, 3 sao |
| Wrong | **CHƯA ĐÚNG** | `sad` / `disappoint` / `shocked` | viền chớp đỏ, stamp rung ngang, dòng to "Máy thấy: **C**" (bỏ khi `Seen` rỗng) |
| Unsure | **?** to | `expressionless` | viền xám, dòng "Giữ tay rõ trong khung" |

Ngưỡng điểm lấy từ `SignScoreTiers` (Pass 60 / Strong 75 / Perfect 90). Stamp của Ok hiện kèm "`<điểm>` điểm" bên dưới.

**Nhịp:**
1. Stamp từ to 1,6× đập xuống 1× (OutBack, 0,18 s), emoji nảy lên cạnh stamp.
2. Giữ khoảng 0,6 s.
3. Mờ dần trong 0,25 s. Tổng ≤ 1,1 s.

Stamp chiếm khoảng nửa chiều cao khung camera và nền trong suốt, nên tay người chơi vẫn nhìn thấy. Viền chớp là 4 thanh mỏng vẽ quanh rect camera trên layer, không sửa prefab.

**Toast:** những chỗ phản hồi mới đã nói rõ kết quả thì bỏ Toast kết quả (`SignFeedback.For(a)` khi chỉ dùng để báo đúng/sai). Toast gợi ý ("Gợi ý 2: …") giữ nguyên. Dòng nhận xét dưới camera của Học / Luyện giữ nguyên.

**Chỗ gọi** (mỗi flow gọi trong `OnAttempt`, sau khi đã xử lý kết quả):

| Flow | Khi nào | Ghi chú |
|---|---|---|
| `LessonFlow` (popup Học) | mọi lần ký | Dòng phụ "`n`/3". Lần thứ 3 đủ thì dùng stamp **ĐÃ THUỘC!** + `starstruck`, chạy tiếp sau khi popup đóng |
| `PracticeFlow` | mọi lần ký | Thêm combo (§4.5) |
| `EncounterFlow`, rương/cửa | mọi lần ký | |
| `EncounterFlow`, goblin | chỉ Wrong và Unsure | Đòn trúng đã có màn trình diễn riêng (`SignStrikeDirector.Strike`: điểm, "PERFECT!", chớp viền), không thêm stamp. Wrong: thêm emoji và dòng "Máy thấy" cạnh `Fizzle` hiện có |
| `DialogueFlow` | Ok (thẻ được chọn) và Wrong | Bản cơ bản; phần 3 làm kỹ |
| `ShrineFlow`, `DungeonGateFlow` | Ok (thẻ được chọn) và Wrong | |

Lần ký giả bằng phím demo (F5/F6, `TryForce`) đi qua cùng `OnAttempt` nên cũng hiện hiệu ứng.

### 4.4 Giới thiệu ký hiệu mới (`SignFx.NewSign`)

**Nhịp** (tổng ≈ 0,8 s):
1. Nền tối nhẹ phủ popup (alpha 0,35).
2. Băng rôn nhỏ "KÝ HIỆU TIẾP THEO" hiện lên.
3. Ký hiệu (chữ cái hoặc từ) cỡ rất to bật ra giữa màn hình (scale 0 → 1,15 → 1), nghĩa nằm bên dưới.
4. Giữ 0,35 s, rồi thu nhỏ và bay về vị trí thẻ ký hiệu của popup. Không tìm được thẻ thì mờ tại chỗ.
5. Thẻ ký hiệu nảy nhẹ (punch scale), rồi gọi `done`.

**Không nhận ký trong lúc giới thiệu:** flow đặt cờ `_introducing = true` trước khi gọi. `Targets()` trả danh sách rỗng khi cờ bật (như `_busy` của Encounter, `_nextTurnAt` của Practice đang làm). Trong `done`, flow tắt cờ rồi gọi `_link.Sync()`. Bộ nhận diện nhờ vậy bỏ qua động tác đang dở của lượt trước.

**Chỗ gọi:**
- `EncounterFlow.Open` (ký hiệu đầu của một trận hoặc rương), sau khi popup hiện.
- `EncounterFlow.NextTurn` → `Apply`: chỉ khi ký hiệu mới khác ký hiệu vừa rồi. Cùng ký hiệu thì chỉ cho thẻ nảy.
- `PracticeFlow.NextTurn`: mọi lượt mới của Trạm.
- Rương → "Lời cảm ơn": là một `EncounterFlow.Run` mới nên đi qua `Open`. Băng rôn đổi chữ thành "NHẬN QUÀ XONG · CẢM ƠN NÀO".

Màn này không chạy khi ký hiệu vừa được dạy ở popup Học ngay trước đó (người chơi vừa nhìn nó 3 lần). Flow biết điều này qua callback `onReady` của `LessonFlow.Require`.

### 4.5 Combo ở Trạm Luyện Tập (`SignFx.Combo`)

- `PracticeFlow` đếm `streak`:
  - Ok → +1.
  - Wrong → về 0.
  - Unsure không đổi streak (lỗi nhận diện, không phải lỗi người học).
  - Mở popup thì reset.
  - Áp cho cả lượt Trạm và luyện 1 ký hiệu từ Sổ.
- Logic đếm và chọn câu khen nằm trong một lớp thuần **`ComboTracker`** (có test).
- streak ≥ 2: một nhãn nhỏ "Combo x`n`" nảy ở góc trên khung camera, sau stamp Ok.
- Mốc 3 / 5 / 10 (và mỗi 5 sau đó): câu khen to giữa màn hình, kèm 20–30 mảnh hoa giấy (sprite hình chữ nhật nhỏ nhiều màu, rơi xoay) và sao.
  - 3: "Tốt lắm!" + `thumbsup`
  - 5: "Xuất sắc!" + `heart`
  - 10: "Đỉnh cao!" + `starstruck`
- Câu khen mốc chạy sau stamp Ok khoảng 0,3 s, không thay stamp.

### 4.6 Âm thanh

Dùng hệ thống `Sound` có sẵn. `sign.ok` / `sign.wrong` đã được `SoundHooks` phát, giữ nguyên. Thêm 2 key mới vào `SoundKeys`, nhóm "Ký hiệu", người dùng kéo clip trong Sound Board:
- `sign.next`: giới thiệu ký hiệu mới.
- `sign.combo`: câu khen ở mốc combo.

### 4.7 Kiểm thử

- Test EditMode cho logic thuần:
  - `ComboTracker`: đếm, reset, mốc.
  - Hàm chọn stamp, emoji và dòng phụ theo `SignFxResult`.
  - Cờ `_introducing` làm `Targets()` rỗng.
- Kiểm tra bằng mắt trong Play: đi các cảnh demo, dùng F5/F6 để ký đúng/sai ở từng popup trong bảng §4.3, và các lượt chuyển ở §4.4.
- Không chụp màn hình bằng MCP trong lúc Play (lỗi PlayerLoop đã biết). Người dùng tự xem.

## 5. Phần để lại cho người làm

Những điểm sau người làm tự quyết, không cần hỏi lại:
- Kích thước, khoảng cách, đường cong ease cụ thể.
- Số sao và mảnh hoa giấy chính xác.
- Chọn emoji nào trong mỗi nhóm.
- Tên class phụ.

Các con số ở §4 là điểm khởi đầu.

**Đã chốt là quyết định của Claude** (người dùng xem lại khi đọc):
- Sort order 18.
- Bỏ Toast kết quả.
- Goblin: không thêm stamp cho đòn trúng.
- Unsure không làm mất combo.
- Không chạy màn giới thiệu ngay sau bài Học.
- Copy PNG thay vì đổi kiểu import file gốc.
