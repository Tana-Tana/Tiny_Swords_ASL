# SignQuest — UI Layout Spec (bàn giao cho Unity)

Nguồn thiết kế: canvas "SignQuest UI Layouts" trên claude.ai. Các file trong `docs/ui/layouts/` là bản xuất nguyên văn của canvas đó.
Luật gameplay đứng sau UI: `SignQuest — GDD tổng hợp` v1.3 (mục 2.1, 5.2, 5.5, 8.1, 10, 12.6).

---

## 0. Cách đọc file `.dc.html`

Mỗi file là **một màn hình** vẽ trên khung cố định **1280×720 px** (landscape). Đây là mockup, **không phải code để chạy trong Unity**:

- Toạ độ, kích thước, màu, cỡ chữ đều nằm trong `style="…"` inline: `left/top/right/bottom`, `width/height` là px trên khung 1280×720.
- `display:flex` + `gap` ⇔ `HorizontalLayoutGroup` / `VerticalLayoutGroup` (spacing = gap, padding = padding). `display:grid; grid-template-columns: repeat(N, …)` ⇔ `GridLayoutGroup` N cột.
- `border-radius` ⇔ sprite 9-slice bo góc; `border: 3px solid X` ⇔ viền của sprite đó; `box-shadow: 0 4px 0 X` ⇔ một lớp sprite tối lệch xuống 4px (nút "nổi").
- `{{tên}}` là chỗ bind dữ liệu. Giá trị mẫu nằm trong khối `<script>` cuối file (`renderVals()`), cho biết kiểu dữ liệu và các trạng thái.
- `<sc-if value="{{x}}">` = phần tử chỉ hiện khi `x` đúng (một trạng thái). `<sc-for list="{{xs}}">` = danh sách lặp (prefab item + container).
- `data-props` (vd `target: quai|ruong`, `firstMeet`, `source`) = **biến thể** của cùng một màn.
- Khối mô phỏng nền game (cây, nhà, ô "Pim", "goblin", minimap giả) chỉ để minh hoạ. **Không dựng lại**, game thật nằm phía sau.
- SVG bàn tay / người trong ô CAM là ảnh giữ chỗ. Ô đó là feed camera thật (mục 2.1).
- Chữ `[Chân dung …]`, `[icon …]`, `[Video mẫu …]`, `[Sprite rương]` = chỗ cần thay bằng asset thật.

`canvas.json` chỉ là vị trí các artboard trên canvas, không cần dùng.

---

## 1. Thiết lập Canvas & quy ước chung

| Mục | Giá trị |
|---|---|
| Canvas Scaler | Scale With Screen Size, **Reference 1280×720**, Match = 0.5 → số px trong mockup dùng thẳng làm số đơn vị UI |
| Render mode | Screen Space – Overlay |
| Phân lớp | `HUDCanvas` (sort 0) · `PopupCanvas` (sort 10) · `ToastCanvas` (sort 20) |
| Anchor | Phần tử dính góc nào trong mockup thì anchor góc đó (vd HP trái-trên, cam phải-dưới ở HUD). Panel giữa màn: anchor center |
| Thời gian | Sign Stance đặt `Time.timeScale = 0.25`, nên mọi tween/animation UI dùng **unscaled time** |
| Input | Khi popup mở, khoá input di chuyển; Esc đóng popup trên cùng của stack |

### 1.1 Token màu (dùng ScriptableObject `UITheme`)

| Token | Hex | Dùng cho |
|---|---|---|
| parchment | `#F4E7C9` | Nền panel sáng |
| parchmentDark | `#EADBB7` / `#EFE0BD` | Ô phụ, nền lưới Sổ |
| ink | `#2B1D12` | Chữ chính |
| inkBorder | `#3B2A1E` | Viền panel sáng |
| inkMuted | `#5A4632` / `#6B4A2E` | Chữ phụ, nhãn mục |
| night | `#2E3A5A` | Nền popup toàn màn (Học mới, Sổ, Trạm) |
| nightPanel | `#1E2433` / `#1E2840` | Panel tối, nút tối |
| camBg | `#11161F` / `#0B0E15` | Nền ô camera |
| teal | `#23707A` | Hành động chính, nhãn "MỚI", toast |
| gold | `#F2C25B` | Nhấn, viền ô đang tập trung, tiêu đề chế độ |
| cyan | `#8FD3DC` | Viền cam, landmark |
| hpRed | `#B3261E` | HP, sai, "cần ôn" (đỏ mảng lớn chỉ dành cho cảnh báo) |
| good | `#3E7D3A` | Đúng |
| hintBg / hintBorder | `#FFF4DC` / `#B07A12` (viền nét đứt) | Ô gợi ý |
| medal | Đồng `#C98A5A` · Bạc `#C9CFD8` · Vàng `#E8B23A` · Kim cương `#8FD3DC` | Mốc thông thạo |

### 1.2 Font (TextMeshPro)

- **Be Vietnam Pro** (400/600/800) cho mọi chữ tiếng Việt. Tạo TMP Font Asset dạng **Dynamic**, hoặc Static có đủ bảng Latin Extended Additional (U+1E00–1EFF) + U+00C0–U+01B0. Thiếu dải này thì dấu tiếng Việt hiện ô vuông.
- **Pixelify Sans** (700) chỉ dùng cho **tên ký hiệu** (HELLO, T, APPLE…) và tiêu đề chế độ (SIGN STANCE). Chỉ cần ASCII, nên dùng Static atlas.
- Nếu project đã có font pixel trong Tiny Swords / pack khác, ưu tiên dùng cái đó cho vai trò của Pixelify Sans.

### 1.3 Asset

Ưu tiên asset đã có trong project (Tiny Swords UI: banner, ribbon, nút, icon…) theo vai trò:

| Vai trò trong mockup | Map sang |
|---|---|
| Panel giấy da sáng (parchment + viền nâu) | Banner / panel 9-slice của Tiny Swords |
| Nút nổi (64×64, có bóng dưới) | Button sprite Tiny Swords (trạng thái thường / nhấn) |
| Tiêu đề chế độ, nhãn "VÙNG MỚI" | Ribbon Tiny Swords |
| Icon Sổ / Map / Quest / huy chương | Icon pack sẵn có; thiếu thì tạo sprite đơn sắc tạm, đặt tên rõ để thay sau |
| Chân dung NPC, sprite quái / rương | Sprite nhân vật Tiny Swords (Pawn, Monk, Warrior, enemy pack) phóng to, Point filter |

Không có asset phù hợp thì dùng `Image` màu phẳng theo token, nhưng giữ nguyên cấu trúc prefab để sau chỉ cần đổi sprite.

---

## 2. Component dùng chung (prefab)

| Prefab / class | Vai trò | Ghi chú kỹ thuật |
|---|---|---|
| `CameraFeedView` | Ô camera ở mọi màn (3 cỡ: nhỏ 288×216, vừa 312×290, lớn 520×390 trở lên) | Xem 2.1 |
| `HandLandmarkOverlay` | Vẽ xương tay đè lên feed | `MaskableGraphic`, `OnPopulateMesh` vẽ 21 điểm + đường nối từ landmark chuẩn hoá [0..1]; lật x khi mirror. Không tạo GameObject cho mỗi điểm |
| `SignCard` | Thẻ "ký hiệu cần ký": badge loại (CHỮ CÁI / TỪ), lý do chọn, glyph lớn, hình minh hoạ tuỳ chọn, nghĩa | Glyph 84px cho chữ cái, 48px cho từ |
| `SignChoiceCard` | Lựa chọn trả lời trong hội thoại (glyph + nghĩa + "phím N") | Viền teal = đang được nhận diện / gợi ý |
| `SignScoreMeter` | Điểm lớn + 3 thanh c / s / v | Bind `SignScoreResult { score, c, s, v, tier }` |
| `HintPanel` | Ô gợi ý nét đứt, đổi theo mức 0–3 (GDD 10.1) | Mức 2 trở lên kèm nút mở `SignVideoView` |
| `SignVideoView` | Video mẫu (không lật, luôn thu nhỏ vừa khung) + nút 0,5× / 1× (mặc định 1×) + nút phóng to / thu nhỏ kiểu YouTube (F, Esc) | `VideoPlayer` → `RenderTexture` → `RawImage`; `playbackSpeed`; clip từ `SignVideoLibrary` (`Assets/_GAME/Signs`), mỗi clip mở đầu bằng khung tiêu đề 1,6 s. Đã bỏ Mirror và Góc 45° (2026-10-28) |
| `AttemptDots` | 3 chấm "ký đúng 3 lần" / 10 ô lịch sử | Màu theo `result`: ok / wrong / uncertain |
| `KeyPrompt` | Nhắc "F · Đánh", "E · Nói chuyện" nổi trên đầu đối tượng | World-to-screen theo target, ẩn khi popup mở |
| `Toast` | "Đã thêm vào Sổ HUNGRY" | Hàng đợi, tự ẩn sau 2,5 s (unscaled) |
| `UIScreenStack` | Mở / đóng popup, Esc, khoá input | Mỗi màn là một `UIScreen` có `Show(model)` / `Hide()` |

### 2.1 Feed camera: điểm dễ vướng

Python (MediaPipe + model) đang giữ webcam. Trên Windows, webcam thường chỉ cho **một tiến trình** mở, nên Unity mở thêm `WebCamTexture` song song có thể lỗi hoặc làm Python mất camera. **Trước khi code, kiểm tra cách project hiện đang hiện camera trong game và dùng lại đúng cách đó.** Nếu chưa có cách thống nhất:

- **Cách A (khuyến nghị cho bản nghiên cứu):** Python vẫn giữ camera, gửi thêm frame JPEG đã thu nhỏ (khoảng 320×240, chất lượng ~70, 15–30 fps) qua một kênh riêng (TCP localhost hoặc shared memory). Unity decode bằng `Texture2D.LoadImage` trên main thread, tái dùng một texture duy nhất, không cấp phát mỗi frame. Landmark lấy từ message hiện có, vẽ bằng `HandLandmarkOverlay`.
- **Cách B:** Unity giữ camera (`WebCamTexture`), gửi frame sang Python. Dùng khi bản ship chạy model on-device (ONNX / Inference Engine).

Dù chọn cách nào, có đúng **một** `CameraFeedService` giữ texture. Mọi `CameraFeedView` chỉ tham chiếu texture đó, đổi kích thước và vị trí theo từng màn. Không có màn nào tự mở camera.

**Đã chọn trong project này (2026-10-28): cách B.** Unity giữ webcam bên trong `AslRecognizer` và gửi JPEG qua WebSocket. Trong game dùng prefab chạy ngầm `SignInput` (`Assets/_GAME/UI/Prefabs/SignInput.prefab`, `DontDestroyOnLoad`), gồm `AslRecognizer`, `CameraFeedService` (Recognizer) và `SignInputService`.

- Recognizer chỉ chạy khi có popup cần ký ở đỉnh stack, hoặc khi camera HUD (phím C) đang hiện (nhận diện tự do, chỉ từ).
- Ngoài hai lúc đó thì **tạm dừng**: tắt webcam, ngừng gửi frame; server và kết nối vẫn giữ.
- Ô camera hiện trạng thái bằng tiếng Việt (đang khởi động, camera tắt, lỗi webcam / server) và nút "Thử lại (R)".
- Scene `UITest_*` dùng `CameraFeedMode.Fake`; `UITest_LiveSign` dùng webcam thật.

---

## 3. Từng màn hình

Tên prefab gợi ý trong ngoặc. Toạ độ: trên khung 1280×720.

### 3.1 HUD khám phá (`HUD_Explore`) — `Main.dc.html`

Luôn hiện khi đi lại trong thế giới.

| Vùng | Vị trí | Nội dung / bind |
|---|---|---|
| Thẻ nhân vật | trái-trên (20,20) | Avatar 76×76 + Lv; HP bar 240×18; EXP bar 240×12; chip EXP và coin |
| Toast | giữa-trên (top 20) | `Toast` |
| Quest tracker | phải-trên, rộng 290 | Chương, ID quest, tên, các bước (✓ / ○) |
| Minimap | phải, dưới quest tracker, 160×160 | Minimap thật của game |
| Nút menu | trái-dưới | Sổ (B), Map (M), Quest (J), mỗi nút 64×64 |
| Camera | **phải-dưới**, 288 rộng | `CameraFeedView` nhỏ (200 cao) + dải "Vừa ký HELLO · 92" + dòng phím tắt. Phím C ẩn / hiện |
| Prompt tương tác | trên đầu NPC / quái / rương | `KeyPrompt` |

**Không có** thanh chiêu và Bảng Kế Vị trên HUD.

### 3.2 Đánh quái / Mở rương (`Popup_Encounter`) — `Combat.dc.html`

Một prefab, hai biến thể `EncounterKind.Monster | Chest`. Luồng: GDD 8.1.

**Trạng thái Idle** (chưa bấm F): chỉ HUD bình thường, kèm `KeyPrompt` "F · Đánh goblin" / "F · Mở rương". Không hiện bảng ký hiệu.

**Trạng thái Engaged** (sau khi bấm F):

| Vùng | Vị trí | Nội dung |
|---|---|---|
| Overlay tối | toàn màn | `rgba(12,16,26,0.62)` |
| Tiêu đề | trái-trên | "SIGN STANCE" + "Ký để ra đòn" (quái), hoặc "MỞ RƯƠNG" + "Ký để giải khoá" (rương). Nút Esc ở phải-trên |
| Thanh thời gian | dưới tiêu đề, 520×10 | **Chỉ có ở biến thể quái**: đếm tới đòn đánh kế tiếp của quái |
| Cột trái | (24,108), rộng 330 | Thẻ mục tiêu (quái: tên, Lv, HP; rương: sprite rương đóng), thưởng · lưới 2×2 bốn mức điểm (mức hiện tại có viền vàng) · HP của Pim |
| **Camera** | **giữa** (380,108), 520×390, viền vàng | `CameraFeedView` lớn + `HandLandmarkOverlay`, nhãn "ĐANG NHẬN DIỆN", ô "Nhận được: X", "Giữ tay yên 0,4 s" |
| Sign Score | dưới cam (380,512), 520 rộng | `SignScoreMeter` |
| Cột phải | (right 24, top 108), rộng 330 | `SignCard` (ký hiệu do `pickEncounterSign` chọn) · `HintPanel` · ô "Hay nhầm" · nút "Tab · video mẫu", "Model nhận sai?" |

Bảng mức điểm: quái `<60 Tịt đòn · 60–74 Thường · 75–89 Mạnh · 90+ Perfect`; rương `<60 Vẫn khoá · 60–74 Mở · 75–89 Mở · 90+ Perfect`.

Nếu ký hiệu được chọn **chưa có trong Sổ**: mở `Popup_LearnSign` (3.4) trước, học xong quay lại Engaged với cùng ký hiệu.

### 3.3 Hội thoại NPC (`Popup_Dialogue`) — `Dialogue.dc.html`

| Vùng | Vị trí | Nội dung |
|---|---|---|
| Thẻ "NHÂN VẬT MỚI" | trái-trên (24,24), 560 rộng | **Chỉ hiện lần đầu gặp NPC** (`firstMeet`): tên, mô tả, chip vị trí và "dạy gì" |
| Hộp thoại | trái-dưới, 896×290 | Chân dung 160×190 + tên · quest + bước · câu thoại · "TRẢ LỜI BẰNG KÝ HIỆU" + 1–3 `SignChoiceCard` (phím 1/2/3) · dòng phím tắt |
| Camera | phải-dưới, 312×290 | `CameraFeedView` vừa + trạng thái "chờ tay… / đang nhận diện" |

Lựa chọn dùng ký hiệu chưa có trong Sổ thì mở `Popup_LearnSign` trước.

### 3.4 Học ký hiệu mới (`Popup_LearnSign`) — `NewSign.dc.html`

Popup toàn màn, nền `night`.

| Vùng | Vị trí | Nội dung |
|---|---|---|
| Thanh trên | top 18 | Badge "KÝ HIỆU MỚI", câu ngữ cảnh (vd "Goblin mang một ký hiệu bạn chưa học…"), `AttemptDots` 3 lượt |
| Trái | (24,72), 260 rộng | `SignVideoView` (260 cao) + 4 nút |
| **Camera** | **giữa** (300,72), 680 rộng, tới đáy −24 | `CameraFeedView` lớn + overlay; có thể vẽ mũi tên hướng chuyển động mẫu |
| Dưới cam | | Điểm lần vừa rồi + câu phản hồi |
| Phải | 276 rộng | Badge loại, glyph 46px, nghĩa, Hình tay / Vị trí / Chuyển động, ô "Đừng nhầm với", thưởng lần đầu |

Ký đúng 3 lần → thêm vào Sổ, `Toast`, đóng popup, quay lại màn đã gọi.

### 3.5 Sổ Ký Hiệu (`Popup_SignBook`) — `Dictionary.dc.html`

| Vùng | Nội dung |
|---|---|
| Sidebar trái 250 rộng, nền `#6B4A2E` | Tiêu đề, mô tả, **3 tab: Chữ cái (12/26) · Từ (13/100) · Cần ôn (6)** (tab chọn: nền parchment, viền vàng), hộp "Mốc thông thạo" đếm Đồng / Bạc / Vàng / Kim cương ở đáy |
| Thanh trên vùng nội dung | Ô tìm kiếm (TMP_InputField), nút sắp xếp, nút đóng |
| Tiêu đề + chú thích theo tab | |
| Lưới 6 cột, thẻ 118 cao | Glyph, nghĩa, huy chương, % chính xác; tag đỏ góc phải ("HAY SAI", "NHẦM S", "8 NGÀY") khi thuộc nhóm cần ôn; thẻ "?" nét đứt cho ký hiệu chưa học kèm "gặp ở …" |

Danh sách dài: dùng ScrollRect + pool item, không Instantiate lại mỗi lần đổi tab. Bấm một thẻ → mở `Popup_Practice` ở chế độ một ký hiệu.

### 3.6 Trạm Luyện Tập / Chi tiết ký hiệu (`Popup_Practice`) — `Station.dc.html`

Biến thể `PracticeSource.Station` (lượt luyện hằng ngày) | `PracticeSource.SignBook` (luyện 1 ký hiệu, ẩn thanh tiến trình phần).

| Vùng | Vị trí | Nội dung |
|---|---|---|
| Thanh trên | top 16 | Nút "← Sổ", tiêu đề, phụ đề, chip trần ngày (EXP 90/150 · coin 24/40), nút đóng |
| Thanh phần (chỉ Station) | top 66 | 4 đoạn Khởi động / Ôn điểm yếu / Ôn đến hạn / Kiểm tra nhanh, mỗi ô là một lượt, màu theo kết quả |
| Cột trái | 300 rộng | Thẻ ký hiệu (glyph 72px, loại, huy chương, nơi học, "hay nhầm thành S") · **`SignVideoView` 236 cao** (ẩn ở phần Kiểm tra nhanh) · 4 nút · `HintPanel` |
| **Camera** | **giữa**, co giãn | `CameraFeedView` lớn + thanh "Giữ tay 0,28/0,4 s" + kết quả top-1 / top-2 |
| Dưới cam | | Kết quả lần trước + phản hồi + nút "Model nhận sai?", "Bỏ qua" |
| Cột phải | 270 rộng | Cách ký + chip "Dễ nhầm với" · tiến độ tới mốc kế (lượt đúng, chính xác, M) + 10 lượt gần nhất · "Gặp trong game" |

### 3.7 Địa điểm mới (`Banner_NewArea`) — `NewLocation.dc.html`

Không chặn input. Chữ lớn giữa-trên (badge "VÙNG MỚI", tên 64px, phụ đề) và thẻ "Ở ĐÂY CÓ" ở đáy (900 rộng, lưới 4 cột). Tự ẩn sau 4 s, Enter để đóng.

### 3.8 Đền Ghi Nhớ (`Popup_Shrine`) — `Shrine.dc.html`

Panel giữa, 820 rộng: kích hoạt bằng 1 chữ, "Đã lưu tiến trình", lưới 3×2 tóm tắt save (quest, Sổ, Ấn, rương, Lv · coin, cần ôn), dòng "không lưu vị trí", 2 lựa chọn THANK-YOU (tiếp tục) / GOODBYE (lưu và thoát) + cam nhỏ. **Không có Bảng Kế Vị.**

### 3.9 Cảnh báo hầm (`Popup_DungeonWarning`) — `DungeonWarning.dc.html`

Biến thể Vàng / Đỏ (GDD 9.4). Dải màu trên cùng (vàng `#E8B23A` / đỏ `#B3261E`), tên hầm, 3 ô (Lv khuyến nghị, Lv hiện tại, thưởng), 3 ô hệ quả (hệ số sát thương, EXP thưởng, ký hiệu cần), lựa chọn YES (đỏ: ký 2 lần) / NO + cam nhỏ.

---

## 4. Dữ liệu & kết nối

```
SignInput.expect(target, ctx) ──► onMatch / onMiss / onUncertain (SignAttempt)
                                         │
             ┌───────────────────────────┼─────────────────────────┐
     Popup_Encounter              Popup_LearnSign            Popup_Practice
             │                           │                         │
   LearningQueue.pickEncounterSign   SignBook.MarkLearned     PracticeSession
             └───────────── SignBook (Sổ) · LearningLog · SignDefinition (SO)
```

- Mỗi `UIScreen` nhận một **view-model thuần C#** (vd `EncounterVM`, `PracticeVM`) và chỉ render, không tự gọi model AI. Logic nằm ở presenter / service, nên chuyển sang UI Toolkit sau này không phải viết lại logic.
- Sự kiện nhận diện có thể tới từ thread nhận UDP: đẩy vào `ConcurrentQueue`, chỉ cập nhật UI trên main thread.
- `SignDefinition` (GDD 10.5) cấp: glyph, nghĩa, handshape, tip, confusable, video, `taughtAt`.
- Bàn phím fallback: phím 1–3 chọn lựa chọn, và một phím debug "ký đúng" để test UI khi không có camera.
- **Hiện thực (2026-10-28):** `SignInput.expect` ở sơ đồ trên chính là `ISignInput.Expect(owner, kind, targets)` (`Assets/_GAME/UI/Runtime/SignInput/`):
  - Popup nối vào qua `PopupSignLink.ForScreen`; link chỉ nhận lần ký khi popup ở đỉnh stack.
  - Lần ký là `SignAttempt` (Ok / Wrong / Uncertain + `SignScoreResult`), do `LetterAttemptTracker` (giữ tay 0,4 s) và `WordAttemptTracker` (một segment) tạo ra.
  - Điểm: đúng = 60 + 40·q, sai < 60 (`SignScorer`).
  - Hàm áp vào model của từng popup: `SignInputApply`.
  - Mọi ngưỡng nằm trong `SignInputTuning`.
  - Kế hoạch: `Docs/superpowers/plans/2026-10-28-recognizer-popups.md`.

---

## 5. Thứ tự làm đề xuất

1. `UITheme`, font TMP tiếng Việt, `UIScreenStack`, `CameraFeedService` + `CameraFeedView` (kiểm tra tránh tranh chấp webcam).
2. `HUD_Explore` + `KeyPrompt` + `Toast`.
3. `Popup_Encounter` (quái trước, rồi biến thể rương) + `SignCard`, `SignScoreMeter`, `HintPanel`.
4. `Popup_LearnSign` + `SignVideoView` + nối luồng "chưa có trong Sổ".
5. `Popup_Dialogue`.
6. `Popup_SignBook` → `Popup_Practice`.
7. `Banner_NewArea`, `Popup_Shrine`, `Popup_DungeonWarning`.

Mỗi bước: một scene test riêng (`UITest_<Screen>`) với dữ liệu mẫu lấy từ `renderVals()` trong file layout tương ứng, chạy được không cần camera.
