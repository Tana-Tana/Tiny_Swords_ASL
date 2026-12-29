# Sign Feedback FX (Phần 1) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every sign attempt gets a big cartoon result (stamp + emoji + camera-frame flash) over the popup's camera, every sign change gets a "next sign" intro during which input is ignored, and the practice station gets combos.

**Architecture:** A pure static facade `SignFx` (SignQuest.UI) forwards to an `ISignFxPlayer`. In Play the player is `SignFxLayer`, a code-built Screen Space Overlay canvas (order 18) animated with DOTween on unscaled time, using sprites and fonts from a `SignFxLibrary` ScriptableObject in Resources (built by an editor menu that copies Epic Toon FX PNGs). Flows call `SignFx` from their `OnAttempt` / turn changes. The style table, combo counter and input-hold gate are pure classes with tests.

**Tech Stack:** Unity 6000.3.7f1, UGUI + TextMeshPro, DOTween, NUnit EditMode tests (run outside Unity with `sh "Tools~/EditModeTests/game-test.sh"`).

**Spec:** `Docs/superpowers/specs/2026-12-18-sign-feedback-fx-design.md`

## Global Constraints

- Branch `base-game-plan2`. **Never commit.** Leave every change uncommitted; the user commits.
- Code lives in `Assets/_GAME/UI/Runtime/Fx/` (assembly `SignQuest.UI`). Editor code goes in `Assets/_GAME/UI/Editor/`. Tests go in `Assets/_GAME/UI/Tests/Editor/`.
- FX canvas: Screen Space Overlay, `sortingOrder = 18`, CanvasScaler reference 1920×1080, no raycast blocking.
- Every tween uses `SetUpdate(true)`, because fights run `Time.timeScale` 0.25.
- Score tiers come from `SignScoreTiers`: Pass 60 / Strong 75 / Perfect 90.
- Popup copy is Vietnamese, exactly as written in Task 1. The goblin fight keeps its existing English praise.
- Do not modify files under `Assets/Epic Toon FX/`. Copy the PNGs.
- `Sound` keys added: `sign.next` ("Giới thiệu ký hiệu mới"), `sign.combo` ("Khen combo ở Trạm Luyện Tập"), group "Nhận diện".
- Missing library, no player, or not in Play: every `SignFx` call is a silent no-op. `NewSign`'s `done` callback still runs, exactly once.
- Domain reload is disabled in this project. Reset static state in `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- Do not take MCP screenshots in Play mode (known PlayerLoop error). The user checks visuals.

## Review Focus

1. **Popup closed with Esc during a NewSign intro** (or the encounter ends). Reopening must not leave input blocked: the flow clears its hold in `End`/`OnClosed`, and a late `done` from an old run does nothing. Test: `SignIntroGate_EndAfterRunChanged_DoesNotRelease` (Task 1).
2. **Goblin attack timer during the intro.** The goblin must not hit Pim while the next sign is being introduced: `EncounterFlow.Tick` returns early while the hold is on, the same way it does for `_busy` (Task 4, check in Task 5).
3. **Library missing** (the user has not run the menu yet). Nothing throws or logs, and `done` runs at once. Test: `NewSign_NoPlayer_CallsDoneOnce` (Task 1).
4. **Fast repeated attempts** (letters can complete back to back). The previous Result is killed before the next one starts, so stamps never stack. Test: `Result_Twice_PlayerSeesTwoCallsInOrder` (Task 1) and visual check (Task 5).
5. **Praise font missing Vietnamese glyphs** (Bangers). Use `PraiseFont` only when `HasCharacters(text)` is true after `TryAddCharacters`, otherwise `BodyFont` (Task 3, check in Task 5).

---

### Task 1: Pure FX logic (style table, combo, intro gate, facade, sound keys)

**Files:**
- Create: `Assets/_GAME/UI/Runtime/Fx/SignFxResult.cs`, `SignFxStyle.cs`, `ComboTracker.cs`, `SignIntroGate.cs`, `SignFx.cs`
- Modify: `Assets/_GAME/Audio/SoundKeys.cs` (add 2 consts + 2 `S(GSign, …)` rows after `SignLevelup`)
- Test: `Assets/_GAME/UI/Tests/Editor/SignFxTests.cs`

**Interfaces:**
- Produces:
  - `enum SignFxEmoji { Happy, BigSmile, Cool, Starstruck, Sad, Disappoint, Shocked, Expressionless, ThumbsUp, Heart }`
  - `enum SignFxTone { Ok, Wrong, Unsure }`
  - `sealed class SignFxResult`, with fields:
    - `AttemptResult Result` (from AslRecognition: Ok / Wrong / Uncertain)
    - `int Score`
    - `string Seen`
    - `string Sub` (optional extra line, e.g. "2/3")
    - `bool Learned` (lesson complete)
    - `bool Quiet` (no stamp: emoji + seen line only, for the goblin fight)
    - static `From(SignAttempt a)`
  - `sealed class SignFxLook`, with fields:
    - `string Stamp` (null when Quiet)
    - `string Line`
    - `SignFxEmoji[] Emojis` (pick one at random)
    - `int Stars`
    - `SignFxTone Tone`
    - `int FlashPulses`
  - `static SignFxLook SignFxStyle.For(SignFxResult r)`
  - `sealed class ComboTracker`:
    - `ComboStep Record(AttemptResult r)`
    - `void Reset()`
    - `int Streak { get; }`
  - `struct ComboStep`, with fields:
    - `int Streak`
    - `bool ShowCounter` (streak ≥ 2)
    - `bool Milestone`
    - `string Praise`
    - `SignFxEmoji Emoji`
  - `sealed class SignIntroGate`:
    - `int Begin()` returns a token
    - `bool End(int token)` releases only if the token is current; returns whether it released
    - `void Cancel()`
    - `bool Active { get; }`
  - `interface ISignFxPlayer`, with methods:
    - `void Result(SignFxLook look, UIScreen screen)`
    - `void NewSign(string glyph, string meaning, string banner, UIScreen screen, Action done)`
    - `void Combo(ComboStep step, UIScreen screen)`
    - `void Clear()`
  - `static class SignFx`, with members:
    - `ISignFxPlayer Player { get; set; }`
    - `void Result(SignFxResult r, UIScreen screen)`
    - `void NewSign(string glyph, string meaning, UIScreen screen, Action done, string banner = null)`
    - `void Combo(ComboStep step, UIScreen screen)`
    - `void Clear()`
    - `const string DefaultBanner = "KÝ HIỆU TIẾP THEO"`
  - `SoundKeys.SignNext = "sign.next"`, `SoundKeys.SignCombo = "sign.combo"`

- [ ] **Step 1: Write the failing tests** in `SignFxTests.cs` (namespace `SignQuest.UI.Tests`):

```csharp
[Test] public void Style_Perfect() { var l = SignFxStyle.For(Ok(95)); Assert.AreEqual("HOÀN HẢO!", l.Stamp); Assert.AreEqual("95 điểm", l.Line); CollectionAssert.AreEqual(new[]{SignFxEmoji.Starstruck}, l.Emojis); Assert.AreEqual(SignFxTone.Ok, l.Tone); Assert.AreEqual(2, l.FlashPulses); Assert.GreaterOrEqual(l.Stars, 6); }
[Test] public void Style_Strong() { var l = SignFxStyle.For(Ok(80)); Assert.AreEqual("TUYỆT!", l.Stamp); CollectionAssert.AreEqual(new[]{SignFxEmoji.Cool}, l.Emojis); Assert.AreEqual(1, l.FlashPulses); }
[Test] public void Style_Pass() { var l = SignFxStyle.For(Ok(60)); Assert.AreEqual("ĐÚNG RỒI!", l.Stamp); CollectionAssert.AreEquivalent(new[]{SignFxEmoji.Happy, SignFxEmoji.BigSmile}, l.Emojis); Assert.AreEqual(3, l.Stars); }
[Test] public void Style_Wrong_ShowsSeen() { var l = SignFxStyle.For(new SignFxResult{Result=AttemptResult.Wrong, Seen="C"}); Assert.AreEqual("CHƯA ĐÚNG", l.Stamp); Assert.AreEqual("Máy thấy: <b>C</b>", l.Line); Assert.AreEqual(SignFxTone.Wrong, l.Tone); Assert.AreEqual(0, l.Stars); }
[Test] public void Style_Wrong_NoSeen_NoLine() { Assert.IsTrue(string.IsNullOrEmpty(SignFxStyle.For(new SignFxResult{Result=AttemptResult.Wrong, Seen="?"}).Line)); }
[Test] public void Style_Unsure() { var l = SignFxStyle.For(new SignFxResult{Result=AttemptResult.Uncertain}); Assert.AreEqual("?", l.Stamp); Assert.AreEqual("Giữ tay rõ trong khung", l.Line); CollectionAssert.AreEqual(new[]{SignFxEmoji.Expressionless}, l.Emojis); Assert.AreEqual(SignFxTone.Unsure, l.Tone); }
[Test] public void Style_Sub_AppendsToLine() { StringAssert.EndsWith("· 2/3", SignFxStyle.For(new SignFxResult{Result=AttemptResult.Ok, Score=70, Sub="2/3"}).Line); }
[Test] public void Style_Learned() { var l = SignFxStyle.For(new SignFxResult{Result=AttemptResult.Ok, Score=70, Learned=true}); Assert.AreEqual("ĐÃ THUỘC!", l.Stamp); CollectionAssert.AreEqual(new[]{SignFxEmoji.Starstruck}, l.Emojis); }
[Test] public void Style_Quiet_NoStamp() { var l = SignFxStyle.For(new SignFxResult{Result=AttemptResult.Wrong, Seen="C", Quiet=true}); Assert.IsNull(l.Stamp); Assert.AreEqual("Máy thấy: <b>C</b>", l.Line); }
[Test] public void Combo_CountsResetsAndKeepsOnUnsure() { var c = new ComboTracker(); c.Record(AttemptResult.Ok); var s = c.Record(AttemptResult.Ok); Assert.AreEqual(2, s.Streak); Assert.IsTrue(s.ShowCounter); Assert.AreEqual(2, c.Record(AttemptResult.Uncertain).Streak); Assert.AreEqual(0, c.Record(AttemptResult.Wrong).Streak); }
[Test] public void Combo_Milestones() { var c = new ComboTracker(); var steps = new List<ComboStep>(); for (int i = 0; i < 15; i++) steps.Add(c.Record(AttemptResult.Ok));
  Assert.AreEqual(new[]{3,5,10,15}, steps.Where(s => s.Milestone).Select(s => s.Streak).ToArray());
  Assert.AreEqual("Tốt lắm!", steps[2].Praise); Assert.AreEqual(SignFxEmoji.ThumbsUp, steps[2].Emoji);
  Assert.AreEqual("Xuất sắc!", steps[4].Praise); Assert.AreEqual(SignFxEmoji.Heart, steps[4].Emoji);
  Assert.AreEqual("Đỉnh cao!", steps[9].Praise); Assert.AreEqual(SignFxEmoji.Starstruck, steps[9].Emoji);
  Assert.AreEqual("Đỉnh cao!", steps[14].Praise); Assert.IsFalse(steps[0].ShowCounter); }
[Test] public void SignIntroGate_BeginEnd() { var g = new SignIntroGate(); int t = g.Begin(); Assert.IsTrue(g.Active); Assert.IsTrue(g.End(t)); Assert.IsFalse(g.Active); }
[Test] public void SignIntroGate_EndAfterRunChanged_DoesNotRelease() { var g = new SignIntroGate(); int old = g.Begin(); g.Cancel(); int now = g.Begin(); Assert.IsFalse(g.End(old)); Assert.IsTrue(g.Active); Assert.IsTrue(g.End(now)); }
[Test] public void NewSign_NoPlayer_CallsDoneOnce() { SignFx.Player = null; int n = 0; SignFx.NewSign("O", "chữ O", null, () => n++); Assert.AreEqual(1, n); }
[Test] public void Result_Twice_PlayerSeesTwoCallsInOrder() { var p = new FakePlayer(); SignFx.Player = p; SignFx.Result(Ok(95), null); SignFx.Result(new SignFxResult{Result=AttemptResult.Wrong, Seen="C"}, null); SignFx.Player = null; CollectionAssert.AreEqual(new[]{"HOÀN HẢO!", "CHƯA ĐÚNG"}, p.Stamps); }
[Test] public void NewSign_DefaultBanner() { var p = new FakePlayer(); SignFx.Player = p; SignFx.NewSign("O", "chữ O", null, () => {}); SignFx.Player = null; Assert.AreEqual(SignFx.DefaultBanner, p.LastBanner); }
[Test] public void SoundKeys_HasSignNextAndCombo() { Assert.IsNotNull(SignQuest.Audio.SoundKeys.Find("sign.next")); Assert.IsNotNull(SignQuest.Audio.SoundKeys.Find("sign.combo")); }
// helpers: Ok(int score) => new SignFxResult{Result=AttemptResult.Ok, Score=score}; FakePlayer : ISignFxPlayer records look.Stamp into Stamps and banner into LastBanner, and calls done in NewSign.
```

If `SignQuest.UI.Tests.Editor.asmdef` does not reference `SignQuest.Audio`, add the reference (the test script already passes `SignQuest.Audio.dll` to that assembly).

- [ ] **Step 2: Run the tests and check they fail**

Run: `sh "Tools~/EditModeTests/game-test.sh" SignFx`
Expected: compile error (types missing).

- [ ] **Step 3: Implement the five files and the sound keys** with the signatures above.

  The emoji arrays per tier:
  - Wrong: `{Sad, Disappoint, Shocked}`.
  - Stars: Perfect 7, Strong 5, Pass 3, otherwise 0.

  How `SignFx` behaves:
  - `SignFx.Result` calls `Player?.Result(SignFxStyle.For(r), screen)`.
  - `SignFx.NewSign` passes `banner ?? DefaultBanner`. With no player it calls `done` directly.
  - Static reset at SubsystemRegistration sets `Player = null`.

  `SignFxResult.From(a)` maps:
  - `Result` ← `a.Result`
  - `Score` ← `a.Score?.Score ?? 0`
  - `Seen` ← `a.Seen`

  `SignFxStyle` treats `Seen` that is empty or `"?"` as no seen line.

- [ ] **Step 4: Run the tests and check they pass**

Run: `sh "Tools~/EditModeTests/game-test.sh" SignFx`
Expected: `COMPILE OK`, all `SignFxTests` PASS. The full run keeps its previous counts; the 10 known UI failures outside Unity are unchanged.

- [ ] **Step 5: Leave uncommitted** (the user commits).

---

### Task 2: FX library asset and build menu

**Files:**
- Create: `Assets/_GAME/UI/Runtime/Fx/SignFxLibrary.cs`, `Assets/_GAME/UI/Editor/SignFxLibraryBuilder.cs`
- Modify: `Assets/_GAME/UI/Editor/UIAssetSetup.cs` (make `ConfigureSprite(string path, Vector4 border)` `internal static`)

**Interfaces:**
- Consumes: `SignFxEmoji` (Task 1).
- Produces: `SignFxLibrary : ScriptableObject`, with members:
  - `const string ResourcePath = "SignFxLibrary"`
  - `static SignFxLibrary Load()` (cached `Resources.Load`)
  - `Sprite Emoji(SignFxEmoji e)`
  - `Sprite Star`, `Sprite Question`, `Sprite Heart`
  - `Sprite Pixel` (white 1×1 or `UI_RoundRect_r32`, for frame bars and confetti)
  - `TMP_FontAsset PraiseFont`, `TMP_FontAsset BodyFont`
  - `Material BodyOutline`
  - `[Serializable] class EmojiEntry { SignFxEmoji Key; Sprite Sprite; }` stored in `List<EmojiEntry> Emojis`.

- [ ] **Step 1: Implement `SignFxLibrary`** in the style of `Assets/_GAME/Scripts/Combat/CombatFxLibrary.cs`.

- [ ] **Step 2: Implement the menu `Tools/SignQuest/UI/Build Sign FX Library`** in `SignFxLibraryBuilder`:

  1. Copy with `AssetDatabase.CopyAsset` (skip files that already exist) from `Assets/Epic Toon FX/Textures/Emojis/` to `Assets/_GAME/UI/Sprites/Fx/`:
     - `happy.png`, `bigsmile.png`, `cool.png`, `starstruck.png`, `sad.png`, `disappoint.png`, `shocked.png`, `expressionless.png`, `thumbsup.png`, `heart.png`
  2. Copy from `…/Textures/Symbols/`: `sym_star.png`, `sym_question.png`, `sym_heart.png`.
  3. Run `UIAssetSetup.ConfigureSprite(path, Vector4.zero)` on each copy, so it imports as Sprite Single.
  4. Create or overwrite `Assets/Resources/SignFxLibrary.asset`:
     - Fill the emoji entries and the symbol sprites.
     - `PraiseFont` = `Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Bangers SDF.asset`
     - `BodyFont` = `Assets/_GAME/UI/Fonts/Body_LiberationSans SDF.asset`
     - `BodyOutline` = `Assets/_GAME/UI/Fonts/Body_LiberationSans SDF Outline.mat`
     - `Pixel` = `Assets/_GAME/UI/Sprites/UI_RoundRect_r32.png`
  5. Log one line with the counts.

- [ ] **Step 3: Compile outside Unity**

Run: `sh "Tools~/EditModeTests/game-test.sh" SignFx`
Expected: `COMPILE OK`, Task 1 tests still PASS.

- [ ] **Step 4: Ask the user to run the menu once in Unity.** Expected: 13 sprites under `Assets/_GAME/UI/Sprites/Fx/`, `Assets/Resources/SignFxLibrary.asset` exists with no empty slots, and nothing changed under `Assets/Epic Toon FX/`.

- [ ] **Step 5: Leave uncommitted.**

---

### Task 3: `SignFxLayer`, the on-screen player

**Files:**
- Create: `Assets/_GAME/UI/Runtime/Fx/SignFxLayer.cs` (canvas, bootstrap, rect lookup), `SignFxAnim.cs` (the three animations, pooled widgets)

**Interfaces:**
- Consumes: `ISignFxPlayer`, `SignFxLook`, `ComboStep`, `SignFx.Player` (Task 1); `SignFxLibrary.Load()` (Task 2); `CameraFeedView`, `SignCardView`, `UIScreen`, `Sound.Play`.
- Produces:
  - `SignFxLayer : MonoBehaviour, ISignFxPlayer`
  - `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)] static void Boot()`: if `SignFxLibrary.Load()` is not null, it creates a `DontDestroyOnLoad` object holding the layer and sets `SignFx.Player`. `OnDestroy` sets `SignFx.Player = null` when it is still this layer.

- [ ] **Step 1: Canvas and lookups.**
  - Build the canvas in code, like `CombatHud.MakeCanvas`: Overlay, order 18, scaler 1920×1080 match 0.5, a `CanvasGroup` with `blocksRaycasts = false`.
  - `RectTransform`-to-layer conversion uses `RectTransformUtility.WorldToScreenPoint(null, corner)` on the 4 world corners of the target rect, then `ScreenPointToLocalPointInRectangle` on the layer root.
  - Camera rect = first active `CameraFeedView` in `screen.GetComponentsInChildren<CameraFeedView>(false)`. With no screen or no camera, use a 640×360 rect at the screen center.
  - Sign card target = first active `SignCardView` in the screen. Without one, fade out in place.

- [ ] **Step 2: `Result(look, screen)`.**
  1. Kill the previous Result sequence and hide its widgets. Widgets are created once and reused.
  2. Tone colours: Ok = theme success green, Wrong = theme danger red, Unsure = `#9AA3B0`. Use the `UITheme` tokens when available, otherwise these hex values: Ok `#3FBF5A`, Wrong `#E0483E`.
  3. Flash the camera frame: 4 bars, 8 px thick, around the camera rect. Alpha 0 → 0.9 → 0 per pulse, `look.FlashPulses` pulses (Wrong/Unsure 1), 0.18 s per pulse.
  4. Stamp (when `look.Stamp != null`):
     - Text height = 45 % of the camera rect height, centered on it.
     - Font: Praise font if `HasCharacters(look.Stamp)` after `TryAddCharacters`, otherwise Body with the `BodyOutline` material. Tone-coloured face, dark outline.
     - Scale 1.6 → 1 `OutBack` over 0.18 s.
     - Wrong: `DOShakeAnchorPos` horizontal over 0.3 s.
  5. Emoji 160 px at the stamp's right: scale 0 → 1.2 → 1 punch, chosen at random from `look.Emojis`.
  6. Line under the stamp in the body font, 40 px, rich text.
  7. Stars: `look.Stars` copies of `Star` burst outward 120–260 px from the stamp, rotate, fade over 0.6 s.
  8. Hold 0.6 s, fade everything out over 0.25 s. Total ≤ 1.1 s.

- [ ] **Step 3: `NewSign(glyph, meaning, banner, screen, done)`.**
  - Guarantee `done` runs exactly once, even when killed by `Clear()` or a newer `NewSign`. Use a local `bool called` and call it from `OnComplete` and `OnKill`.
  - `Sound.Play(SoundKeys.SignNext)` at the start.
  - Steps:
    1. Full-screen dim to alpha 0.35 (0.15 s).
    2. Banner text `banner` at the top third, Praise or Body font as in Step 2.
    3. Glyph text 260 px (words 140 px when longer than 2 characters) at the center: scale 0 → 1.15 → 1 (0.25 s). `meaning` at 44 px under it.
    4. Hold 0.35 s.
    5. Move and scale the glyph into the sign card rect (0.2 s), or fade out without a card. Then `DOPunchScale(0.15f, 0.25f)` on the card's transform.
    6. Undim, then call `done`.
  - Total ≈ 0.8 s up to `done`; the card punch may finish after it.

- [ ] **Step 4: `Combo(step, screen)`.**
  - `ShowCounter`: a "Combo x`n`" label, 48 px, at the top-right corner of the camera rect. Punch scale 0.3 s, stays until the next call.
  - `Milestone`, starting 0.3 s after the call:
    - `Sound.Play(SoundKeys.SignCombo)`.
    - `step.Praise` at 120 px at the screen center, with `step.Emoji` beside it.
    - 24 confetti bits: `Pixel` sprite, 14×22 px, random hues. Each one is spawned above the screen center, falls 500–800 px, rotates and fades over 1.2 s.
    - 4 stars.
  - `Clear()` kills everything and hides all widgets.

- [ ] **Step 5: Compile outside Unity**

Run: `sh "Tools~/EditModeTests/game-test.sh" SignFx`
Expected: `COMPILE OK`, Task 1 tests PASS.

- [ ] **Step 6: Leave uncommitted.**

---

### Task 4: Wire the flows

**Files (modify):**
- `Assets/_GAME/Game/Flows/LessonFlow.cs` (`OnAttempt`)
- `Assets/_GAME/Game/Flows/PracticeFlow.cs` (`OnAttempt`, `NextTurn`, `Targets`, open methods)
- `Assets/_GAME/Game/Flows/EncounterFlow.cs` (`Begin`, `Open`, `NextTurn`, `Targets`, `Tick`, `OnAttempt`, `End`, `OnClosed`)
- `Assets/_GAME/Game/World/ChestSpot.cs` (thank-you request banner)
- `Assets/_GAME/Game/Flows/DialogueFlow.cs`, `ShrineFlow.cs`, `DungeonGateFlow.cs` (`OnAttempt` / `OnPicked`)

**Interfaces:**
- Consumes: `SignFx`, `SignFxResult.From`, `ComboTracker`, `SignIntroGate` (Task 1).
- Produces:
  - `EncounterRequest.IntroBanner` (string, null = default)
  - `EncounterFlow.Open(SignPick pick, bool intro)`

- [ ] **Step 1: LessonFlow.**
  - Before calling `SignInputApply.LearnSign`, read `Gate.Current` and compute `n = CorrectCount + (a.Result == Ok ? 1 : 0)`.
  - Build `r = SignFxResult.From(a)` with `Sub = $"{n}/{RequiredCorrect}"` (use the model's `RequiredCorrect`) and `Learned = n >= RequiredCorrect`.
  - Call `SignFx.Result(r, _screen)`, then `LearnSign`. The layer is independent, so the stamp outlives the closing popup.

- [ ] **Step 2: PracticeFlow.**
  1. Add a `ComboTracker _combo` field. `Reset()` it in both open methods (station and single).
  2. In `OnAttempt`, after `Refresh`, call `SignFx.Result(SignFxResult.From(a), _screen)`, then `var step = _combo.Record(a.Result); if (step.ShowCounter || step.Milestone) SignFx.Combo(step, _screen);`.
  3. Add `SignIntroGate _intro`. In `NextTurn`, after `SetSign` and `Refresh`, call `int t = _intro.Begin(); SignFx.NewSign(glyph, meaning, _screen, () => { if (_intro.End(t)) _link.Sync(); });`. `meaning` comes from `_model.Sign`.
  4. `Targets()` returns empty while `_intro.Active`. `OnAttempt` returns early while `_intro.Active`.
  5. Call `_intro.Cancel()` and `SignFx.Clear()` when the popup closes or the station ends.

- [ ] **Step 3: EncounterFlow.**
  1. Add `SignIntroGate _intro`.
  2. `Begin`: compute `bool taught = !_ctx.Progress.Contains(pick.Glyph)` before `_lessons.Require`, and pass `() => Open(pick, intro: !taught)`.
  3. `Open(pick, intro)`: after `_screen.Show` and `_link.Sync()`, when `intro`:
     - Call `int t = _intro.Begin()`.
     - Call `SignFx.NewSign(pick.Glyph, _model.Sign.Meaning, _screen, () => { if (_intro.End(t)) _link.Sync(); }, _request.IntroBanner)`.
  4. `NextTurn.Apply(p)`: run the same intro when `p.Glyph != previous` and the sign was already known (the direct `Apply(pick)` branch). The `Require` branch passes `intro: false`. Same glyph: no intro.
  5. `Targets()` empty while `_intro.Active`. `OnAttempt` returns early while `_intro.Active`. `Tick` returns before the attack timer while `_intro.Active` (Review Focus 2). Tab hints may still work.
  6. `End` and `OnClosed` call `_intro.Cancel()` and `SignFx.Clear()`.
  7. `OnAttempt` results:
     - **Chest/door**: call `SignFx.Result(SignFxResult.From(a), _screen)` for every result. Remove the `Toast.Show(... SignFeedback.For(a))` result toasts (both the "vẫn khoá" and the uncertain one).
     - **Monster Wrong**: keep `Presenter?.Fizzle`, add `var r = SignFxResult.From(a); r.Quiet = true; SignFx.Result(r, _screen);`, remove the "Tịt đòn!" toast.
     - **Monster Uncertain**: call `SignFx.Result(From(a), _screen)` (stamp "?"), remove the toast.
     - **Monster hit**: no FX call.
     - The popup-only monster fallback toast (`presenter == null`) stays.
  8. `ChestSpot.Opened`: the thank-you `EncounterRequest` sets `IntroBanner = "NHẬN QUÀ XONG · CẢM ƠN NÀO"`.

- [ ] **Step 4: Dialogue, Shrine, DungeonGate.**
  - In each `OnAttempt`: when a card gets picked from a recognized sign (`index >= 0`), call `SignFx.Result(From(a), _screen)` before `_screen.Pick(index)`. On `Wrong`, call `SignFx.Result(From(a), _screen)`.
  - Shrine and DungeonGate: replace their `Toast.Show(SignFeedback.For(a))` with `SignFx.Result(From(a), _screen)`.
  - DialogueFlow: keep the hint toast but drop the feedback prefix (`ShowNextHint(glyph)` without `feedback`). The uncertain toast becomes `SignFx.Result`.
  - Picks by key or click make no FX call. They are not sign attempts.

- [ ] **Step 5: Run the full suite outside Unity**

Run: `sh "Tools~/EditModeTests/game-test.sh"`
Expected: `COMPILE OK`. Game and UI suites keep their earlier pass counts plus the new `SignFxTests`; the 10 known UI failures outside Unity are unchanged.

- [ ] **Step 6: Leave uncommitted.**

---

### Task 5: Check in Unity

- [ ] **Step 1:** The user runs `Tools/SignQuest/UI/Build Sign FX Library` (if not done in Task 2), then the Unity Test Runner EditMode. Expected: all tests pass (previous total + new `SignFxTests`).

- [ ] **Step 2: Visual pass in `Game.unity`.** Use the demo save presets and F5 (right) / F6 (wrong). Check each row in the table below and note anything off.

| Where | Check |
|---|---|
| Popup Học (HELLO) | F5 ×3: "ĐÚNG RỒI! … · 1/3", "· 2/3", then "ĐÃ THUỘC!" stays after the popup closes. F6: "CHƯA ĐÚNG" + shake + red frame |
| Trạm Luyện Tập | F5 ×3 → "Combo x2", then "Tốt lắm!" + confetti. F6 resets. Each new turn: the big glyph flies to the card, and F5 during the intro does nothing |
| Rương Tập Sự | Result stamp. After opening: intro with "NHẬN QUÀ XONG · CẢM ƠN NÀO" and THANK-YOU |
| Goblin | Hit: existing show only, no stamp. F6: emoji + "Máy thấy" next to "MISS!", no stamp. Next blow with a new letter: intro, and the goblin timer does not run during it |
| Hội thoại / Đền / Cửa hầm | F5 on a card: stamp, then the popup moves on |
| Esc during an intro | Reopen: signing works (input not stuck) |
| Rapid F5/F6 | Stamps replace each other and never stack |
| Font | "HOÀN HẢO!", "CHƯA ĐÚNG", "ĐÃ THUỘC!" render with all diacritics |

- [ ] **Step 3:** Report results to the user. Leave everything uncommitted.
