# SoundManager + Sound Board Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Một hệ thống âm thanh theo key (nhạc nền + SFX) được gọi sẵn ở mọi chỗ trong game, và một cửa sổ Editor để người dùng kéo clip vào key.

**Architecture:**
- Assembly mới `SignQuest.Audio` gồm các phần sau, và được mọi assembly khác gọi:
  - danh sách key (`SoundKeys`);
  - logic thuần, test được: `MusicStack` và `SfxGate`;
  - asset `SoundLibrary` đặt trong Resources;
  - API tĩnh `Sound` cùng một `SoundPlayer` ẩn.
- Code combat (Assembly-CSharp) gọi `Sound.Play` trực tiếp.
- Code Game gom việc đăng ký sự kiện vào `SoundHooks`. Lớp này phát qua `ISoundOut`, nên test được ngoài Unity.
- Editor có cửa sổ `Sound Board` và một bảng điền sẵn clip Epic Toon FX.

**Tech Stack:** Unity 6000.3, C# 9, UGUI, Input System, NUnit (EditMode). Script test ngoài Unity: `Tools~/EditModeTests/game-test.sh`.

**Spec:** `Docs/superpowers/specs/2026-12-18-sound-manager-design.md`

## Global Constraints

- **Không commit.** Người dùng tự commit (ghi nhớ `no-auto-commit`). Mọi bước "Commit" trong skill được thay bằng "để nguyên thay đổi".
- **Key chưa có clip:** im lặng. Không ném lỗi, không `Debug.Log`/`LogWarning`.
- **Mọi tiếng là 2D:** `spatialBlend = 0`.
- **Nhạc:**
  - Crossfade **0,6 s**, tính theo `Time.unscaledDeltaTime`.
  - Key nhạc trên cùng của ngăn xếp không có clip thì im lặng, **không** lùi về nhạc lớp dưới.
- **SFX:**
  - Pool **12** AudioSource.
  - Cùng key trong **60 ms** thì bỏ.
  - Tối đa **3** tiếng cùng lúc cho một key.
  - Pool đầy thì bỏ tiếng mới.
- **Tiếng phụ:** `ui.open`, `ui.close`, `ui.toast`, `quest.reward`. Tiếng phụ bị bỏ nếu một SFX khác **đã phát thật** (có clip) trong **100 ms** trước đó.
  - `quest.reward` là quyết định của Claude, để không kêu chồng với `world.chest` / `combat.loot`.
- **Phím F9:** bật/tắt toàn bộ tiếng (`Sound.Muted`).
- **Static khi tắt domain reload:** project tắt domain reload, nên mọi static của `Sound` phải reset bằng `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- **Âm lượng mặc định:** `MusicVolume = 0.6`, `SfxVolume = 1`. Mỗi mục: `Volume = 1`, `PitchJitter = 0`.
- **Không tạo SoundPlayer khi không chơi:** không tạo khi không chơi và không tạo khi đang thoát.
  - `Sound` tự giữ cờ `_live`. Cờ bật trong `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`, và tắt bằng `Application.quitting` (cũng chạy khi rời Play trong Editor) và trong `ResetStatics`.
  - Lý do: script test ngoài Unity không gọi được API native như `Application.isPlaying` / `AudioListener` / `Time`. Vì vậy mọi lời gọi Unity trong `Sound` phải nằm **sau** bước kiểm `_live`.

## Review Focus

1. **Vào Play lần 2 mà không reload domain.** `SoundPlayer` cũ đã bị huỷ, nên `Sound` phải tạo lại player, không được gọi vào object đã chết. Test: Task 2 `ResetStatics_ClearsPlayerAndMute`.
2. **Khởi động lại game bằng `RestartGate`.** `Game` bị huỷ rồi dựng lại. Hook cũ phải gỡ hết, không kêu đôi. Test: Task 5 `Dispose_StopsAllSounds`.
3. **Slow-motion của Sign Stance (`Time.timeScale` nhỏ hoặc bằng 0).** Fade nhạc vẫn chạy. Kiểm tay ở Task 6, bước 2. Code dùng `unscaledDeltaTime`, và lời gọi này được ghi rõ trong Task 2.
4. **Key nhạc rỗng trên đỉnh ngăn xếp** (chưa có clip combat). Phải im lặng, không phát nhạc làng. Test: Task 1 `Top_IsEmptyKeyEvenIfLowerHasOne`.
5. **Rời Play / thoát game khi goblin hay UI còn gọi `Sound.Play` trong `OnDestroy`/`OnDisable`.** Không được sinh object mới khi đang thoát. Test: Task 2 `Play_WhenNotPlaying_DoesNothing`. Guard `quitting` kiểm tay ở Task 6, bước 4 (Console sạch khi Stop Play).

---

## File Structure

```
Assets/_GAME/Audio/
  SignQuest.Audio.asmdef          refs: Unity.InputSystem; autoReferenced true
  SoundKeys.cs                    key const + SoundKeyInfo + All/Find + SkillCast/SkillImpact
  MusicStack.cs                   ngăn xếp nhạc theo ngữ cảnh (logic thuần)
  SfxGate.cs                      chống chồng tiếng + tiếng phụ (logic thuần)
  SoundLibrary.cs                 ScriptableObject: entries + volume tổng
  ISoundOut.cs                    interface + SoundOut (chuyển tiếp sang Sound)
  Sound.cs                        API tĩnh
  SoundPlayer.cs                  MonoBehaviour ẩn: pool SFX, 2 nguồn nhạc, fade, F9
  Editor/
    SignQuest.Audio.Editor.asmdef refs: SignQuest.Audio; Editor only
    EtfxPrefill.cs                bảng key → tên file Epic Toon FX + Fill()
    SoundLibraryAsset.cs          GetOrCreate() Assets/Resources/SoundLibrary.asset
    SoundBoardWindow.cs           Tools > SignQuest > Sound Board
  Tests/Editor/
    SignQuest.Audio.Tests.Editor.asmdef
    SoundKeysTests.cs  MusicStackTests.cs  SfxGateTests.cs  SoundTests.cs  EtfxPrefillTests.cs
Assets/_GAME/Game/Sound/SoundHooks.cs     đăng ký sự kiện Game → ISoundOut
Assets/_GAME/Game/Tests/Editor/SoundHooksTests.cs
```

Sửa: `Tools~/EditModeTests/game-test.sh`; các asmdef `SignQuest.UI`, `SignQuest.Game`, `SignQuest.Game.Tests.Editor`; các file hook liệt kê ở Task 4–5.

---

### Task 1: Assembly Audio + danh sách key + logic thuần + script test

**Files:**
- Create: `Assets/_GAME/Audio/SignQuest.Audio.asmdef`, `SoundKeys.cs`, `MusicStack.cs`, `SfxGate.cs`
- Create: `Assets/_GAME/Audio/Tests/Editor/SignQuest.Audio.Tests.Editor.asmdef`, `SoundKeysTests.cs`, `MusicStackTests.cs`, `SfxGateTests.cs`
- Modify: `Tools~/EditModeTests/game-test.sh`

**Interfaces:**
- Produces (namespace `SignQuest.Audio`):
  - `enum SoundKind { Sfx, Music }`
  - `sealed class SoundKeyInfo { string Key; string Group; SoundKind Kind; string Description; bool Priority; }`, bất biến, với constructor đủ 5 tham số.
  - `static class SoundKeys`:
    - một `public const string` cho mỗi key trong bảng dưới (tên PascalCase, ví dụ `GoblinDie = "goblin.die"`);
    - `IReadOnlyList<SoundKeyInfo> All`;
    - `SoundKeyInfo Find(string key)` (trả về null nếu không có);
    - `string SkillCast(string skillId)` → `"skill."+id+".cast"`;
    - `string SkillImpact(string skillId)`;
    - `static readonly string[] SkillIds = { "fire","meteor","poison","thunder","dark","frost" }`.
  - `sealed class MusicStack`:
    - `string Top { get; }` (null khi rỗng);
    - `bool Reset(string baseKey)`;
    - `bool Push(string key)`;
    - `bool Pop(string key)`: gỡ lần xuất hiện **trên cùng** của key đó, dù key không nằm ở đỉnh; pop key không có trong ngăn xếp thì không làm gì.
    - Cả ba hàm trả về `true` khi `Top` đổi.
  - `sealed class SfxGate`:
    - `const float SameKeyWindow = 0.06f`;
    - `const int MaxPerKey = 3`;
    - `const float SoftWindow = 0.1f`;
    - `static bool IsSoft(string key)`;
    - `bool TryPass(string key, float now, int activeOfKey)`: chỉ gọi khi key có clip; khi trả về true thì ghi nhận là đã phát;
    - `void Clear()`.

Bảng key (Group / Kind / ★ / mô tả, đúng thứ tự này; `All.Count == 55`):

| Group | Key | ★ | Mô tả |
|---|---|---|---|
| Nhạc nền (Music) | music.explore | ★ | Nhạc khám phá làng, map |
| | music.combat | ★ | Nhạc trận đánh goblin |
| | music.academy | | Nhạc Học Viện |
| | music.shrine | | Nhạc Đền Ghi Nhớ |
| | music.dungeon | | Nhạc hầm D1 |
| Pim | player.step | ★ | Bước chân (nên kéo 3–4 clip) |
| | player.dash | ★ | Lướt né (dash) |
| | player.attack | | Vung kiếm |
| | player.hurt | ★ | Pim bị đánh trúng |
| | player.dodge | | Né được đòn goblin |
| | player.heal | | Hồi máu |
| Goblin | goblin.notice | | Goblin phát hiện Pim |
| | goblin.windup | ★ | Goblin lấy đà đánh |
| | goblin.swing | | Goblin vung chùy |
| | goblin.hurt | ★ | Goblin trúng đòn |
| | goblin.die | ★ | Goblin chết |
| | goblin.respawn | | Goblin hồi sinh |
| Chiêu ký hiệu | skill.charge | ★ | Tụ lực (mọi chiêu) |
| | skill.perfect | | Hào quang Perfect Sign |
| | skill.{id}.cast ×6 | | Hỏa cầu/Thiên thạch (tiếng rơi)/Độc dược/Sấm sét/Hắc ám/Băng giá: phóng |
| | skill.{id}.impact ×6 | | …: trúng đích |
| | skill.fizzle | ★ | Ký sai, chiêu xịt |
| Trận đánh | combat.engage | ★ | Vào trận |
| | combat.stun | | Goblin choáng |
| | combat.ko | ★ | Hạ gục goblin |
| | combat.victory | ★ | Thắng trận (nhạc ngắn 2–4 s) |
| | combat.loot | ★ | Rơi đồ, xu |
| Nhận diện | sign.ok | ★ | Ký đúng |
| | sign.wrong | ★ | Ký sai (nhẹ, đừng gắt) |
| | sign.learned | ★ | Ký hiệu vào Sổ |
| | sign.levelup | | Lên cấp |
| Thế giới & nhiệm vụ | world.chest | ★ | Mở rương |
| | world.door | | Mở cửa |
| | world.gate | ★ | Mở cổng lâu đài |
| | world.shrine | ★ | Kích hoạt Đền |
| | world.warning | | Cảnh báo cửa hầm |
| | world.area | | Vào vùng mới |
| | quest.step | | Bước nhiệm vụ mới |
| | quest.complete | ★ | Hoàn thành nhiệm vụ |
| | quest.reward | ★ | Nhận thưởng coin/EXP |
| Giao diện | ui.click | ★ | Bấm nút |
| | ui.open | | Mở popup |
| | ui.close | | Đóng popup |
| | ui.toast | | Thông báo nhỏ |
| | ui.dialogue | ★ | Câu thoại mới |

Mô tả ×6 của skill: `"Hỏa cầu: phóng"`, `"Thiên thạch: tiếng rơi từ trời"`, `"Độc dược: phóng"`, `"Sấm sét: phóng"`, `"Hắc ám: phóng"`, `"Băng giá: phóng"`, và `"<Tên>: trúng đích"` cho impact.

- [ ] **Step 1: Sửa `game-test.sh`** (đã thử, chạy được):
  - thêm `-r:$U/NetStandard/compat/2.1.0/shims/netfx/mscorlib.dll -r:$P/Assets/Plugins/Demigiant/DOTween/DOTween.dll` vào đầu `LIBS`;
  - xoá dòng `c SignQuest.Demo …` và mọi `-r:"$OUT/SignQuest.Demo.dll"` (thư mục `Assets/_GAME/Demo` đã bị xoá);
  - biên dịch `SignQuest.Audio` (`-r:$S/Unity.InputSystem.dll`, nguồn `find "$G/Audio" -name "*.cs" -not -path "*/Editor/*" -not -path "*/Tests/*"`) **trước** `SignQuest.UI`, và thêm `-r:$OUT/SignQuest.Audio.dll` vào `R`;
  - biên dịch `SignQuest.Audio.Editor` (với `$ED`) và `SignQuest.Audio.Tests.Editor` (với `-define:UNITY_INCLUDE_TESTS` + nunit);
  - chạy thêm khối `== SignQuest.Audio.Tests.Editor`, và tính kết quả của nó vào dòng kết luận cuối.
- [ ] **Step 2: Chạy script.** Lệnh: `sh "Tools~/EditModeTests/game-test.sh"`. Kỳ vọng: `COMPILE OK`; UI `passed 203, failed 10` (10 test chỉ chạy trong Unity, đã biết); Game `passed 164, failed 0`; DemoTools `passed 25, failed 0`.
- [ ] **Step 3: Viết test (đỏ).**

```csharp
// SoundKeysTests
[Test] public void All_Has55UniqueKeys() { Assert.AreEqual(55, SoundKeys.All.Count); Assert.AreEqual(55, SoundKeys.All.Select(k => k.Key).Distinct().Count()); }
[Test] public void EveryKey_HasGroupAndDescription() { foreach (var k in SoundKeys.All) { Assert.IsNotEmpty(k.Group, k.Key); Assert.IsNotEmpty(k.Description, k.Key); } }
[Test] public void MusicKeys_AreMusicKind() { Assert.That(SoundKeys.All.Where(k => k.Key.StartsWith("music.")), Has.All.Matches<SoundKeyInfo>(k => k.Kind == SoundKind.Music)); Assert.AreEqual(5, SoundKeys.All.Count(k => k.Kind == SoundKind.Music)); }
[Test] public void SkillHelpers_MatchListedKeys() { foreach (var id in SoundKeys.SkillIds) { Assert.NotNull(SoundKeys.Find(SoundKeys.SkillCast(id))); Assert.NotNull(SoundKeys.Find(SoundKeys.SkillImpact(id))); } }
[Test] public void Priority_Count() => Assert.AreEqual(24, SoundKeys.All.Count(k => k.Priority));
[Test] public void Find_Unknown_ReturnsNull() => Assert.IsNull(SoundKeys.Find("nope"));

// MusicStackTests
[Test] public void Reset_SetsTop() { var s = new MusicStack(); Assert.IsTrue(s.Reset("music.explore")); Assert.AreEqual("music.explore", s.Top); }
[Test] public void PushPop_ReturnsToBase() { var s = new MusicStack(); s.Reset("a"); Assert.IsTrue(s.Push("b")); Assert.IsTrue(s.Pop("b")); Assert.AreEqual("a", s.Top); }
[Test] public void Pop_OutOfOrder_KeepsTop() { var s = new MusicStack(); s.Reset("a"); s.Push("dungeon"); s.Push("combat"); Assert.IsFalse(s.Pop("dungeon")); Assert.AreEqual("combat", s.Top); s.Pop("combat"); Assert.AreEqual("a", s.Top); }
[Test] public void Pop_Missing_NoChange() { var s = new MusicStack(); s.Reset("a"); Assert.IsFalse(s.Pop("x")); Assert.AreEqual("a", s.Top); }
[Test] public void Push_SameAsTop_NoChange() { var s = new MusicStack(); s.Reset("a"); Assert.IsFalse(s.Push("a")); s.Pop("a"); Assert.AreEqual("a", s.Top); }
[Test] public void Top_IsEmptyKeyEvenIfLowerHasOne() { var s = new MusicStack(); s.Reset("music.explore"); s.Push("music.combat"); Assert.AreEqual("music.combat", s.Top); }

// SfxGateTests
[Test] public void SameKey_Within60ms_Blocked() { var g = new SfxGate(); Assert.IsTrue(g.TryPass("goblin.hurt", 1f, 0)); Assert.IsFalse(g.TryPass("goblin.hurt", 1.05f, 1)); Assert.IsTrue(g.TryPass("goblin.hurt", 1.07f, 1)); }
[Test] public void MaxThreePerKey() { var g = new SfxGate(); Assert.IsFalse(g.TryPass("player.step", 5f, 3)); Assert.IsTrue(g.TryPass("player.step", 5f, 2)); }
[Test] public void Soft_SkippedAfterOtherSfx() { var g = new SfxGate(); g.TryPass("world.shrine", 2f, 0); Assert.IsFalse(g.TryPass("ui.open", 2.05f, 0)); Assert.IsTrue(g.TryPass("ui.open", 2.2f, 0)); }
[Test] public void Soft_AlsoYieldsToSoft() { var g = new SfxGate(); g.TryPass("ui.toast", 3f, 0); Assert.IsFalse(g.TryPass("ui.open", 3.05f, 0)); } // any played SFX counts, soft ones included
[Test] public void Soft_Keys() { Assert.IsTrue(SfxGate.IsSoft("ui.open")); Assert.IsTrue(SfxGate.IsSoft("ui.close")); Assert.IsTrue(SfxGate.IsSoft("ui.toast")); Assert.IsTrue(SfxGate.IsSoft("quest.reward")); Assert.IsFalse(SfxGate.IsSoft("ui.click")); }
[Test] public void Clear_ForgetsHistory() { var g = new SfxGate(); g.TryPass("a", 1f, 0); g.Clear(); Assert.IsTrue(g.TryPass("a", 1.01f, 0)); }
```

- [ ] **Step 4: Chạy script.** Kỳ vọng: biên dịch Audio.Tests lỗi vì chưa có type.
- [ ] **Step 5: Viết code.** Tạo asmdef (`autoReferenced: true`, refs `Unity.InputSystem`) và ba file. `SoundKeys.All` dựng một lần từ bảng trên. Nhóm skill sinh từ `SkillIds` và một mảng tên tiếng Việt cùng thứ tự.
- [ ] **Step 6: Chạy script.** Kỳ vọng: `== SignQuest.Audio.Tests.Editor` với `failed 0`. Các khối khác giữ nguyên như Step 2.
- [ ] **Step 7: Để nguyên thay đổi** (không commit).

---

### Task 2: Thư viện âm thanh + API phát

**Files:**
- Create: `Assets/_GAME/Audio/SoundLibrary.cs`, `ISoundOut.cs`, `Sound.cs`, `SoundPlayer.cs`, `Tests/Editor/SoundTests.cs`

**Interfaces:**
- Consumes: `SoundKeys`, `MusicStack`, `SfxGate` (Task 1).
- Produces:
  - `[Serializable] sealed class SoundEntry { string Key; List<AudioClip> Clips = new(); [Range(0,1)] float Volume = 1; [Range(0,0.2f)] float PitchJitter = 0; bool HasClip => Clips.Any(c => c != null); }`
  - `[CreateAssetMenu] sealed class SoundLibrary : ScriptableObject`:
    - `const string ResourcePath = "SoundLibrary"`;
    - `List<SoundEntry> Entries`;
    - `[Range(0,1)] float MusicVolume = 0.6f`, `SfxVolume = 1f`;
    - `SoundEntry Find(string key)`;
    - `SoundEntry GetOrAdd(string key)`;
    - `static SoundLibrary Load()`: cache, dùng `Resources.Load`.
  - `interface ISoundOut { void Play(string key); void Music(string key); void PushMusic(string key); void PopMusic(string key); }` và `sealed class SoundOut : ISoundOut` (chuyển tiếp sang `Sound`; `static readonly SoundOut Instance`).
  - `static class Sound`:
    - `void Play(string key)`;
    - `void Music(string key)` (= `MusicStack.Reset`);
    - `void PushMusic(string key)`, `void PopMusic(string key)`;
    - `bool Muted { get; set; }`;
    - `internal static void ResetStatics()`, đánh dấu `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`; reset player, mute, stack, gate, cache library;
    - `internal static bool HasPlayer`;
    - `internal static MusicStack Stack`.
  - `sealed class SoundPlayer : MonoBehaviour` (internal), có `void PlayOneShot(SoundEntry e, float sfxVolume)` và `void SetMusic(SoundEntry eOrNull, float musicVolume)`.

- [ ] **Step 1: Viết test (đỏ).**

```csharp
[SetUp] public void Reset() => Sound.ResetStatics();
[Test] public void Play_WhenNotPlaying_DoesNothing() { Assert.DoesNotThrow(() => Sound.Play(SoundKeys.GoblinDie)); Assert.IsFalse(Sound.HasPlayer); }
[Test] public void Play_UnknownOrNullKey_DoesNotThrow() { Assert.DoesNotThrow(() => Sound.Play(null)); Assert.DoesNotThrow(() => Sound.Play("nope")); }
[Test] public void MusicCalls_UpdateStackEvenWithoutPlayer() { Sound.Music(SoundKeys.MusicExplore); Sound.PushMusic(SoundKeys.MusicCombat); Assert.AreEqual(SoundKeys.MusicCombat, Sound.Stack.Top); Sound.PopMusic(SoundKeys.MusicCombat); Assert.AreEqual(SoundKeys.MusicExplore, Sound.Stack.Top); }
[Test] public void ResetStatics_ClearsPlayerAndMute() { Sound.Muted = true; Sound.Music("music.explore"); Sound.ResetStatics(); Assert.IsFalse(Sound.Muted); Assert.IsNull(Sound.Stack.Top); Assert.IsFalse(Sound.HasPlayer); }
```

Cần `[assembly: InternalsVisibleTo("SignQuest.Audio.Tests.Editor")]` trong `Assets/_GAME/Audio/AssemblyInfo.cs`.

- [ ] **Step 2: Chạy script.** Kỳ vọng: biên dịch lỗi.
- [ ] **Step 3: Viết code.**
  - **`Sound.Play`:** thoát sớm khi key rỗng, `Muted` hoặc `!_live`. Tiếp đó tìm entry bằng `SoundLibrary.Load()?.Find(key)` và thoát nếu `entry == null || !entry.HasClip`. Lấy player theo kiểu lazy: kiểm tra Unity-null (`player == null`) rồi tạo lại. Sau đó gọi `gate.TryPass(key, Time.unscaledTime, player.ActiveOf(key))`. Qua cổng thì gọi `player.PlayOneShot`.
  - **Các hàm nhạc:** cập nhật `Stack`. Nếu `Top` đổi và đang chơi thì gọi `player.SetMusic(Find(Top), MusicVolume)`. Entry null hoặc không có clip thì fade về im lặng.
  - **`SoundPlayer`:**
    - tạo bằng `new GameObject("[Sound]")` với `hideFlags = HideAndDontSave`, rồi `DontDestroyOnLoad`;
    - 12 AudioSource SFX và 2 AudioSource nhạc (`loop = true`), tất cả `spatialBlend = 0`, `playOnAwake = false`;
    - mỗi nguồn SFX nhớ key đang phát để `ActiveOf` đếm, nguồn còn `isPlaying` mới tính;
    - clip chọn ngẫu nhiên trong `Clips`, pitch = `1 ± PitchJitter`;
    - crossfade 0,6 s trong `Update` bằng `Time.unscaledDeltaTime`;
    - F9 đọc qua `Keyboard.current.f9Key.wasPressedThisFrame` để đảo `Sound.Muted`;
    - setter `Sound.Muted` chỉ lưu cờ, rồi nếu `_live` và có player thì player đặt `AudioListener.volume = Muted ? 0 : 1`. `SoundPlayer.Awake` áp lại cờ này, và `ResetStatics` không gọi API Unity nào;
    - `OnDestroy` không gọi lại vào `Sound`.
- [ ] **Step 4: Chạy script.** Kỳ vọng: Audio tests `failed 0`, các khối khác không đổi.
- [ ] **Step 5: Để nguyên thay đổi.**

---

### Task 3: Sound Board + điền sẵn từ Epic Toon FX

**Files:**
- Create: `Assets/_GAME/Audio/Editor/SignQuest.Audio.Editor.asmdef`, `EtfxPrefill.cs`, `SoundLibraryAsset.cs`, `SoundBoardWindow.cs`
- Create: `Assets/_GAME/Audio/Tests/Editor/EtfxPrefillTests.cs`; asmdef test thêm ref `SignQuest.Audio.Editor`.

**Interfaces:**
- Consumes: `SoundKeys`, `SoundLibrary`, `SoundEntry`.
- Produces:
  - `static class EtfxPrefill`:
    - `const string Folder = "Assets/Epic Toon FX/Sound/"`;
    - `static readonly IReadOnlyDictionary<string,string> Map` (key → tên file không đuôi);
    - `int Fill(SoundLibrary lib)`: chỉ điền entry chưa có clip, trả về số key được điền.
  - `static class SoundLibraryAsset`:
    - `const string Path = "Assets/Resources/SoundLibrary.asset"`;
    - `SoundLibrary GetOrCreate()`: tạo mới thì gọi `EtfxPrefill.Fill` một lần.
  - Menu `Tools/SignQuest/Sound Board`.

`Map` (20 mục, đúng như sau; tiền tố `etfx_`):

```
goblin.hurt→impact_metal01  goblin.die→explosion_poof  goblin.respawn→spawn
skill.charge→explosion_chargeup  skill.perfect→explosion_chargeup2  skill.fizzle→explosion_poof
skill.fire.cast→shoot_fireball2  skill.fire.impact→explosion_fireball2  skill.meteor.impact→explosion_nuke
skill.poison.cast→shoot_gas  skill.poison.impact→explosion_poisoncloud
skill.thunder.cast→shoot_lightning  skill.thunder.impact→explosion_lightning
skill.dark.cast→shoot_mystic  skill.dark.impact→explosion_soul
skill.frost.cast→shoot_frost  skill.frost.impact→explosion_frost
combat.stun→stun01  combat.ko→explosion_plasma  combat.loot→explosion_sparkle3
```

- [ ] **Step 1: Viết test (đỏ).**

```csharp
[Test] public void Map_Has20Entries() => Assert.AreEqual(20, EtfxPrefill.Map.Count);
[Test] public void Map_KeysAreKnownSfx() { foreach (var k in EtfxPrefill.Map.Keys) { var info = SoundKeys.Find(k); Assert.NotNull(info, k); Assert.AreEqual(SoundKind.Sfx, info.Kind, k); } }
[Test] public void Map_FilesExistOnDisk() { foreach (var f in EtfxPrefill.Map.Values) Assert.IsTrue(File.Exists(EtfxPrefill.Folder + "etfx_" + f + ".wav"), f); }
```

(Cả script lẫn Unity đều chạy với thư mục làm việc là gốc repo.)
- [ ] **Step 2: Chạy script.** Kỳ vọng: biên dịch lỗi.
- [ ] **Step 3: Viết code.**
  - **`Fill`:** dùng `AssetDatabase.LoadAssetAtPath<AudioClip>`, rồi `lib.GetOrAdd(key).Clips.Add(clip)` khi chưa có clip, rồi `EditorUtility.SetDirty`.
  - **`SoundBoardWindow`:**
    - Thanh trên cùng: âm lượng tổng (`MusicVolume`, `SfxVolume`), nhãn `Thiếu: x/55`, toggle `Chỉ key thiếu` / `Chỉ ★`, nút `Điền sẵn từ Epic Toon FX`, nút `Chọn asset`.
    - Thân cửa sổ: các foldout theo `Group` theo thứ tự `SoundKeys.All`, thanh cuộn.
    - Mỗi dòng: `★`, key, mô tả, danh sách clip (ObjectField cho từng clip, nút × để xoá), một ô thả nhận nhiều `AudioClip` qua `DragAndDrop.objectReferences`, nút ▶, slider `Volume`.
    - Dòng thiếu clip tô nền đỏ nhạt.
    - ▶ dùng một `AudioSource` ẩn (`HideAndDontSave`) với `PlayOneShot`; trong Edit mode thì gọi `EditorApplication.QueuePlayerLoopUpdate`. Nếu cách này không kêu ở Edit mode, dùng `UnityEditor.AudioUtil.PlayPreviewClip` qua reflection.
    - Mọi sửa đổi đi qua `Undo.RecordObject` + `SetDirty`.
- [ ] **Step 4: Chạy script.** Kỳ vọng: Audio tests `failed 0`.
- [ ] **Step 5: Kiểm trong Unity** (người dùng, hoặc qua UnityMCP nếu kết nối được).
  - Unity biên dịch không lỗi.
  - Mở `Tools > SignQuest > Sound Board`: `Assets/Resources/SoundLibrary.asset` được tạo, nhãn ghi `Thiếu: 35/55`.
  - Bấm ▶ ở `skill.fire.impact` thì nghe được tiếng.
- [ ] **Step 6: Để nguyên thay đổi.**

---

### Task 4: Gắn key vào combat và Pim (Assembly-CSharp)

**Files** (không có test tự động, vì Assembly-CSharp không nằm trong script):
- `Assets/_GAME/Scripts/Combat/CombatFx.cs` (`Prepare`)
- `Assets/_GAME/Scripts/Combat/SignStrikeDirector.cs`
- `Assets/_GAME/Scripts/Combat/GoblinBrain.cs`
- `Assets/_GAME/Scripts/Combat/AttackTelegraph.cs`
- `Assets/_GAME/Scripts/Combat/PlayerHeal.cs`
- `Assets/_GAME/Scripts/Character/Player/Player.cs`

**Interfaces:**
- Consumes: `Sound.Play`, các const của `SoundKeys`, `SoundKeys.SkillCast/SkillImpact(skill.Id)`.

- [ ] **Step 1: Tắt tiếng prefab ETFX.** Trong `CombatFx.Prepare`, thêm `foreach (var a in go.GetComponentsInChildren<AudioSource>(true)) { a.Stop(); a.enabled = false; }`.
- [ ] **Step 2: Gắn `SignStrikeDirector`.** Mỗi chỗ gắn một dòng `Sound.Play(...)`:

| Chỗ | Key |
|---|---|
| `Engage` (cạnh spawn `"engage"`, dòng ~175) | `CombatEngage` |
| spawn `s.{id}.charge` (~230) | `SkillCharge` |
| spawn `aura.perfect` (~232) | `SkillPerfect` |
| cả 3 nhánh spawn `s.{id}.fly` (~315/322/326) | `SkillCast(skill.Id)`, đặt một lần sau khối `switch`/`if` |
| spawn `s.{id}.big` trong đòn thường (~420) và `KnockOut` (~452) | `SkillImpact(skill.Id)` |
| spawn `"stun"` (~429) | `CombatStun` |
| `KnockOut` | `CombatKo` |
| `Loot` | `CombatLoot` |
| `Fizzle` | `SkillFizzle` |
| `MonsterStrike` (cạnh spawn `player.hurt`, ~687) và `OnWorldHit` | `PlayerHurt` |
| `OnWorldDodge` | `PlayerDodge` |
| `Disengage(won)` khi `won` | `CombatVictory` |

- [ ] **Step 3: Gắn `GoblinBrain`.**
  - Trong `Enter(next, …)`: `Mode.Notice` → `GoblinNotice`, `Mode.Swing` → `GoblinSwing`.
  - `CinematicSwing` → `GoblinSwing`.
  - `TakeHit` → `GoblinHurt`, `Die` → `GoblinDie`, `Revive` → `GoblinRespawn`.
  - Gắn `GoblinWindup` vào `AttackTelegraph.Play`.
- [ ] **Step 4: Gắn `Player` và `PlayerHeal`.**
  - Trước `Dashed?.Invoke` (~272) → `PlayerDash`.
  - Đầu `AttackRoutine` → `PlayerAttack`.
  - Bước chân trong `Update`: `if (IsMoving && !Airborne) { stepTimer -= Time.deltaTime; if (stepTimer <= 0f) { Sound.Play(SoundKeys.PlayerStep); stepTimer = State == PlayerState.Run ? 0.28f : 0.38f; } } else stepTimer = 0f;`.
  - `PlayerHeal` cạnh `HealNumber` (~65) → `PlayerHeal`.
- [ ] **Step 5: Chạy script.** Kỳ vọng: không đổi so với Task 3. Script không biên dịch Assembly-CSharp, bước này chỉ để chắc không làm hỏng assembly khác.
- [ ] **Step 6: Kiểm trong Unity.** Biên dịch không lỗi. Mở `Game.unity` và đánh một goblin: nghe tiếng tụ lực, phóng, trúng (một tiếng, không chồng 3–4 tiếng như trước), hạ gục, loot.
- [ ] **Step 7: Để nguyên thay đổi.**

---

### Task 5: SoundHooks + gắn key ở Game và UI

**Files:**
- Create: `Assets/_GAME/Game/Sound/SoundHooks.cs`, `Assets/_GAME/Game/Tests/Editor/SoundHooksTests.cs`
- Modify asmdef: thêm `SignQuest.Audio` vào `SignQuest.UI`, `SignQuest.Game`, `SignQuest.Game.Tests.Editor`.
- Modify:
  - `Game/Game.cs` (`Start`, `OnDestroy`)
  - `Game/World/RegionTracker.cs`, `ChestSpot.cs` (`Opened`), `DoorSpot.cs` (lambda `open`), `GateSpot.cs` (callback mở)
  - `Game/Flows/GameContext.cs` (`Reward`)
  - `UI/Runtime/Screens/UIScreen.cs`, `HUD/HudExploreScreen.cs`, `Academy/AcademyScreen.cs`, `Shrine/ShrineScreen.cs`, `Dungeon/DungeonWarningScreen.cs`, `Dialogue/DialogueScreen.cs`, `Shared/Toast.cs`

**Interfaces:**
- Consumes: `ISoundOut`, `SoundOut.Instance`, `SoundKeys`, `GameContext`, `QuestLog` (`StepStarted`, `QuestCompleted`, `StepRewarded(step, levelled)`), `PlayerProgress.Learned`, `ISignInput.AttemptCompleted`, `GameEvents.Raised`, `CombatStage.EngagedChanged`.
- Produces:
  - `RegionTracker`: thêm `public event Action<RegionData> Changed`, phát mỗi khi `_current` đổi (kể cả sang null).
  - `sealed class SoundHooks : IDisposable` (namespace `SignQuest.Game`):
    - `SoundHooks(GameContext ctx, ISoundOut sound)`: đăng ký mọi sự kiện, gọi `sound.Music(SoundKeys.MusicExplore)`;
    - `void Attach(RegionTracker regions)`;
    - `internal void OnEngaged(bool engaged)`;
    - `internal void OnRegion(string regionIdOrNull)`;
    - `static readonly string[] DungeonRegions = { "ham-d1", "tien-sanh-d1" }`;
    - `Dispose()` gỡ mọi đăng ký và chỉ dùng được một lần.
  - `UIScreen`: `protected virtual bool PlaysOpenSound => true;`.

- [ ] **Step 1: Viết test (đỏ).** Dùng `FakeSound : ISoundOut`, ghi mọi lời gọi thành chuỗi như `"play:sign.ok"` / `"push:music.combat"`. Dùng một `FakeInput : ISignInput` tối thiểu trong file test (giống `UI/Tests/Editor/PopupSignLinkTests.cs`). `ctx = new GameContext { Input = input, Progress = p, Events = ev, Quests = new QuestLog(p, ev, quests) }`, dựng như `InteractableRulesTests`.

```csharp
[Test] public void Start_PlaysExploreMusic() => Assert.Contains("music:music.explore", _out.Calls);
[Test] public void OkAttempt_PlaysSignOk() { _input.Raise(new SignAttempt { Result = AttemptResult.Ok }); Assert.Contains("play:sign.ok", _out.Calls); }
[Test] public void WrongAttempt_PlaysSignWrong() { _input.Raise(new SignAttempt { Result = AttemptResult.Wrong }); Assert.Contains("play:sign.wrong", _out.Calls); }
[Test] public void UncertainAttempt_IsSilent() { _out.Calls.Clear(); _input.Raise(new SignAttempt { Result = AttemptResult.Uncertain }); Assert.IsEmpty(_out.Calls); }
[Test] public void Engaged_PushesThenPopsCombat() { _hooks.OnEngaged(true); _hooks.OnEngaged(false); CollectionAssert.IsSubsetOf(new[] { "push:music.combat", "pop:music.combat" }, _out.Calls); }
[Test] public void DungeonRegion_PushesDungeon_LeavingPops() { _hooks.OnRegion("ham-d1"); _hooks.OnRegion("tien-sanh-d1"); _hooks.OnRegion("lang-khoi-dau"); Assert.AreEqual(1, _out.Calls.Count(c => c == "push:music.dungeon")); Assert.AreEqual(1, _out.Calls.Count(c => c == "pop:music.dungeon")); }
[Test] public void EnterEvent_PlaysWorldArea() { _ev.Raise("enter:bia-lang"); Assert.Contains("play:world.area", _out.Calls); }
[Test] public void Dispose_StopsAllSounds() { _hooks.Dispose(); _out.Calls.Clear(); _input.Raise(new SignAttempt { Result = AttemptResult.Ok }); _ev.Raise("enter:x"); Assert.IsEmpty(_out.Calls); }
```

Thêm test cho `quest.complete`, `quest.step`, `quest.reward` + `sign.levelup` (khi `levelled`) và `sign.learned`. Mỗi test kích sự kiện thật qua `QuestLog` / `PlayerProgress`, theo cách các test hiện có trong `QuestLogTests` / `PlayerProgressTests` đang làm.
- [ ] **Step 2: Chạy script.** Kỳ vọng: biên dịch lỗi.
- [ ] **Step 3: Viết `SoundHooks`.**
  - Đăng ký `EngagedChanged` là lambda `t => OnEngaged(t != null)`. Hai lần `true` liên tiếp chỉ push một lần (giữ cờ `_inCombat`). Vùng hầm cũng dùng cờ tương tự.
  - `StepRewarded` → `QuestReward`, và thêm `SignLevelup` nếu `levelled`.
  - `QuestCompleted` → `QuestComplete`.
  - `StepStarted` → `QuestStep`.
  - `Learned` → `SignLearned`.
  - `Raised` có tiền tố `"enter:"` → `WorldArea`.
  - `Attach` đăng ký `regions.Changed += r => OnRegion(r?.Id)`.
- [ ] **Step 4: Chạy script.** Kỳ vọng: Game tests `failed 0` (164 + các test mới), Audio `failed 0`.
- [ ] **Step 5: Gắn phần còn lại** (`Sound.Play(SoundKeys.X)` trừ khi ghi khác).
  - **`Game.Start`:** sau `_flows = …`, tạo `_sound = new SoundHooks(_ctx, SoundOut.Instance); if (regions != null) _sound.Attach(regions);`. Trong `OnDestroy`: `_sound?.Dispose();`.
  - **`RegionTracker.Update`:** phát `Changed` ở hai chỗ `_current` đổi.
  - **`ChestSpot.Opened`** (dòng đầu) → `WorldChest`. **Lambda `open` của `DoorSpot`** → `WorldDoor`. **Callback mở của `GateSpot`** → `WorldGate`.
  - **`GameContext.Reward`** → `QuestReward`, và thêm `SignLevelup` nếu `levelled`.
  - **`UIScreen.OpenInternal`:**
    - Lần mở đầu tiên: `foreach (var b in GetComponentsInChildren<Button>(true)) b.onClick.AddListener(PlayClick)` (cờ `_clickHooked`). `PlayClick` = `Sound.Play(SoundKeys.UiClick)`.
    - **Sau** `OnOpened()`: `if (PlaysOpenSound) Sound.Play(SoundKeys.UiOpen)`.
    - `CloseInternal` và `OnDisable` (khi đang `IsOpen`): `if (PlaysOpenSound) Sound.Play(SoundKeys.UiClose)`.
  - **`HudExploreScreen`:** `protected override bool PlaysOpenSound => false;`.
  - **`AcademyScreen`:** `OnOpened` → `Sound.PushMusic(MusicAcademy)`; `OnClosed` → `Sound.PopMusic(MusicAcademy)`.
  - **`ShrineScreen`:** `OnOpened` → `WorldShrine` + `PushMusic(MusicShrine)`; `OnClosed` → `PopMusic(MusicShrine)`.
  - **`DungeonWarningScreen.OnOpened`** → `WorldWarning`.
  - **`DialogueScreen.Render`:** `if (m.Line != _lastLine) { _lastLine = m.Line; Sound.Play(SoundKeys.UiDialogue); }`. `OnClosed` → `_lastLine = null`.
  - **`Toast.Apply`** → `UiToast`.
- [ ] **Step 6: Chạy script.** Kỳ vọng: `COMPILE OK`. UI `passed 203, failed 10`, Game `failed 0`, DemoTools `failed 0`, Audio `failed 0`.
- [ ] **Step 7: Để nguyên thay đổi.**

---

### Task 6: Kiểm toàn bộ trong Unity

Không sửa code, trừ khi kiểm thấy lỗi.

- [ ] **Step 1:** Unity Test Runner, EditMode, chạy tất cả: `failed 0`.
- [ ] **Step 2:** Kéo tạm một clip bất kỳ vào `music.explore` và `music.combat`. Play `Game.unity` qua M01, rồi vào trận goblin bằng phím demo:
  - nhạc chuyển combat có fade, kể cả lúc slow-motion;
  - thắng trận thì về nhạc làng;
  - Console không có lỗi hay cảnh báo âm thanh.
- [ ] **Step 3:** F9 tắt/bật được. Kéo clip vào `ui.click` trong lúc Play thì bấm nút nghe được ngay.
- [ ] **Step 4:** Stop Play rồi Play lại (không reload domain): vẫn có tiếng. Khi Stop, Console không có "Some objects were not cleaned up".
- [ ] **Step 5:** Báo cho người dùng:
  - danh sách file đã đổi;
  - các key ★ còn thiếu (từ Sound Board);
  - nhắc rằng Sound Board là nơi kéo clip.
