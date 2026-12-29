# SignQuest — Kịch bản demo trước hội đồng

Oct 30, 2026 · @Tân

## Mục tiêu và phạm vi

Demo dài **12–14 phút**, chơi một mạch Chương 0–1 (M01–M08) rút gọn, đi qua đủ 8 nơi học và luyện: NPC, popup Học ký hiệu mới, Trạm Luyện Tập, Góc Tranh, Học Viện, quái, rương, cửa rune trong hầm D1. Kết thúc ở Sổ Ký Hiệu và log học để nối sang phần đánh giá.

Thông điệp cần thầy cô nhìn thấy: AI không chỉ nhận diện, mà còn **chấm điểm từng lần ký và tự chọn ký hiệu tiếp theo cần học hoặc ôn**. Mỗi cảnh trong kịch bản chứng minh một bước của vòng Học → Luyện → Dùng → AI đánh giá → Feedback → Ôn lại.

**Bộ ký hiệu dùng trong demo** chia 2 lớp, để demo không phụ thuộc vào từ nào chưa ổn trên máy thật:

| Lớp | Ký hiệu | Dùng khi |
| --- | --- | --- |
| Lõi (bắt buộc) | 6 từ: HELLO, YES, NO, OPEN, THANK-YOU, STUCK (tạm thời: PLEASE) · 12 chữ: A, B, C, E, F, H, I, L, N, O, P, T | Luôn dùng. Đây là tập test MVP, đã có số liệu đánh giá |
| Mở rộng (tuỳ chọn) | HUNGRY, GOODBYE, WE, PLEASE, POLICE, FATHER, BROTHER, STORY, HOT, SHHH, READ, MOTHER + 1 từ Góc Tranh | Chỉ bật từ nào đạt ngưỡng xác minh tập đóng khi tổng duyệt trên đúng máy, đúng phòng demo |

Mỗi cảnh dưới đây ghi rõ ký hiệu lõi và ký hiệu mở rộng thay thế. Nếu từ mở rộng tắt, lời thoại NPC vẫn chạy bằng từ lõi mà không đổi cốt truyện.

> **Khớp với bản game hiện tại (cập nhật 2026-11-19).** Toạ độ, phím và tên hàm dưới đây là của `Game.unity`. Khác với bản kịch bản đầu:
>
> - **STUCK tạm thay bằng PLEASE** ("xin giúp"): bộ cắt đoạn của server bỏ mất động tác nhỏ của STUCK nên model chưa bắt được. Lời thoại để trung tính ("ký xin giúp"); khi sửa xong, bật lại STUCK trong catalog là nội dung và save mẫu tự dùng STUCK.
> - **Ký hiệu mở rộng chưa có trong nội dung mặc định:** mọi thẻ, khoá dùng từ lõi; thêm biến thể mở rộng bằng Inspector sau tổng duyệt (`Sign` = từ mở rộng, `FallbackSign` = từ lõi).
> - **Góc Tranh chưa có** trong bản demo (cảnh 3 bỏ đoạn đó).
> - **Vào trận, mở rương, nói chuyện đều bằng phím E** (không phải F).
> - **Hầm D1 là đảo đông nam** (≈ x 40…66, y −52…−28), chỉ vào bằng cửa hầm dịch chuyển; trong hầm có cổng về làng.

## Thứ tự học ký hiệu

Dạy **từ thay nút bấm trước, chữ cái sau**; trong chữ cái, dạy **hình tay khác biệt trước, nhóm dễ nhầm sau cùng**. Ba nguyên tắc:

1. Từ nào game dùng nhiều nhất thì dạy sớm nhất, để người chơi có nhiều lượt dùng lại ngay (HELLO ≈ 25 lần, THANK-YOU ≈ 35 lần mỗi lượt chơi).
2. Không dạy hai ký hiệu cùng cụm dễ nhầm (mục 6.5 GDD) liền nhau. Cặp nhầm chỉ ghép lại khi người chơi đã vững một vế, và dùng có chủ đích ở phòng cặp dễ nhầm.
3. Mỗi ký hiệu được dạy ngay trước lần đầu cần dùng, rồi gặp lại ở ít nhất 3 nơi khác nhau (quy tắc 3 ngữ cảnh).

### Từ (theo thứ tự xuất hiện)

| # | Từ | Lớp | Dạy ở | Lý do đặt ở vị trí này | Dùng lại ở |
| --- | --- | --- | --- | --- | --- |
| 1 | HELLO | Lõi | M01 · Bà Vú | Mở mọi hội thoại; ký hiệu đầu tiên của Pim | M02 (×3 dân làng), Trưởng làng, Pháp sư |
| 2 | YES | Lõi | M01 · Bà Vú hỏi "Đói không?" | Câu trả lời đầu tiên, nắm tay gật, không trùng HELLO | M02, cảnh báo hầm D1 |
| 3 | NO | Lõi | M02 · dân làng | Dạy sau YES để thành cặp đối lập, hình tay khác hẳn | Từ chối hội thoại, quay lại ở cửa hầm |
| 4 | OPEN | Lõi | M03 · Rương Tập Sự | Rương đầu tiên luôn khoá bằng OPEN | Cổng lâu đài M04, cửa rune D1 |
| 5 | THANK-YOU | Lõi | M03 · sau khi mở rương | Ký ngay sau khi nhận quà, +5 coin | Nhận thưởng quest, mọi rương |
| 6 | STUCK (tạm thời: PLEASE) | Lõi | M07 · Bà Vú bị goblin vây | Dạy đúng lúc người chơi gặp khó lần đầu; từ đó dùng để mở gợi ý | Gợi ý trong hầm D1 |
| — | HUNGRY · GOODBYE | Mở rộng | M01 | Thay YES và lời chào cuối nếu bật | Góc Tranh làng (nhóm đồ ăn) |
| — | WE | Mở rộng | M02 | Câu "Bà cháu mình là chúng ta nhé?" | Boss D6 (ngoài demo) |
| — | POLICE · PLEASE · FATHER · BROTHER | Mở rộng | M04 · cổng lâu đài | Không dạy FATHER và BROTHER liền HELLO: cùng vị trí trán. Nếu bật, dạy cách ít nhất 1 cảnh | M10, M13 |
| — | STORY · HOT · SHHH | Mở rộng | M05 · Pháp sư Lam | HOT và SHHH cùng vùng miệng: dạy HOT trước, SHHH sau một lượt luyện | Cửa rune D1 (HOT) |
| — | READ · MOTHER | Mở rộng | M06 · M07 | MOTHER cùng cằm với THANK-YOU, nên dạy khi THANK-YOU đã có ≥ 5 lượt đúng | — |

### Chữ cái (12 chữ lõi, 3 đợt)

| Đợt | Chữ | Dạy ở | Lý do |
| --- | --- | --- | --- |
| 1 | B, C, L, I | Học Viện Lâu đài Bình Minh (M05) | Bốn hình tay khác nhau rõ nhất: bàn tay phẳng, cong, chữ L, ngón út. Model tĩnh nhận gần như tuyệt đối, tạo đà cho người mới |
| 2 | O, F, H, P | Popup Học ký hiệu mới khi đánh goblin (M07) và Rương Chữ | O dạy sau C để lần đầu tạo cặp O/C có kiểm soát. F, H, P dùng thêm ngón, khó hơn đợt 1 một bậc |
| 3 | A, E, T, N | Trạm Luyện Tập và phòng cặp dễ nhầm trong D1 (M08) | Cả bốn là nắm tay, chỉ khác vị trí ngón cái: nhóm nhầm nặng nhất, dạy cuối và luyện ngay theo cặp A/T |

Trong demo trực tiếp chỉ dạy live đợt 1 và 1 chữ đợt 2 (popup). Các chữ còn lại nạp sẵn trong save, để không mất thời gian ký 3 lần cho mỗi chữ.

## Kịch bản từng cảnh

Một người ký trước camera (người A), một người dẫn lời và điều khiển máy (người B). Mỗi cảnh ghi: diễn biến, ký hiệu, và câu dẫn để thầy cô hiểu cảnh đó chứng minh điều gì.

### Cảnh 0 · Mở đầu (1 phút)

- **Màn hình:** logo SignQuest → Pim thức dậy cạnh Bà Vú (22.8, −7.4), Làng Khởi Đầu. Ô camera nhỏ góc dưới bên phải đã hiện landmark tay.
- **Lời dẫn:** "Ở Vương quốc Thanh Âm, phép thuật sinh ra từ ký hiệu tay. Pim là hoàng tử út không nghe không nói, bị xếp hạng chót. Người chơi vào vai Pim, và mọi tương tác đều bằng ASL trước webcam."
- Nhấn mạnh: camera → MediaPipe → 2 model (chữ cái theo khung, từ theo đoạn) → game, chạy cục bộ.

### Cảnh 1 · Buổi sáng ở làng · M01 (1,5 phút)

- **Diễn biến:** Bà Vú chào. Popup Học ký hiệu mới cho **HELLO**: video mẫu bên trái, cách ký bên phải, ký đúng 3 lần. Bà hỏi "Đói không?", lựa chọn trả lời là thẻ ký hiệu; học và ký **YES** (mở rộng: HUNGRY), Pim được ăn sáng.
- **Ký hiệu:** HELLO, YES · mở rộng: HUNGRY, GOODBYE.
- **Lời dẫn:** "Bước Học: ký hiệu mới luôn có video mẫu và phải ký đúng 3 lần mới vào Sổ. Sign Score hiện ngay dưới camera."

### Cảnh 2 · Không ai hiểu · M02 (1 phút)

- **Diễn biến:** Pim chào 2 dân làng bằng HELLO, họ lắc đầu; Pim học **NO** khi dân làng hỏi "Cậu muốn mua gì à?". Người A **cố ý ký sai HELLO 2 lần** với dân làng thứ hai: HUD lên gợi ý mức 1 rồi mức 2 (video 0,5x).
- **Ký hiệu:** HELLO, NO · mở rộng: WE (khi về với Bà Vú).
- **Lời dẫn:** "Bước Feedback: gợi ý tăng dần theo số lần sai. Lần sai được ghi vào log, cảnh 7 sẽ dùng lại."

### Cảnh 3 · Trạm Luyện Tập và Góc Tranh (chưa có) · M03 (2 phút)

- **Diễn biến:** Bà Vú dẫn tới Rương Tập Sự bên hồ (17.6, −9.9), dạy **OPEN**; mở rương, ký **THANK-YOU** nhận +5 coin. Trạm Luyện Tập ở nhà lính phía bắc làng (23.5, 2.6) mở với các từ vừa học. Chạy lượt luyện rút gọn 5 lượt: 1 khởi động, 2 ôn điểm yếu (HELLO sẽ được chọn vì vừa sai), 2 kiểm tra nhanh (ẩn video). Góc Tranh chưa có trong bản demo: bỏ qua.
- **Ký hiệu:** OPEN, THANK-YOU, ôn HELLO / YES / NO.
- **Lời dẫn:** "Bước Luyện và Ôn: Trạm chỉ lấy ký hiệu trong Sổ. Phần kiểm tra nhanh không gợi ý, đây là nguồn số liệu cho đánh giá hiệu quả học."

### Cảnh 4 · Lâu đài và Học Viện · M04–M05 (2 phút)

- **Diễn biến:** Lên lối lâu đài phía bắc làng, gặp lính gác ở cổng (18.5, 4.5); ký **OPEN** để lính gác cho qua (mở rộng: POLICE rồi PLEASE). Trước M04 lính gác chỉ nhắc "Xong việc ở làng đã nhé". Cắt nhanh cảnh Lễ Chọn Kế Vị: toast "Hạng 50/50". Pháp sư Lam mở Học Viện, bảng bài học chia Mới / Ôn lại. Học live chữ **B, C, L, I**. Mở một chữ trong mục Ôn lại để cho thấy không có coin, EXP.
- **Ký hiệu:** OPEN, B, C, L, I · mở rộng: POLICE, PLEASE, FATHER, BROTHER, STORY, HOT.
- **Lời dẫn:** "Học lại không có thưởng, để chặn spam EXP. Model chữ cái chạy theo từng khung và chỉ chốt khi giữ ổn định 0,4 giây."

### Cảnh 5 · Đền Ghi Nhớ · M06 (0,5 phút)

- **Diễn biến:** Tới Đền Ghi Nhớ giữa làng (25.5, −4.5), kích hoạt bằng chữ **C**. Màn hình tóm tắt save: quest, số ký hiệu trong Sổ, coin, EXP. Ký **YES** để lưu (mở rộng: READ; thẻ GOODBYE "lưu và thoát" chỉ hiện khi đã học GOODBYE).
- **Lời dẫn:** "Đền là chỗ duy nhất lưu tiến trình; lần sau vào game, Pim xuất hiện ở Đền đã lưu. Log học được ghi liên tục, độc lập với save."

### Cảnh 6 · Goblin ở bìa làng · M07 (2 phút)

- **Diễn biến:** Ra Bìa Làng (cao nguyên phía tây), Bà Vú bị goblin vây (5.5, −5.5); bà dạy ký **xin giúp — PLEASE** (tạm thay STUCK). Đến gần goblin thứ nhất (3.5, −7.5), bấm **E**: Sign Stance làm chậm thời gian, bảng ký hiệu hiện chữ cần ký kèm lý do chọn ("ĐẾN HẠN"). Ký **B** đạt ≥ 90 → Perfect Sign. Goblin thứ hai (1.5, −10.5): hàng đợi chọn chữ chưa học **O** ("CHỮ MỚI") → popup Học ký hiệu mới → quay lại trận, ký O. Cố ý ký C thay O một lần để tạo cặp nhầm O/C, đòn tịt, ký lại.
- **Ký hiệu:** PLEASE (thay STUCK), B, O · mở rộng: MOTHER.
- **Lời dẫn:** "Không có phép gắn cứng. Mỗi đòn là một lượt học do `SignQueue.PickEncounterSign` chọn; Sign Score quyết định sức mạnh đòn. Ký hiệu chưa học thì game dạy ngay tại chỗ."

### Cảnh 7 · Rương Chữ và Rương Ôn (1 phút)

- **Diễn biến:** Mở Rương Chữ (13.5, −4.5) (nắp hiện chữ do hàng đợi chọn). Ba Rương Ôn (12.5–16.5, −11.5) đã mở hôm nay; bấm **F7** ("login mới", sang ngày chơi mới): 3 Rương Ôn hồi lại, khoá bằng **HELLO**, **O**, **HELLO**, đúng những ký hiệu đã sai ở cảnh 2 và cảnh 6.
- **Lời dẫn:** "Bước Ôn lại: luật if/else trên log học, không cần thêm AI. Ký hiệu sai nhiều nhất tự quay lại trong rương và quái."

### Cảnh 8 · Hầm D1 · M08 (2 phút)

- **Diễn biến:** Cửa hầm ở rìa tây nam làng (10.5, −14.5): Pim Lv 3, hầm đề nghị Lv 4 → cảnh báo vàng "HƠI KHÓ", ký **YES** để vào; Pim được đưa sang đảo đông nam (Hầm D1). Cửa rune khắc chữ **F**: ký F rồi ký **OPEN**. Phòng cặp dễ nhầm có 2 bước, vì máy nhận diện mỗi lúc chỉ nghe một loại (từ hoặc chữ cái): (1) bia đá trước phòng — ký **xin giúp (PLEASE)** để hiện gợi ý mức 3 có mẹo phân biệt A/T, hoặc ký **OPEN** để vào; (2) hai cửa khắc **T** và **A** — chọn T thì cửa đứng im ("Sai cửa rồi!"), chọn A thì cửa mở. Bỏ qua mini-boss, nhận Ấn Đất.
- **Ký hiệu:** YES, F, OPEN, PLEASE (thay STUCK), T, A · mở rộng: HOT.
- **Lời dẫn:** "Trong trận, game chỉ hỏi 'có phải ký hiệu X không' trên tập ứng viên nhỏ, nên độ chính xác cảm nhận cao hơn phân loại 101 lớp."

### Cảnh 9 · Sổ Ký Hiệu và dữ liệu (1 phút)

- **Diễn biến:** Mở Sổ: 3 tab Chữ cái, Từ, Cần ôn. Mở thẻ **O** để xem 10 lượt gần nhất, mốc thông thạo, cặp nhầm O/C. Chuyển sang log JSON và slide số liệu.
- **Lời dẫn:** "Mọi lượt ký thành một dòng log. Đây vừa là dữ liệu học cho người chơi, vừa là confusion matrix thực tế để cải thiện model." Chèn số liệu pre/post/delayed test của nhóm ở đây.

## Cảnh nào chứng minh điều gì

Cả 6 bước của vòng học và 3 vai trò của AI đều có ít nhất một cảnh minh hoạ trực tiếp; dùng bảng này khi thầy cô hỏi "phần X nằm ở đâu trong game".

| Cảnh | Nơi học / luyện | Bước vòng học | Vai trò AI thể hiện |
| --- | --- | --- | --- |
| 1 | NPC + popup Học ký hiệu mới | Học | Input (thẻ trả lời), Đánh giá (Sign Score) |
| 2 | NPC | Feedback | Đánh giá; gợi ý mức 1→2; ghi lần sai |
| 3 | Rương Tập Sự, Trạm Luyện Tập (Góc Tranh: chưa có) | Luyện, Ôn lại | Dữ liệu học (chọn HELLO vì vừa sai), kiểm tra nhanh |
| 4 | Học Viện Lâu đài | Học | Model chữ cái tĩnh, chốt sau 0,4 s |
| 5 | Đền Ghi Nhớ | — | Log học tách khỏi save |
| 6 | Trại quái + popup | Dùng, Học | Input (đòn ký), Đánh giá (Perfect / tịt đòn), ghi cặp nhầm O/C |
| 7 | Rương Chữ, Rương Ôn | Ôn lại | Dữ liệu học điều khiển nội dung |
| 8 | Hầm D1: cửa rune, phòng cặp | Dùng, Feedback | Xác minh tập đóng; gợi ý mức 3 với mẹo A/T |
| 9 | Sổ Ký Hiệu | Ôn lại | Log, mốc thông thạo, confusion matrix thực tế |

Trả lời câu hỏi nghiên cứu: cảnh 1–8 cho thấy AI được dùng thế nào để tạo trải nghiệm học tương tác; cảnh 9 và slide số liệu trả lời phần "người chơi có nhớ tốt hơn không".

## Chuẩn bị và dự phòng

Demo phải chạy được kể cả khi camera hoặc model trục trặc giữa chừng; mọi cảnh cần một đường thoát bằng bàn phím và một save để nhảy tới.

### Save state và phím debug

Mỗi cảnh có một save mẫu (preset, `Assets/_GAME/DemoTools/Presets/C1…C9`), nhảy tới bằng **Ctrl+số cảnh**. S0–S3 của bản kịch bản đầu nằm ở Ctrl+1, 4, 5, 7.

| Phím | Preset | Trạng thái | Pim đứng ở |
| --- | --- | --- | --- |
| Ctrl+1 | **S0** | Sổ trống, đầu M01, có hướng dẫn lần đầu | Nhà Bà Vú |
| Ctrl+2 | C2 | Sau M01: HELLO, YES | Cạnh dân làng |
| Ctrl+3 | C3 | Sau M02: + NO; HELLO vừa sai 2 lần (yếu) | Cạnh Rương Tập Sự |
| Ctrl+4 | **S1** | Sau M03: 5 từ lõi, HELLO yếu, Trạm đã mở | Dưới cổng lâu đài |
| Ctrl+5 | **S2** | Sau M05: + B, C, L, I; F, H, P, A, E, T, N nạp sẵn; thiếu O | Cạnh Đền (M06) |
| Ctrl+6 | C6 | S2 + đã lưu ở Đền (M07) | Bìa Làng, cạnh Bà Vú bị vây |
| Ctrl+7 | **S3** | Trước D1: Lv 3 (hầm đề nghị Lv 4), + PLEASE, O; HELLO và O yếu (O hay nhầm C); Rương Ôn đã mở hôm nay | Cạnh Rương Chữ |
| Ctrl+8 | C8 | S3 + Rương Chữ đã mở | Cạnh cửa hầm |
| Ctrl+9 | C9 | Sau Ấn Đất: + A, T; thẻ O có 10 lượt gần nhất và cặp nhầm O/C | Trong Hầm D1 (bước "Xem lại Sổ") |

Sau khi nhảy cảnh, game lưu vào `save.demo.json` (Đền vẫn lưu bình thường), không đè save thật `save.json`. Nhảy cảnh nạp lại cả map, đóng mọi popup.

- **Seed hàng đợi học** (`DemoDirector.forcedSigns`, sửa trong Inspector): mọi đòn của goblin 1 là B, của goblin 2 là O; Rương Chữ ra L. Rương Ôn không bị ép, tự ra ký hiệu yếu nhất. Không để random quyết định trong buổi demo.
- **Phím demo** (component `DemoDirector` trong `Game.unity`; bỏ tick là tắt hết; bản build thường không có, bản build demo dựng bằng `Tools/SignQuest/Demo/Build Demo Player (Windows)`):

| Phím | Việc |
| --- | --- |
| Ctrl+1…9 | Nhảy tới cảnh 1–9 |
| F5 / F6 | Ép ký ĐÚNG / SAI trên popup đang chờ ký (khi model nhận sai) |
| F7 | "Login mới": sang ngày chơi mới (Rương Ôn hồi, ký hiệu cũ đến hạn) |
| F8 | Mở thư mục save và log học |
| F1 | Bảng phím (người chơi + demo) |
| F2 | Bảng debug: máy nhận diện, vị trí Pim, fps |

- Trong Unity Editor, Editor giữ Ctrl+1…9 cho phím tắt cửa sổ: dùng các nút "Cảnh 1…9" ở Inspector của `DemoDirector` khi Play.
- F5/F6 đi qua đúng handler của model (`GameFlows.TryForce` → popup đang chờ ký), nên toàn bộ luồng game vẫn chạy y hệt.

### Máy và phòng

- [ ] Tổng duyệt trên đúng laptop, đúng phòng, đúng giờ (ánh sáng chiều khác sáng).
- [ ] Nền phía sau người ký trơn, áo khác màu da, đèn chiếu từ phía trước.
- [ ] Khoảng cách người ký ≈ 1 m, thấy cả thân trên (model từ cần vai và mặt).
- [ ] Tắt app nặng; kiểm tra pipeline ≥ 20 fps và độ trễ từ hạ tay tới sự kiện. *Đo 2026-11-19 trên bản build demo (máy dev, có ký thật): game ~57 fps; pipeline chữ cái 18–19 fps (MediaPipe 32–49 ms/khung), pipeline từ 15–19 fps (MediaPipe 43–59 ms/khung) — chưa đạt 20 fps ở chế độ từ. Đo lại trên laptop demo: bảng F2 hoặc dòng `[Demo] fps …` trong `Player.log`.*
- [ ] Ghi sẵn video toàn bộ kịch bản làm bản dự phòng cuối cùng.
- [ ] Mỗi từ mở rộng: ký 10 lần khi tổng duyệt; dưới 9/10 thì tắt ở phía game.

### Khi AI lỗi trên sân khấu

1. Ký lại 1 lần, chậm và rõ hơn. Nếu ra `OTHER` hoặc "không chắc", nói luôn: "Đây là cơ chế không phạt oan khi model không chắc."
2. Vẫn sai: bấm nút "Model nhận sai" và giải thích mẫu này được lưu để train lại.
3. Lỗi lặp lại: chuyển sang bàn phím cho cảnh đó, nhảy save sang cảnh kế.
4. Camera chết hẳn: chạy video dự phòng, người B dẫn lời theo kịch bản.
