# SignQuest — Hiệu ứng phần thưởng và mở rương (Phần 2) — Design Spec

**Ngày:** 2026-12-18
**Trạng thái:** Chờ review
**Hạn:** buổi bảo vệ trước hội đồng. Phần 2 trong 4 phần hiệu ứng: (1) phản hồi đúng/sai + chuyển lượt — xong, (2) phần thưởng + rương — spec này, (3) hội thoại, (4) không khí map.
**Nhánh:** `base-game-plan2`. Không tự commit (người dùng tự commit).
**Dựa trên:** hạ tầng phần 1 (`Docs/superpowers/specs/2026-12-18-sign-feedback-fx-design.md`): `SignFxLayer`, `SignFxLibrary`, font `FX_Bangers SDF`, bảng màu CombatHud.

---

## 1. Ý định

Người học app học tập rất thích phần thưởng. Hiện tại phần thưởng chỉ là một Toast "+5 coin · +10 EXP" và con số trên HUD nhảy luôn sang giá trị mới (mà HUD lại đang ẩn sau popup nên thường không ai thấy). Rương mở xong chỉ chuyển màu xám.

Mục đích: mỗi lần nhận thưởng là một khoảnh khắc "đã mắt" mà người chơi và hội đồng nhìn thấy rõ:
- Rương bật nắp thật, kho báu (coin, đá quý, sao) tung ra thành đống.
- EXP và coin **bay** vào HUD; số coin đếm tăng dần, thanh EXP chạy lên.
- Lên cấp có màn riêng.
- Áp dụng cho **mọi** nguồn thưởng: rương, rương cảm ơn, goblin, bài học, Trạm Luyện Tập, hội thoại, bước quest.

## 2. Mục tiêu, phi mục tiêu, phản mục tiêu

**Mục tiêu**
- Mở rương: nắp bật (4 khung `RPG Chests`) kèm hạt Epic Toon FX thật trong world, kho báu rơi thành đống quanh rương rồi bị hút lên HUD.
- Mọi phần thưởng: món kho báu bay vào ô coin / thanh EXP của HUD thật; coin đếm dần, EXP chạy, chữ "+N COIN" / "+N EXP" theo bảng màu CombatHud.
- Lên cấp: thanh EXP đầy → chớp → về 0 chạy tiếp phần dư; băng rôn "LÊN CẤP N!" + hoa giấy; `LevelupNova` dưới chân Pim; chữ Lv nảy.
- Nhiều phần thưởng liền nhau (rương → coin cảm ơn → bước quest) chạy lần lượt, không chồng.
- Tận dụng VFX có sẵn (Epic Toon FX, HeroEditor, `RPG Chests`). Không tải asset mới.

**Phi mục tiêu**
- Đổi cách mở rương. Rương vẫn mở bằng ký hiệu khoá như cũ (OPEN / chữ / ký hiệu ôn); không thêm ký hiệu `TOUCH`.
- Loại tiền mới. Đá quý và sao chỉ để trang trí và đi vào EXP; game vẫn chỉ có EXP và coin.
- Thẻ phần thưởng tạm hiện trên popup (đã loại, §3).
- Hiệu ứng hội thoại (phần 3), không khí map (phần 4).
- Đổi luật thưởng (số EXP/coin, công thức lên cấp).

**Phản mục tiêu** (chạy được nhưng vẫn là thất bại)
- Số trên HUD nhảy tới giá trị cuối trước khi món kho báu bay tới (lộ "đáp án", mất cảm giác đếm).
- Hai phần thưởng chạy chồng, số đếm giật lùi hoặc thanh EXP chạy hai lần.
- Hàng đợi kẹt: phần thưởng không bao giờ chạy, hoặc HUD giữ số cũ mãi.
- Cảnh rương làm game đứng: người chơi bị khoá di chuyển quá lâu (> 4 s không tính lên cấp), hoặc popup "Lời cảm ơn" không bao giờ mở.
- Hiệu ứng làm tụt fps nhận diện.
- Rương đã mở hiện sai trạng thái sau khi tải lại save (đóng khi đã mở, hoặc ngược lại; Rương Ôn phải đóng lại vào ngày mới).

## 3. Cách làm (Approaches)

| | Cách | Đánh đổi |
|---|---|---|
| A | Thuần UI: PNG + DOTween trên `SignFxLayer` như phần 1. | Chắc chạy, đè được popup, bay về HUD dễ. Đống kho báu giả bằng sprite, kém đã mắt. |
| B | Hạt ETFX thật qua RenderTexture, hiện trên popup. | Đẹp. Thêm camera (nguy cơ tụt fps nhận diện), hạt cộng sáng hay viền đen/bạc màu trên RT, tốn thời gian chỉnh. |
| **C (chọn)** | Hai pha. Pha world: popup đóng, camera zoom vào rương, nắp bật + hạt ETFX thật vẽ thẳng trong world (cùng đường `CombatFx.Spawn` của goblin đã chạy ổn trên URP). Pha UI: món kho báu thành sprite UI bay từ vị trí trên màn hình lên HUD thật — lúc này popup đã đóng nên HUD đang hiện. Nguồn không có rương chỉ dùng pha UI. | Có hạt thật mà không cần RenderTexture; giải quyết luôn việc HUD bị ẩn khi popup mở. Phải đổi thứ tự trong `ChestSpot` và làm hàng đợi phần thưởng. |

Người dùng chọn **C**.

Hai quyết định thêm của người dùng:
- **Art rương:** đổi rương trên bản đồ sang `Assets/_GAME/Texture/Chest/RPG Chests.png` (9 kiểu × 4 khung mở nắp, pixel art) thay cho icon HeroEditor `EquipmentLootboxB` (không có hình mở). Đã loại: giữ icon cũ và giả cảnh mở bằng rung + tia sáng.
- **Khi HUD đang ẩn** (popup có `hidesHud` đang mở: Rương, Học, Luyện, Hội thoại…): phần thưởng **chờ popup đóng** rồi mới bay lên HUD thật. Đã loại: tạm hiện một thẻ Lv/EXP/coin trên popup.

## 4. Hiện trạng (đã khảo sát)

- Điểm gom: `GameContext.Reward(exp, coins, toast)` → `Progress.Reward` (cộng ngay, trả `levelled`), phát `quest.reward` (+ `sign.levelup`), `RefreshHud()` (HUD nhận ngay giá trị cuối), Toast. Gọi từ `ChestSpot` (mở + cảm ơn), `MonsterSpot`, `LessonFlow` (+15 EXP +5 coin), `PracticeFlow` (cuối lượt), `DialogueFlow` (lựa chọn có thưởng).
- Đường thứ hai: `QuestLog.OnEvent` → `_progress.Reward` → `StepRewarded` → `Game.cs` (RefreshHud + Toast `RewardText` + Toast lên cấp) và `SoundHooks.OnStepRewarded` (âm thanh).
- `HudExploreScreen` (SignQuest.UI): `level`, `expFill`, `expText`, `coinText`; ẩn (alpha 0) khi `UIScreenStack.Instance.HidesHud`.
- Rương: `ChestSpot.Opened` phát `world.chest`, cộng thưởng, `Tint(true)` (xám), rồi chạy ngay popup "Lời cảm ơn" → HUD không lần nào hiện giữa hai popup. `Events.Raise(EventId)` (có thể trả thưởng bước quest) chạy sau cùng.
- Goblin: `SignStrikeDirector.Loot` đã cho coin/orb bay vào Pim trong world + `CombatHud.RewardPop` "+20 EXP / +5 COIN" trên đầu Pim; `MonsterSpot` trả thưởng sau `End` (popup đã đóng).
- `CombatCamera.Focus(target, sizeFraction, duration)` (Assembly-CSharp) zoom được camera Cinemachine. Game gọi sang Assembly-CSharp qua móc tĩnh (mẫu `CombatStage.Presenter`).
- Art có sẵn: `RPG Chests.png` (đã cắt 36 sprite, 288×128, ô 32 px, mỗi kiểu 4 khung theo hàng); HeroEditor `Coin.png`, `Coins.png`, `*Gemstone.png` (6 màu); ETFX `sym_star`; prefab ETFX `Loot/{TreasureChestGlowRays, UnboxExplosion, ItemSparkle*, GlowOrb*}`, `Money/Coins/GoldCoin{Fountain,Blast}`, `Level Up/Nova/LevelupNova*`, `Stars/StarExplosion`.

## 5. Thiết kế

### 5.1 Hàng đợi phần thưởng (`RewardFx`)

- Facade tĩnh **`RewardFx`** trong `SignQuest.UI/Runtime/Fx/` (cùng kiểu `SignFx`): không có player hay library thì là no-op, mọi callback `done` vẫn chạy đúng một lần.
- `RewardFx.Give(RewardFxRequest r)`. `RewardFxRequest`:
  - `Before` (Level, Exp, ExpMax, Coins) và `After` (cùng 4 số) — lấy từ `PlayerProgress` trước và sau khi cộng.
  - `Origin`: `ScreenCenter` | `Screen(Vector2 điểm màn hình)` | `QuestTracker`.
  - `Pieces`: tuỳ chọn, các món đã có sẵn trên màn hình (đống kho báu của rương, §5.3) để hút lên thay vì tạo mới.
  - `Done`: gọi khi phần thưởng này chạy xong (hoặc bị xả nhanh).
- **Chờ HUD:** mục đầu hàng chỉ bắt đầu khi HUD hiện (`!UIScreenStack.Instance.HidesHud`) và không có cảnh rương nào đang chạy. Chờ bằng cách kiểm tra mỗi frame (unscaled).
- **Chạy lần lượt** theo thứ tự `Give`. Các mục liền nhau **không gộp** — mỗi nguồn có chữ "+N" riêng.
- **HUD giữ số hiển thị:** HUD hiện `Before` của mục đầu hàng còn đang chờ hoặc đang chạy, không phải `Progress`. Số chỉ tăng khi món kho báu tới nơi. Khi hàng rỗng, HUD hiện đúng `Progress` (đồng bộ lại để không bao giờ lệch lâu).
- **Xả nhanh:** popup có `hidesHud` mở lên giữa lúc đang bay, đổi scene, hoặc thoát Play → món đang bay biến mất, số nhảy tới `After`, `Done` được gọi, mục kế tiếp chờ như thường.
- Logic thuần có test: `RewardQueue` (FIFO, điều kiện bắt đầu, xả nhanh, `Done` một lần), `HudHold` (số hiển thị theo hàng đợi).

### 5.2 Pha bay lên HUD (mọi nguồn)

**Nhịp** (≈ 1,2 s mỗi mục, không tính lên cấp; chỉnh trong `SignFxLibrary`):
1. Món kho báu bung ra ở `Origin` (nảy vòng cung nhỏ, xoay), hoặc lấy `Pieces` có sẵn.
2. Lần lượt (cách nhau ~0,04 s) bay theo đường cong tới đích, thu nhỏ khi tới:
   - coin (`Coin.png`) → icon ô coin;
   - đá xanh (`BlueGemstone`), sao (`sym_star`, tô xanh EXP) → đầu đang chạy của thanh EXP.
3. Mỗi món tới nơi: đích nảy nhẹ (punch scale); coin đếm thêm phần của món đó; thanh EXP chạy thêm phần của món đó.
4. Chữ "+N COIN" (gradient (1,0.95,0.55)→(1,0.6,0.1)) và "+N EXP" (gradient (0.75,1,1)→(0.2,0.65,1)) nổi lên cạnh ô coin / thanh EXP rồi mờ. Font `FX_Bangers SDF`, material hoạt hình của phần 1.
- **Số món:** coin = clamp(coins, 3, 12); EXP = clamp(exp / 5, 3, 10); chia sao cho tổng lúc món cuối tới đúng bằng `After`. Mục chỉ có coin (cảm ơn) thì không có món EXP và ngược lại. Logic thuần `RewardSplit` có test.
- **Origin theo nguồn:**

| Nguồn | Origin |
|---|---|
| Rương | đống kho báu trên rương (§5.3) |
| Goblin | vị trí Pim trên màn hình (loot world đã bay vào Pim) |
| Bài học, Luyện xong lượt, Hội thoại | giữa màn hình |
| Bước quest | dòng quest hiện tại trên HUD (tracker) |

- **Đích:** `HudExploreScreen` thêm interface (kiểu `ISignFxAnchors`) cho `CoinAnchor`, `ExpBarFill`, `LevelAnchor` và hàm đặt số hiển thị. Không sửa prefab hay builder HUD.

### 5.3 Cảnh mở rương

**Art rương:**
- Rương dùng 4 khung của `RPG Chests.png`. Khung 0 = đóng, khung 3 = mở hẳn.
- Mỗi `ChestSpot` có trường `style` (0–8 = cột trong tấm), mặc định theo khoá: `Fixed` → gỗ (cột 0), `Letter` → bạc (cột 1), `Review` → vàng (cột 2). Chỉnh trong Inspector được.
- Import pixel art: Point filter, không nén, PPU chọn sao cho rương cỡ gần bằng rương hiện tại trên bản đồ.
- Rương đã mở: hiện khung 3 (thay cho tô xám). Rương Ôn sang ngày mới: về khung 0.
- Popup Rương: `Picture` của request dùng khung 0 cùng kiểu.
- Cảnh hiện có: một menu editor gán art mới cho các `ChestSpot` có sẵn trong scene Game (không chạy lại `Chapter01ContentBuilder`). Sửa cả `Chapter01ContentBuilder` để lần build sau ra đúng art mới.

**Thứ tự mới trong `ChestSpot.Opened`:**
1. Popup Rương đóng như cũ (stamp phần 1, `CloseDelay`).
2. Cộng thưởng vào `Progress` + lưu cờ mở (như cũ, để save đúng dù cảnh bị cắt ngang).
3. Chạy **cảnh rương** (dưới đây). Cảnh xong → `RewardFx.Give` với `Pieces` = đống kho báu.
4. Khi `Done` của mục thưởng rương → mới mở popup "Lời cảm ơn" (nếu có). Thưởng coin cảm ơn đi qua `RewardFx` như mọi nguồn (origin giữa màn hình).
5. `Events.Raise(EventId)` vẫn chạy cuối như cũ (thưởng bước quest, nếu có, vào hàng đợi sau).

**Cảnh rương** (pha world, ≈ 1,8 s rồi tới pha bay ≈ 1,2 s):

```
0,00  khoá di chuyển (GameplayInput.SetBlocked(owner, true)) · camera Focus vào rương (0,4 s)
0,40  rương rung ngang 2 nhịp · TreasureChestGlowRays bật sau rương
0,75  nắp bật: khung 0→1→2→3 (~0,06 s/khung) · rương nảy (squash & stretch)
      UnboxExplosion + GoldCoinFountain · âm world.chest + chest.burst
0,80  coin / đá quý (nhiều màu) / sao nhảy vòng cung ra, rơi thành đống quanh chân rương
      (sprite world, cùng sorting layer với rương, đứng trên rương)
1,40  ItemSparkle lấp lánh trên đống · camera trả về (0,4 s)
1,80  mở khoá di chuyển · đống thành Pieces → pha bay lên HUD (§5.2)
```

- Món trong đống là SpriteRenderer trong world; khi pha bay bắt đầu, mỗi món được đổi sang sprite UI trên `SignFxLayer` tại vị trí màn hình của nó rồi bay. Đá quý nhiều màu chỉ để trang trí và đi vào EXP; coin đi vào coin.
- Hạt ETFX: lấy prefab từ library (§5.6), `Instantiate` tại rương, tự huỷ khi hết. Không qua `CombatFx` (nằm ở Assembly-CSharp).
- Camera: Game gọi một móc tĩnh (kiểu `CombatStage.Presenter`), Assembly-CSharp gắn `CombatCamera` vào móc đó. Không có móc → bỏ zoom, cảnh vẫn chạy.
- Mọi tween dùng `SetUpdate(true)` + `SetLink`.
- Bị cắt ngang (scene đổi, thoát Play): bỏ cảnh, rương hiện khung 3, phần thưởng xả nhanh, chuỗi cảm ơn không mở. Khoá di chuyển luôn được mở lại (kể cả khi bị cắt ngang).
- Tutorial T6/T7 (`Tutorial.cs`) bắt theo lúc popup Rương mở, nên popup "Lời cảm ơn" mở trễ ~3 s không làm lệch bước hướng dẫn. Kiểm tra lại bằng mắt ở T6.

### 5.4 Lên cấp

Chạy ngay trong pha bay khi thanh EXP chạm đầy:
1. Thanh EXP đầy → chớp trắng → về 0 → chạy tiếp phần dư (mỗi cấp lên thêm một vòng; `ExpMax` mới lấy từ `After` / công thức `+50` mỗi cấp). Kế hoạch các đoạn chạy là logic thuần **`ExpFillPlan`** có test (một cấp, nhiều cấp, đầy vừa khít).
2. Chữ Lv nảy, đổi số.
3. Băng rôn "LÊN CẤP {N}!" giữa trên màn hình, chữ to, gradient PERFECT (#FFF14D → #FF4FB8), hoa giấy + sao của phần 1, giữ ~1,2 s. Âm `sign.levelup`.
4. `LevelupNovaYellow` dưới chân Pim trong world (bỏ qua nếu không tìm thấy Pim).
- Băng rôn không khoá di chuyển.

### 5.5 Toast và âm thanh

**Toast**
- Bỏ Toast có số thưởng: "`X` mở! +coin · +EXP", "`X` bỏ chạy! …", "Học xong `G` · +5 coin · +15 EXP", "Cảm ơn! +5 coin", `RewardText` của bước quest, "Lên cấp N!".
- Giữ Toast mang thông tin khác: Luyện còn "Xong lượt luyện: đúng 3/5" (bỏ phần EXP); `RewardToast` của hội thoại (là lời thoại, như "Bà Vú cười hiền.") giữ nguyên; "Hoàn thành M07 · …" giữ.

**Âm thanh** (hệ thống `Sound` có sẵn; người dùng tự kéo clip trong Sound Board)
- Giữ: `world.chest` (nắp bật), `quest.reward` (lúc bắt đầu pha bay của mỗi mục), `sign.levelup` (băng rôn), `combat.loot` (goblin, như cũ).
- Âm thưởng chuyển từ lúc cộng (`GameContext.Reward`, `SoundHooks.OnStepRewarded`) sang lúc pha bay chạy, để không kêu khi HUD còn ẩn.
- Thêm 3 key, nhóm mới "Phần thưởng":
  - `chest.burst` — kho báu tung ra khỏi rương.
  - `reward.coin` — mỗi coin tới ô coin (giới hạn ~1 tiếng / 0,06 s).
  - `reward.exp` — thanh EXP chạy.
- Cập nhật `Audio/Tests/Editor/SoundKeysTests.cs` (57 → 60 key).

### 5.6 Library và art

- Mở rộng `SignFxLibrary` (một asset, một chỗ chỉnh trong Inspector) bằng mục **Reward**:
  - Sprite: coin, các đá quý, sao (đã có), khung rương (36 sprite `RPG Chests`, hoặc tham chiếu tấm và cắt theo cột).
  - Prefab ETFX: glow rays, unbox, coin fountain, sparkle, level-up nova.
  - Chữ: "+{0} COIN", "+{0} EXP", "LÊN CẤP {0}!" (Bangers chỉ có in hoa).
  - Màu, cỡ, số món, thời gian các bước §5.2–5.4.
- Menu `Tools/SignQuest/UI/Build Sign FX Library` mở rộng: copy PNG HeroEditor cần dùng sang `Assets/_GAME/UI/Sprites/Fx/` (import Sprite Single qua `UIAssetSetup.ConfigureSprite`), gán prefab ETFX. Chạy lại vẫn giữ giá trị đã chỉnh. Không sửa file gốc của ETFX / HeroEditor.
- Pha UI vẽ trên `SignFxLayer` (order 18, dưới Toast 20). `SignFx.Clear()` (gọi ở `EncounterFlow.End`) **không** xoá hiệu ứng thưởng; thưởng có `Clear` riêng dùng khi xả nhanh.

### 5.7 Nối vào các nguồn

| Nguồn | Thay đổi |
|---|---|
| `GameContext.Reward` | Ghi `Before`, cộng, ghi `After`, `RewardFx.Give` (origin do caller truyền, mặc định giữa màn hình). Không gọi `RefreshHud` để đẩy số; Toast chỉ khi caller còn text không phải số. |
| `ChestSpot` | Thứ tự mới §5.3; art + `style`; khung 3 thay tô xám. |
| `MonsterSpot` | Origin = vị trí Pim trên màn hình. |
| `LessonFlow`, `PracticeFlow`, `DialogueFlow` | Bỏ phần số trong toast; origin giữa màn hình. |
| `QuestLog.StepRewarded` (`Game.cs`, `SoundHooks`) | Ghi `Before`/`After` quanh `_progress.Reward` (QuestLog trả kèm hoặc Game tự tính), `RewardFx.Give` origin `QuestTracker`; bỏ Toast số + Toast lên cấp; âm chuyển sang pha bay. |
| `HudExploreScreen` | Anchor + số hiển thị do `HudHold` quyết định. |

Phím demo F5/F6 đi qua cùng đường nên cũng có hiệu ứng.

### 5.8 Kiểm thử

- EditMode (chạy ngoài Unity, `sh "Tools~/EditModeTests/game-test.sh"`):
  - UI: `RewardQueue`, `HudHold`, `RewardSplit`, `ExpFillPlan`, chữ "+N"/"LÊN CẤP N!", facade no-op gọi `Done` một lần.
  - Game: `GameContext.Reward` gửi đúng Before/After và không Toast số; `ChestSpot` mở "Lời cảm ơn" chỉ sau `Done` của thưởng rương; bước quest gửi `RewardFx` với origin tracker; rương đã mở / Rương Ôn ngày mới ra đúng khung.
  - Audio: 60 key.
- Trong Unity (UnityMCP): chạy menu build library, gán art rương; Play scene Game, mở Rương Tập Sự bằng F5 → xem cảnh rương, đống kho báu, bay lên HUD, popup cảm ơn; đánh goblin; học một bài; một lượt Trạm; một bước quest; ép lên cấp. Chụp màn hình bằng `DOVirtual.DelayedCall(t, …, true)` + `ScreenCapture.CaptureScreenshot` (ảnh có webcam thật: chỉ nhìn phần hiệu ứng). Người dùng xem bằng mắt lần cuối.

## 6. Phần để lại cho người làm

Người làm tự quyết, không cần hỏi lại:
- Con số chính xác: thời gian, ease, cỡ, số món (§5 là điểm khởi đầu, đều chỉnh trong library).
- PPU / scale của rương `RPG Chests` (miễn cỡ gần bằng rương hiện tại).
- Màu prefab ETFX trong mỗi họ (Yellow/Blue…).
- Tên class phụ, cách cắt sprite khung rương.
- Cách lấy vị trí Pim (CombatStage, tag, hay móc tĩnh).

**Đã chốt là quyết định của Claude** (người dùng xem lại khi đọc):
- Kiểu rương theo loại khoá (gỗ / bạc / vàng), chỉnh được từng rương.
- Rương đã mở hiện khung mở, không tô xám.
- Popup Rương dùng khung đóng cùng kiểu.
- Đá quý và sao đi vào EXP, coin đi vào coin; số món theo công thức §5.2.
- Các mục thưởng liền nhau không gộp.
- Khoá di chuyển trong cảnh rương (≈ 1,8 s); băng rôn lên cấp không khoá.
- Bỏ Toast có số thưởng; giữ Toast lời thoại và "đúng 3/5".
- Âm thưởng phát lúc pha bay thay vì lúc cộng; thêm 3 key `chest.burst`, `reward.coin`, `reward.exp`.
- Gán art rương bằng menu, không chạy lại `Chapter01ContentBuilder` trên scene.
- Mở rộng `SignFxLibrary` thay vì tạo library mới.
