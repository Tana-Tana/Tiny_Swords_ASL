# SignQuest SoundManager + Sound Board — Design Spec

**Ngày:** 2026-12-18
**Trạng thái:** Chờ review
**Hạn:** buổi bảo vệ trước hội đồng. Phạm vi giữ gọn (người dùng chọn).
**Nhánh:** `base-game-plan2`. Không tự commit (người dùng tự commit).

---

## 1. Ý định

Game gần như im lặng: code `_GAME` không phát tiếng nào. Chỉ có tiếng phép thuật, và tiếng đó lọt vào từ AudioSource `Play On Awake` có sẵn trong prefab Epic Toon FX, không qua code nào cả (nên chồng 3–4 tiếng nổ cùng lúc và không chỉnh được).

Cách chia việc (người dùng quyết định):
- **Claude gắn sẵn lời gọi phát âm thanh theo key** ở mọi chỗ trong game cần tiếng.
- **Người dùng kéo file âm thanh vào key** trong một cửa sổ tool. Key chưa có file → im lặng, không lỗi. "Có tiếng hay không là do tôi kéo."

Mục đích: game có tiếng cho buổi bảo vệ, ưu tiên những gì hội đồng thấy trong `Docs/SignQuest — Kịch bản demo trước hội đồng.md`.

## 2. Mục tiêu, phi mục tiêu, phản mục tiêu

**Mục tiêu**
- Một hệ thống âm thanh duy nhất cho cả nhạc nền và tiếng hiệu ứng, gọi được từ mọi assembly (Game, UI, code combat trong Assembly-CSharp).
- Cửa sổ **Tools > SignQuest > Sound Board**: thấy toàn bộ key, key nào thiếu, kéo thả clip, nghe thử, chỉnh âm lượng.
- Mọi key đã được gọi ở đúng chỗ trong game ngay khi xong, kể cả key chưa có clip.
- Tiếng phép thuật hiện có không mất: điền sẵn vào key mới.

**Phi mục tiêu**
- Màn hình cài đặt âm lượng trong game.
- Nhạc riêng theo từng vùng trên map (chỉ có nhạc theo ngữ cảnh, §5).
- Âm thanh 3D / theo vị trí (game 2D, mọi tiếng đều 2D).
- AudioMixer, ducking, hiệu ứng DSP.
- Tiếng cho các scene thử UI (`UITest_*`) và `CombatDemo`.

**Phản mục tiêu** (chạy được nhưng vẫn là thất bại)
- Thiếu clip mà game ra lỗi, spam Console, hoặc treo.
- Âm thanh làm chậm hay giật game lúc demo (nhận diện ASL cần khung hình đều).
- Người dùng phải mở code hay mò từng prefab để biết còn thiếu tiếng nào.
- Trận đánh ồn hơn bây giờ (chồng tiếng nổ).

## 3. Cách làm (Approaches)

| | Cách | Đánh đổi |
|---|---|---|
| **A (chọn)** | Danh sách key khai báo trong code, kèm mô tả tiếng Việt. Clip lưu trong một asset `SoundLibrary` ở Resources. Cửa sổ Sound Board liệt kê mọi key theo nhóm, tô đỏ key thiếu. | Tool luôn hiện đủ key, kể cả key chưa từng nghe. Thêm key mới phải sửa code (do Claude làm). |
| B | Chỉ dùng Inspector mặc định của asset. Key tự thêm khi game phát tới lần đầu. | Ít code, nhưng phải chơi tới đúng đoạn mới thấy key, khó biết thiếu gì. |
| C | AudioSource gắn trên từng prefab / object scene. | Kiểu Unity quen thuộc, nhưng âm thanh nằm rải rác, không có chỗ xem tổng, không chỉnh chung được. |

Người dùng chọn **A** vì nó đúng cách chia việc ở §1: một chỗ để nhìn là biết thiếu gì.

## 4. Thiết kế

### 4.1 Vị trí code

Assembly mới **`SignQuest.Audio`** (`Assets/_GAME/Audio/`), không tham chiếu gì. `autoReferenced: true`, nên code combat (Assembly-CSharp) thấy được. `SignQuest.UI` và `SignQuest.Game` thêm tham chiếu tới nó. Phần editor nằm trong `SignQuest.Audio.Editor`. Test logic thuần nằm trong `SignQuest.Audio.Tests.Editor`.

### 4.2 Các phần

- **`SoundKeys`**: nguồn duy nhất của key. Mỗi key là một `const string` cộng một dòng mô tả: key, nhóm, loại (Music/Sfx), mô tả tiếng Việt, cờ ★ (ưu tiên cho demo). Danh sách ở §6.
- **`SoundLibrary`** (ScriptableObject, `Assets/Resources/SoundLibrary.asset`):
  - Mỗi mục có `Key`, `Clips[]` (nhiều clip thì chọn ngẫu nhiên, dùng cho bước chân, tiếng bị đánh), `Volume` (0–1), `PitchJitter` (0–0.2).
  - Thêm âm lượng tổng `MusicVolume` và `SfxVolume`.
  - Thiếu mục, hoặc mục có `Clips` rỗng, thì xem như im lặng.
- **`Sound`** (API tĩnh, gọi ở mọi nơi):
  - `Sound.Play(key)`: phát tiếng một lần (one-shot).
  - `Sound.Music(key)`: đổi nhạc nền, có fade.
  - `Sound.PushMusic(key)` / `Sound.PopMusic(key)`: nhạc theo ngữ cảnh (§5).
  - `Sound.Muted`: bật/tắt toàn bộ tiếng.
  - Gọi khi chưa có gì (không có library, không có clip, đang thoát game) thì không làm gì và không log.
- **`SoundPlayer`** (MonoBehaviour, tự tạo lần đầu gọi `Sound`, `DontDestroyOnLoad`, ẩn khỏi Hierarchy):
  - 2 AudioSource cho nhạc, để crossfade 0,6 s theo thời gian thật (không bị slow-motion của Sign Stance ảnh hưởng).
  - Một pool khoảng 12 AudioSource cho SFX.
  - **Chống chồng tiếng:** cùng một key gọi lại trong vòng 60 ms thì bỏ qua. Mỗi key tối đa 3 tiếng cùng lúc. Pool đầy thì bỏ tiếng mới, không cắt tiếng cũ.
  - Phím **F9** bật/tắt tiếng. F1–F8 đã dùng, F9 còn trống.
  - Project tắt domain reload khi vào Play, nên biến static vẫn sống sót giữa các lần chơi. Mọi trạng thái static của `Sound` phải reset bằng `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`.
  - `SoundHooks` reset ngăn xếp nhạc trong `Game.Start` (để khởi động lại game bằng `RestartGate` thì nhạc bắt đầu lại từ đầu), và gỡ mọi đăng ký sự kiện trong `OnDestroy` của `Game`.
- **Sound Board** (`EditorWindow`, menu `Tools > SignQuest > Sound Board`):
  - Tab hoặc phần gập theo nhóm, có bộ đếm "Thiếu: x/y" và một nút lọc "chỉ hiện key thiếu / chỉ ★".
  - Mỗi dòng: ★, key, mô tả, ô kéo thả clip (thả nhiều clip một lúc thì thêm hết), nút ▶ nghe thử trong Editor, thanh âm lượng.
  - Chưa có `SoundLibrary.asset` thì cửa sổ tự tạo.
  - Sửa trong lúc Play thì có hiệu lực ngay, vì game đọc thẳng asset.
  - Nút **"Điền sẵn từ Epic Toon FX"**: điền các key ở §6 có ghi `(ETFX: …)` vào những key còn rỗng, không ghi đè clip người dùng đã kéo. Asset được tạo lần đầu thì tự chạy nút này một lần.
- **`SoundHooks`** (trong `SignQuest.Game`, tạo trong `Game.Start`): một chỗ đăng ký vào các sự kiện có sẵn và gọi `Sound`, để không phải rải lời gọi khắp các flow. Bảng ở §6 ghi rõ chỗ gắn của từng key.

### 4.3 Tắt tiếng có sẵn trong prefab Epic Toon FX

`CombatFx.Prepare` tắt (`enabled = false`) mọi `AudioSource` trên hiệu ứng vừa tạo. Tiếng chiêu chuyển sang key `skill.*`, và mỗi khoảnh khắc chỉ phát **một** tiếng:
- tụ lực → `skill.charge`
- phóng → `skill.<id>.cast`
- trúng → `skill.<id>.impact`

Trước đây lúc trúng có 3–4 AudioSource kêu cùng lúc (`big`, `hit`, `hit2`, `after`). Giờ chỉ còn một tiếng, mục "trận đánh ồn hơn" ở phản mục tiêu không xảy ra.

## 5. Nhạc nền theo ngữ cảnh

Nhạc là một ngăn xếp ngữ cảnh: lớp trên cùng đang phát, lớp đó kết thúc thì quay lại lớp dưới. Key trên cùng chưa có clip thì im lặng. Không lùi về nhạc lớp dưới, vì nếu lùi thì nhạc combat thiếu sẽ thành nhạc làng, khó nhận ra là đang thiếu clip.

| Ngữ cảnh | Key | Bắt đầu | Kết thúc |
|---|---|---|---|
| Nền | `music.explore` ★ | `Game.Start` | không |
| Hầm D1 | `music.dungeon` | Pim vào vùng hầm D1 (`RegionTracker` đổi vùng; cần thêm event đổi vùng) | rời vùng đó |
| Học Viện | `music.academy` | `AcademyScreen` mở (`UIScreen.Opened`) | đóng |
| Đền | `music.shrine` | `ShrineScreen` mở | đóng |
| Chiến đấu | `music.combat` ★ | `CombatStage.EngagedChanged` (khác null) | `EngagedChanged(null)` |

Thắng trận là tiếng ngắn `combat.victory` (SFX), không phải nhạc.

## 6. Danh sách key và chỗ gắn

★ = cảnh demo có dùng, nên tìm trước. `(ETFX: …)` = được điền sẵn bằng file trong `Assets/Epic Toon FX/Sound/`.

**Nhạc (5):** `music.explore` ★, `music.combat` ★, `music.academy`, `music.shrine`, `music.dungeon`. Gắn theo bảng §5.

**Pim (6)**

| Key | Chỗ gắn |
|---|---|
| `player.step` ★ | `Player` khi `IsMoving`, mỗi 0,38 s khi đi, 0,28 s khi chạy |
| `player.dash` ★ | `Player.Dashed` |
| `player.attack` | `Player.AttackRoutine` |
| `player.hurt` ★ | `SignStrikeDirector.OnWorldHit` và `MonsterStrike` |
| `player.dodge` | `SignStrikeDirector.OnWorldDodge` |
| `player.heal` | `PlayerHeal` khi hồi máu (cạnh `HealNumber`) |

**Goblin (6)**

| Key | Chỗ gắn |
|---|---|
| `goblin.notice` | `GoblinBrain` chuyển sang `Notice` |
| `goblin.windup` ★ | `AttackTelegraph.Play` |
| `goblin.swing` | `GoblinBrain` chuyển sang `Swing` và `CinematicSwing` |
| `goblin.hurt` ★ | `GoblinBrain.TakeHit` (ETFX: impact_metal01) |
| `goblin.die` ★ | `GoblinBrain.Die` (ETFX: explosion_poof) |
| `goblin.respawn` | `GoblinBrain.Revive` (ETFX: spawn) |

**Chiêu ký hiệu (15)**, gắn trong `SignStrikeDirector`

| Key | Chỗ gắn |
|---|---|
| `skill.charge` ★ | lúc spawn `s.{id}.charge` (ETFX: explosion_chargeup) |
| `skill.perfect` | lúc spawn `aura.perfect` (ETFX: explosion_chargeup2) |
| `skill.fire.cast`, `skill.fire.impact` | (ETFX: shoot_fireball2, explosion_fireball2) |
| `skill.meteor.cast`, `skill.meteor.impact` | cast = tiếng rơi từ trời, chưa có file; impact (ETFX: explosion_nuke) |
| `skill.poison.cast`, `skill.poison.impact` | (ETFX: shoot_gas, explosion_poisoncloud) |
| `skill.thunder.cast`, `skill.thunder.impact` | (ETFX: shoot_lightning, explosion_lightning) |
| `skill.dark.cast`, `skill.dark.impact` | (ETFX: shoot_mystic, explosion_soul) |
| `skill.frost.cast`, `skill.frost.impact` | (ETFX: shoot_frost, explosion_frost) |
| `skill.fizzle` ★ | `SignStrikeDirector.Fizzle` (ETFX: explosion_poof) |

`*.cast` phát lúc spawn `s.{id}.fly`. `*.impact` phát lúc spawn `s.{id}.big`, cả ở đòn thường lẫn `KnockOut`.

**Trận đánh (5)**

| Key | Chỗ gắn |
|---|---|
| `combat.engage` ★ | `SignStrikeDirector.Engage` |
| `combat.stun` | lúc spawn `stun` (ETFX: stun01) |
| `combat.ko` ★ | `KnockOut` (ETFX: explosion_plasma) |
| `combat.victory` ★ | `Disengage(won: true)` |
| `combat.loot` ★ | `Loot` (ETFX: explosion_sparkle3) |

**Nhận diện ký hiệu (4)**

| Key | Chỗ gắn |
|---|---|
| `sign.ok` ★ | `SignInputService.AttemptCompleted` khi `Result == Ok`, kể cả lúc kiểm tra camera |
| `sign.wrong` ★ | `AttemptCompleted` khi `Wrong`. `Uncertain` thì im lặng, vì không chắc là sai |
| `sign.learned` ★ | `PlayerProgress.Learned` (ký hiệu vào Sổ) |
| `sign.levelup` | `QuestLog.StepRewarded` khi `levelled` |

**Thế giới và nhiệm vụ (8)**, phần lớn gắn qua `GameEvents.Raised` và `QuestLog`

| Key | Chỗ gắn |
|---|---|
| `world.chest` ★ | event `open:` từ `ChestSpot` |
| `world.door` | `DoorSpot` mở |
| `world.gate` ★ | `GateSpot` mở |
| `world.shrine` ★ | `ShrineScreen` mở |
| `world.warning` | `DungeonWarningScreen` mở |
| `world.area` | event `enter:` (banner vùng mới) |
| `quest.step` | `QuestLog.StepStarted` |
| `quest.complete` ★ | `QuestLog.QuestCompleted` |
| `quest.reward` ★ | `QuestLog.StepRewarded` và `GameContext.Reward` (coin) |

**UI (5)**

| Key | Chỗ gắn |
|---|---|
| `ui.click` ★ | mọi `Button` nằm dưới một `UIScreen`, gắn lúc chạy (không sửa prefab) |
| `ui.open` | `UIScreen.Opened` (popup), trừ HUD |
| `ui.close` | `UIScreen.Closed` |
| `ui.toast` | `Toast.Show` |
| `ui.dialogue` ★ | mỗi lần hiện câu thoại mới trong `DialogueScreen` |

Tổng cộng 55 key. 20 key có clip ETFX điền sẵn.

**Tiếng "phụ".** `ui.open`, `ui.close`, `ui.toast` và `quest.reward` là tiếng phụ (`quest.reward` là quyết định của Claude, để không kêu chồng với tiếng rương / loot): nếu trong 100 ms trước đó đã có một SFX khác phát thì tiếng phụ bị bỏ. Ví dụ mở Đền chỉ kêu `world.shrine`; hoàn thành quest chỉ kêu `quest.complete` chứ không kêu thêm toast. `ui.toast` phát lúc toast thật sự hiện lên màn hình, không phải lúc được xếp hàng.

**Trong trận** (quyết định của Claude): `sign.ok` và `sign.wrong` vẫn phát như ở mọi nơi khác, để phản hồi nhận diện luôn giống nhau. `skill.charge` và `skill.fizzle` đến ngay sau, cách nhau đủ xa để không bị gộp.

## 7. Kiểm thử

- **EditMode test** (logic thuần, không cần clip):
  - `SoundKeys` không trùng key, mọi key có mô tả.
  - Ngăn xếp nhạc: push/pop lồng nhau và pop sai thứ tự.
  - Chống chồng tiếng: cửa sổ 60 ms, tối đa 3 tiếng một key.
  - Key thiếu thì không ném lỗi.
- **Chạy tay trong Unity:** chơi `Game.unity` qua M01 và một trận goblin, Console không có lỗi hay cảnh báo âm thanh. Kéo một clip trong lúc Play thì nghe được ngay. F9 tắt/bật được.

## 8. Để builder tự quyết

- Bố cục chính xác của Sound Board (tab hay phần gập), miễn là có bộ đếm thiếu, bộ lọc, kéo thả nhiều clip và ▶.
- Cách tìm Button trong `UIScreen` để gắn `ui.click` (khi mở màn hình, gắn một lần cho mỗi Button).
- Cách gắn event đổi vùng vào `RegionTracker`, và id của vùng hầm D1 (lấy từ nội dung Chapter01).
- Cách phát thử ▶ trong Editor khi không ở chế độ Play (AudioSource ẩn với HideFlags, hoặc `AudioUtil` qua reflection).
- Vị trí chính xác của lời gọi `ui.dialogue` trong `DialogueScreen` (mỗi lần hiện một câu thoại mới).
- Khi kéo clip có tên bắt đầu bằng `music.` (dài hơn 20 s) vào key nhạc, có thể tự đổi import sang Streaming. Không bắt buộc.
