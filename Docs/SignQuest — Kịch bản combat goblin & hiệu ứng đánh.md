# SignQuest — Kịch bản combat goblin & hiệu ứng ra đòn bằng ký hiệu

Phạm vi: **AI ngoài thế giới chỉ cho goblin trong scene** (Goblin lạc, Goblin1/2, Goblin lang thang — nhận theo tên
có chữ "Goblin"). Cinematic ra đòn (mục 3) chạy cho mọi trận quái có nhân vật trên map; rương/cửa giữ nguyên popup.
Phím: **E** vào trận (giữ như tutorial hiện tại), **Space** lướt né (mới), WASD đi.

---

## 1. Hành vi goblin ngoài thế giới (real-time)

### 1.1 Máy trạng thái

```
            thấy Pim (cùng tầng, ≤ 3.5 ô)                      Pim trong tầm 1.1 ô
 [Đứng chơi] ──────────────► [Phát hiện "!"] ──► [Đuổi] ─────────────────────► [Gồng đòn: vùng đỏ to dần]
   ▲   │ 1–2.5 s                 0.45 s            │  Pim chạy xa nhà > 7 ô / đổi tầng      │ 0.9 s
   │   ▼                                           ▼                                         ▼
 [Đi loanh quanh] ◄──────────────────────── [Về nhà] ◄───── [Hồi sức 1.2 s] ◄──────── [Ra đòn: trúng ai trong vùng]
```

| Trạng thái | Hành vi | Anim |
|---|---|---|
| Đứng chơi | đứng 1–2.5 s | Idle |
| Đi loanh quanh | chọn điểm ngẫu nhiên trong bán kính 2.5 ô quanh "nhà" (vị trí đặt trong scene) | Walk |
| Phát hiện | icon **"!"** (ETFX `WarningExclamation`) trên đầu, nảy người, quay mặt về Pim | Ready |
| Đuổi | chạy tới Pim, dừng cách 1.1 ô | Run |
| Gồng đòn | **vùng đánh đỏ to dần từ 0 → bán kính 1.3 ô trong 0.9 s**, viền nhấp nháy nhanh dần, goblin rung người. Lần đầu hiện gợi ý *"Space · Lướt né!"* | Ready |
| Ra đòn | chém; Pim còn trong vùng và không đang lướt → −10 HP (HP không xuống dưới 10, như luật cũ), Pim giật lùi, màn hình rung, viền đỏ | Attack |
| Hồi sức | đứng 1.2 s — **cửa sổ để Pim bấm E** | Ready |
| Về nhà | Pim xa nhà > 7 ô hoặc đổi tầng → đi về nhà rồi quay lại đi loanh quanh | Walk |
| Trong trận ký hiệu | đứng yên, nhìn Pim, mọi AI dừng | Ready |

**Không bao giờ đánh ngay**: mọi đòn ngoài thế giới đều phải qua bước "gồng đòn" có vùng hiện rõ, đủ thời gian để
người chơi thấy và lướt ra. Trong lúc gồng / ra đòn, lời nhắc **E** bị ẩn (không vào trận giữa đòn để trốn né).

### 1.2 Đi hợp lý với địa hình (một tầng, không nhảy)

Goblin biết mình đang ở tầng nào (tầng cao nhất có mặt cỏ dưới chân lúc khởi động). Một ô "đi được" khi:

1. tầng cao nhất có cỏ ở ô đó **đúng bằng tầng của goblin** (không đi ra mép rồi rơi xuống, không leo lên tầng trên);
2. ô không nằm trong tilemap va chạm của tầng đó (mép vách, nước) và không bị vách tầng cao hơn che;
3. không có prop (cây, nhà, đá…) chồng lên chân.

Điểm đến chỉ được chọn khi cả đoạn thẳng tới đó (lấy mẫu mỗi 0.25 ô) đều đi được; đang đi mà bước kế tiếp không đi
được thì dừng và chọn điểm khác. Pim ở tầng khác → goblin không phát hiện (không đuổi qua vách).

### 1.3 Lướt (dash) của Pim — phím Space

* Quãng ~2.2 ô trong 0.18 s theo hướng đang đi (đứng yên: hướng đang nhìn).
* **Bất tử 0.28 s** (đòn goblin trượt), hồi chiêu 0.7 s.
* Va vào vách / prop thì dừng như đi bộ (không lướt xuyên mép tầng).
* Hiệu ứng: 3 bóng mờ xanh (copy dáng hiện tại của nhân vật, mờ dần), bụi ở chân.

---

## 2. Vào trận ký hiệu (bấm E)

1. **Intro 0.6 s**: viền đen điện ảnh trượt vào (letterbox), camera dời về giữa Pim–goblin và zoom vào 75 %, hai
   bên quay mặt nhau, thế Ready. Thanh máu boss trượt xuống từ trên. Chữ **"SIGN STANCE!"** đập vào giữa màn hình.
2. Popup Sign Stance mở như cũ (thời gian ×0.25, đồng hồ quái ra đòn, gợi ý, Tab = gợi ý tiếp).
3. Đồng hồ trong popup hết = goblin đánh: popup rung + viền đỏ chớp + −HP (đây là "telegraph" của trạng thái trong popup).

---

## 3. Ra đòn bằng ký hiệu — 4 mức

| Mức | Điểm | Sát thương | Thời lượng cinematic |
|---|---|---|---|
| **Tịt** | < 60 (ký sai) | 0 | không rời popup (0.6 s) |
| **Thường** | 60–74 | 7 | ~1.4 s |
| **Mạnh** | 75–89 | 10 | ~1.8 s |
| **Perfect** | ≥ 90 | 14 | ~2.4 s |

### 3.1 Kịch bản cinematic (Thường / Mạnh / Perfect)

| t (s) | Pim | Goblin | Camera / UI | FX (ETFX + Tiny Swords) |
|---|---|---|---|---|
| 0.00 | — | — | **Chữ khen bay lên** + khung màu theo mức chớp viền màn hình; popup **thu xuống** (không đóng) | — |
| 0.25 | thế Ready, quay về goblin | Ready | zoom vào Pim (60 % / 55 % / 50 %), letterbox dày hơn với Perfect | Charge: `MagicChargeBlue` / `MagicChargeYellow` / `MagicChargeYellow` + `LevelupCylinderYellow` (Perfect) |
| 0.55–0.85 | anim **Attack** | — | camera bám theo đạn | đạn: `MagicMissileSoftBlue` / `FireballMissileFire` / `NovaMissileFire` bay 0.25 s |
| chạm | — | anim **Hit**, chớp đỏ, nảy scale, bị đẩy lùi 0.25–0.6 ô | **hitstop** 0.06 / 0.09 / 0.14 s, rung camera tăng theo mức | `ToonPunchMedium`+`RoundHitBlue` / `ToonPunchHeavy`+`StarExplosionOrange`+chữ `Pow` / `ToonRadialPunchExtreme`+`StarIntenseExplosionOrange`+`MagicPillarBlastYellow`+chữ `KaPow` |
| +0.05 | — | số sát thương **"-10"** nảy lên đầu (Perfect: "CRITICAL -14" vàng to) | thanh máu boss: tụt ngay, vệt trắng tụt theo sau 0.35 s, rung thanh, chấm "đòn còn lại" vỡ 1 chấm | `StunnedCirclingStars` (Perfect) |
| +0.5 | về Ready | Ready | camera về khung hai người, popup **trượt lên lại** với ký hiệu tiếp theo | — |

**Hạ gục (máu về 0)** thay đoạn cuối: slow-mo ×0.3 trong 0.8 s, camera zoom thẳng vào goblin, anim **Die**,
`SoulCuteDeath` + `GlitterExplosionYellow`, chữ khổng lồ **"K.O.!"**, thanh máu vỡ, rồi trận kết thúc
(thưởng coin/EXP như cũ, goblin biến mất).

### 3.2 Tịt đòn

Không rời popup: chữ **"OOPS!"** xám rung lắc, khung xám chớp, popup lắc ngang; hint tăng mức như cũ.
Toast giải thích lỗi giữ nguyên (đó là phần dạy).

### 3.3 Chữ khen (hyper-casual)

* Font: font của popup (có dấu tiếng Việt), **chữ phồng**: viền dày tối (outline 0.3), bóng đổ (underlay), dải màu
  2 tông trên-dưới (vertex gradient), xoay lệch ngẫu nhiên ±8°.
* Chuyển động: scale 0 → 1.35 → 1 (OutBack, 0.25 s), lắc nhẹ, bay lên 140 px trong 0.9 s, mờ dần cuối.
* Sau chữ: **tia sáng xoay (sunburst)** cùng màu + vòng sáng nở ra; Perfect thêm ngôi sao lấp lánh.
* Câu theo mức (ngẫu nhiên):
  * Perfect (vàng → hồng): `PERFECT!`, `AMAZING!`, `UNSTOPPABLE!`, `INCREDIBLE!`
  * Mạnh (cam → đỏ): `GREAT!`, `AWESOME!`, `SUPER!`, `EXCELLENT!`
  * Thường (xanh lá → xanh dương): `GOOD!`, `NICE!`, `COOL!`
  * Tịt (xám): `OOPS!`, `MISS!`, `SO CLOSE!`
* **Khung màn hình**: 4 cạnh gradient màu theo mức chớp vào rồi tắt (0.5 s), Perfect chớp 2 lần.

---

## 4. Quái cần > 1 đòn: hiển thị máu & popup

Vấn đề của "đóng/mở popup mỗi đòn": nhấp nháy, mất bối cảnh, người chơi không cảm được máu quái tụt bao nhiêu.

| Phương án | Mô tả | Ưu | Nhược |
|---|---|---|---|
| A. Đóng/mở popup mỗi đòn | (ý tưởng ban đầu) | dễ làm | rối mắt, chậm, mất trạng thái camera |
| **B. Thu/duỗi popup + thanh máu boss** *(đã làm)* | popup không đóng mà **trượt xuống + mờ** 0.25 s khi ra đòn, cinematic chạy trên thế giới, rồi **trượt lên** với ký hiệu mới. Thanh máu boss cố định trên cùng trong suốt phần thế giới: tụt ngay + vệt trắng tụt chậm, **chấm "số đòn còn lại"** (ước theo đòn Mạnh), số HP. Thanh máu trong popup cũng có vệt trắng tụt chậm | liền mạch, thấy rõ máu, không phải đổi layout popup | popup vẫn chiếm màn hình lúc ký |
| C. Dock dưới đáy (kiểu Gunny) | bỏ popup toàn màn hình khi đánh quái: thế giới chiếm 2/3 trên (hai nhân vật + thanh máu), 1/3 dưới là "bàn điều khiển": camera tay, thẻ ký hiệu, gợi ý, đồng hồ quái | đẹp nhất về lâu dài, luôn thấy quái, cinematic không cần thu popup | phải dựng lại prefab popup Encounter |
| D. Chỉ ảnh quái trong popup | quái bị đánh ngay trong khung ảnh của popup | ít việc | ít "wow", không tận dụng nhân vật trên map |

**Đề xuất**: dùng **B** ngay (đã làm trong lần này), lên kế hoạch chuyển sang **C** khi làm lại UI combat
(cùng `ISignStrikePresenter`, chỉ đổi phần UI — cinematic, thanh máu boss, chữ khen dùng lại nguyên vẹn).

---

## 5. Kiến trúc code

| File | Assembly | Vai trò |
|---|---|---|
| `Game/Combat/CombatStage.cs` | SignQuest.Game | cầu nối: `ISignStrikePresenter`, `StrikeInfo`, `StrikeTier`, máu Pim |
| `Game/Flows/EncounterFlow.cs` | SignQuest.Game | gọi Engage / Strike / Fizzle / MonsterHit / Disengage thay cho toast + chờ 1.2 s |
| `Scripts/Combat/GoblinBrain.cs` | Assembly-CSharp | AI ngoài thế giới |
| `Scripts/Combat/AttackTelegraph.cs` | Assembly-CSharp | vùng đánh to dần |
| `Scripts/Combat/SignStrikeDirector.cs` | Assembly-CSharp | cinematic (camera, anim, FX, hitstop) |
| `Scripts/Combat/CombatHud.cs` | Assembly-CSharp | letterbox, thanh máu boss, chữ khen, khung, số sát thương |
| `Scripts/Combat/CombatFx.cs` + `CombatFxLibrary` | Assembly-CSharp | spawn prefab ETFX, tự chuyển material built-in → URP |
| `Scripts/Combat/CombatCamera.cs` | Assembly-CSharp | zoom / bám / rung Cinemachine |
| `Scripts/Combat/CombatBootstrap.cs` | Assembly-CSharp | tự gắn GoblinBrain cho goblin + tạo Director khi scene load |
| `Scripts/Character/Player/Player.cs` | Assembly-CSharp | thêm Dash (Space) |
| `Scripts/Combat/Demo/CombatDemo.cs` + `Scripts/Editor/CombatDemoBuilder.cs` | — | scene demo |

## 6. Scene demo

`Tools > SignQuest > Combat > Build Combat Demo Scene` → `Assets/_GAME/Scenes/CombatDemo.unity` (map thật + 1 goblin
gần Pim + popup Encounter + camera nhận diện). Play:

* đi tới goblin, nó sẽ phát hiện / đuổi / gồng đòn → **Space** lướt né; **E** khi đứng gần để vào trận.
* trong popup ký hiệu bằng camera; để test nhanh không cần camera: **1** Tịt · **2** Thường · **3** Mạnh · **4** Perfect,
  F5/F6 đúng/sai như cũ. **R** hồi sinh goblin.

## 7. Lưu ý kỹ thuật

* ETFX trong project dùng shader built-in (`Particles/Standard Unlit`). `CombatFx` tự đổi sang
  `Universal Render Pipeline/Particles/Unlit` lúc spawn. Cách sạch hơn: import
  `Assets/Epic Toon FX/Upgrade/ETFX 2019.4.24f1 URP Upgrade.unitypackage`.
* Khi build bản chạy ngoài editor: thêm shader `Universal Render Pipeline/Particles/Unlit` vào *Always Included Shaders*
  (hoặc import gói URP ở trên).
* Chạy `Tools > SignQuest > Combat > Build FX Library` một lần (builder demo tự chạy) để tạo
  `Assets/Resources/CombatFxLibrary.asset`.
