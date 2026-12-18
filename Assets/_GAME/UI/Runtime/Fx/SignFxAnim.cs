using System;
using DG.Tweening;
using SignQuest.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace SignQuest.UI
{
    /// <summary>The three animations of <see cref="SignFxLayer"/>: attempt result, next-sign intro, practice combo.</summary>
    public sealed partial class SignFxLayer
    {
        private const int StarPool = 8;
        private const int ConfettiCount = 24;

        // ---- result: stamp + emoji + line + stars over the camera, camera frame flash ----

        private RectTransform _resultRoot;
        private CanvasGroup _resultGroup;
        private TMP_Text _stamp;
        private Image _emoji;
        private TMP_Text _line;
        private readonly Image[] _stars = new Image[StarPool];
        private readonly Image[] _frame = new Image[4];
        private Sequence _resultSeq, _frameSeq;

        private void BuildResult()
        {
            for (int i = 0; i < 4; i++)
            {
                // No sprite: a solid rect (the round-rect sprite stretched would taper the bars at their ends).
                _frame[i] = Img("Frame" + i, _root, null, Vector2.zero);
                _frame[i].preserveAspect = false;
            }
            _resultRoot = MakeRect("Result", _root);
            _resultGroup = _resultRoot.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < StarPool; i++) _stars[i] = Img("Star", _resultRoot, _lib.Star, Vector2.one * 40f);
            _stamp = Text("Stamp", _resultRoot, 96f);
            _emoji = Img("Emoji", _resultRoot, null, Vector2.one * 160f);
            _line = Text("Line", _resultRoot, 40f);
            HideResult();
        }

        private void HideResult()
        {
            _resultGroup.alpha = 0f;
            _resultRoot.gameObject.SetActive(false);
            foreach (var f in _frame)
            {
                SetAlpha(f, 0f);
                f.gameObject.SetActive(false);
            }
        }

        public void Result(SignFxLook look, UIScreen screen)
        {
            if (look == null) return;
            _resultSeq?.Kill();
            _frameSeq?.Kill();
            var cam = CameraRect(screen);
            var L = Layout;
            var (top, bottom) = ToneColors(look);
            var tone = bottom;
            if (look.FlashPulses > 0) FlashFrame(cam, tone, look.FlashPulses);
            else foreach (var f in _frame) f.gameObject.SetActive(false);

            _resultRoot.gameObject.SetActive(true);
            _resultRoot.anchoredPosition = cam.center;
            _resultRoot.localScale = Vector3.one;
            _resultGroup.alpha = 1f;
            float h = cam.height;
            bool hasStamp = !string.IsNullOrEmpty(look.Stamp);
            bool hasLine = !string.IsNullOrEmpty(look.Line);

            // Stamp: about 45 % of the camera height, a little above its middle.
            _stamp.gameObject.SetActive(hasStamp);
            float stampWidth = 0f;
            if (hasStamp)
            {
                SetFont(_stamp, look.Stamp, stamp: true);
                _stamp.text = look.Stamp;
                _stamp.fontSize = Mathf.Clamp(h * L.StampSizeRatio, L.StampMinSize, L.StampMaxSize);
                _stamp.color = Color.white;
                Gradient(_stamp, top, bottom);
                _stamp.rectTransform.sizeDelta = new Vector2(Mathf.Max(cam.width * 1.4f, 600f), h * 0.45f);
                _stamp.rectTransform.anchoredPosition = new Vector2(0f, hasLine ? h * 0.08f : 0f);
                _stamp.rectTransform.localScale = Vector3.one * 1.6f;
                stampWidth = Mathf.Min(_stamp.GetPreferredValues(look.Stamp).x, _stamp.rectTransform.sizeDelta.x);
            }

            // Emoji: right of the stamp, or above the line when there is no stamp (the goblin's quiet miss).
            var emoji = look.Emojis != null && look.Emojis.Length > 0 ? _lib.Emoji(look.Emojis[Random.Range(0, look.Emojis.Length)]) : null;
            _emoji.gameObject.SetActive(emoji != null);
            float emojiSize = Mathf.Clamp(h * L.EmojiSizeRatio, L.EmojiMinSize, L.EmojiMaxSize);
            if (emoji != null)
            {
                _emoji.sprite = emoji;
                _emoji.rectTransform.sizeDelta = Vector2.one * emojiSize;
                _emoji.rectTransform.anchoredPosition = hasStamp
                    ? new Vector2(stampWidth * 0.5f + emojiSize * 0.55f, _stamp.rectTransform.anchoredPosition.y)
                    : new Vector2(0f, emojiSize * 0.45f);
                _emoji.rectTransform.localScale = Vector3.zero;
                _emoji.rectTransform.localRotation = Quaternion.identity;
            }

            _line.gameObject.SetActive(hasLine);
            if (hasLine)
            {
                SetFont(_line, look.Line, stamp: false);
                _line.text = look.Line;
                _line.fontSize = Mathf.Clamp(h * 0.11f, L.LineMinSize, L.LineMaxSize);
                _line.color = Visuals.LineColor;
                _line.rectTransform.sizeDelta = new Vector2(1200f, _line.fontSize * 1.4f);
                _line.rectTransform.anchoredPosition = new Vector2(0f, hasStamp ? -h * 0.22f : -emojiSize * 0.25f);
                SetAlpha(_line, 0f);
            }

            var seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (hasStamp)
            {
                seq.Insert(0f, _stamp.rectTransform.DOScale(1f, L.StampPop).SetEase(Ease.OutBack));
                if (look.Tone == SignFxTone.Wrong)
                {
                    var home = _stamp.rectTransform.anchoredPosition;
                    seq.Insert(L.StampPop, DOTween.Shake(() => (Vector3)_stamp.rectTransform.anchoredPosition,
                            v => _stamp.rectTransform.anchoredPosition = v, 0.3f, new Vector3(18f, 0f, 0f), 20, 0f)
                        .OnComplete(() => _stamp.rectTransform.anchoredPosition = home));
                }
            }
            if (emoji != null)
            {
                seq.Insert(0.08f, _emoji.rectTransform.DOScale(1.2f, 0.14f).SetEase(Ease.OutQuad));
                seq.Insert(0.22f, _emoji.rectTransform.DOScale(1f, 0.1f).SetEase(Ease.InOutSine));
                seq.Insert(0.08f, _emoji.rectTransform.DOPunchRotation(new Vector3(0f, 0f, 14f), 0.4f, 8));
            }
            if (hasLine) seq.Insert(0.1f, Fade(_line, 1f, 0.15f));
            Stars(seq, look.Stars, h, top);
            seq.Insert(L.StampPop + L.ResultHold, Fade(_resultGroup, 0f, L.ResultFade));
            seq.OnComplete(HideResult);
            _resultSeq = seq;
        }

        private void Stars(Sequence seq, int count, float camHeight, Color tone)
        {
            count = Mathf.Min(count, StarPool);
            for (int i = 0; i < StarPool; i++)
            {
                var star = _stars[i];
                star.gameObject.SetActive(i < count);
                if (i >= count) continue;
                var rt = star.rectTransform;
                rt.anchoredPosition = Vector2.zero;
                rt.localScale = Vector3.zero;
                rt.localRotation = Quaternion.identity;
                rt.sizeDelta = Vector2.one * Random.Range(30f, 50f);
                star.color = Color.Lerp(Color.white, Color.Lerp(tone, Color.yellow, 0.6f), Random.value * 0.7f);
                float angle = i / (float)count * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
                var to = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.7f) * Random.Range(120f, 260f) * Mathf.Clamp(camHeight / 360f, 0.6f, 1.2f);
                seq.Insert(0.05f, rt.DOScale(1f, 0.15f).SetEase(Ease.OutBack));
                seq.Insert(0.05f, MoveTo(rt, to, 0.6f).SetEase(Ease.OutCubic));
                seq.Insert(0.05f, rt.DORotate(new Vector3(0f, 0f, Random.Range(-360f, 360f)), 0.6f, RotateMode.FastBeyond360));
                seq.Insert(0.4f, Fade(star, 0f, 0.25f));
            }
        }

        /// <summary>Four bars around the camera rect glow in <paramref name="color"/>, <paramref name="pulses"/> times.</summary>
        private void FlashFrame(Rect cam, Color color, int pulses)
        {
            float t = Layout.FrameThickness;
            Place(_frame[0], new Vector2(cam.center.x, cam.yMax + t * 0.5f), new Vector2(cam.width + t * 2f, t));
            Place(_frame[1], new Vector2(cam.center.x, cam.yMin - t * 0.5f), new Vector2(cam.width + t * 2f, t));
            Place(_frame[2], new Vector2(cam.xMin - t * 0.5f, cam.center.y), new Vector2(t, cam.height));
            Place(_frame[3], new Vector2(cam.xMax + t * 0.5f, cam.center.y), new Vector2(t, cam.height));
            foreach (var f in _frame)
            {
                f.gameObject.SetActive(true);
                f.color = new Color(color.r, color.g, color.b, 0f);
            }
            var seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            for (int p = 0; p < pulses; p++)
            {
                seq.Append(DOTween.To(() => 0f, a => FrameAlpha(a), 0.9f, 0.06f));
                seq.Append(DOTween.To(() => 0.9f, a => FrameAlpha(a), 0f, 0.12f).SetEase(Ease.InQuad));
            }
            seq.OnComplete(() =>
            {
                foreach (var f in _frame) f.gameObject.SetActive(false);
            });
            _frameSeq = seq;
        }

        private void FrameAlpha(float a)
        {
            foreach (var f in _frame) SetAlpha(f, a);
        }

        private static void Place(Image img, Vector2 center, Vector2 size)
        {
            img.rectTransform.anchoredPosition = center;
            img.rectTransform.sizeDelta = size;
        }

        // ---- next-sign intro ----

        private RectTransform _introRoot;
        private CanvasGroup _introGroup;
        private Image _dim;
        private TMP_Text _banner;
        private TMP_Text _glyph;
        private TMP_Text _meaning;
        private Sequence _introSeq;

        private void BuildIntro()
        {
            _introRoot = MakeRect("Intro", _root);
            _introRoot.anchorMin = Vector2.zero;
            _introRoot.anchorMax = Vector2.one;
            _introRoot.sizeDelta = Vector2.zero;
            _introGroup = _introRoot.gameObject.AddComponent<CanvasGroup>();
            _dim = Img("Dim", _introRoot, null, Vector2.zero); // solid rect over the whole screen
            _dim.preserveAspect = false;
            _dim.rectTransform.anchorMin = Vector2.zero;
            _dim.rectTransform.anchorMax = Vector2.one;
            _dim.rectTransform.sizeDelta = Vector2.zero;
            _dim.color = new Color(0f, 0f, 0f, 0f);
            _banner = Text("Banner", _introRoot, 56f);
            _banner.rectTransform.anchoredPosition = new Vector2(0f, 250f);
            _glyph = Text("Glyph", _introRoot, 260f);
            _meaning = Text("Meaning", _introRoot, 44f);
            HideIntro();
        }

        private void HideIntro()
        {
            _introGroup.alpha = 0f;
            _introRoot.gameObject.SetActive(false);
        }

        public void NewSign(string glyph, string meaning, string banner, UIScreen screen, Action done)
        {
            _introSeq?.Kill(); // the previous intro's done runs now
            bool called = false;
            void Finish()
            {
                if (called) return;
                called = true;
                HideIntro();
                done?.Invoke();
            }

            Sound.Play(SoundKeys.SignNext);
            glyph = glyph ?? "";
            _introRoot.gameObject.SetActive(true);
            _introGroup.alpha = 1f;
            _dim.color = new Color(0f, 0f, 0f, 0f);

            var L = Layout;
            var v = Visuals;
            SetFont(_banner, banner, stamp: true);
            _banner.text = banner;
            _banner.fontSize = L.BannerSize;
            _banner.rectTransform.sizeDelta = new Vector2(1600f, L.BannerSize * 1.4f);
            _banner.color = new Color(1f, 1f, 1f, 0f);
            Gradient(_banner, v.BannerTop, v.BannerBottom);

            SetFont(_glyph, glyph, stamp: true);
            _glyph.text = glyph;
            _glyph.fontSize = glyph.Length > 2 ? L.WordSize : L.LetterSize;
            Gradient(_glyph, v.GlyphTop, v.GlyphBottom);
            _glyph.rectTransform.sizeDelta = new Vector2(1600f, _glyph.fontSize * 1.3f);
            _glyph.rectTransform.anchoredPosition = new Vector2(0f, 40f);
            _glyph.rectTransform.localScale = Vector3.zero;
            _glyph.color = Color.white;

            bool hasMeaning = !string.IsNullOrEmpty(meaning) && meaning != glyph;
            _meaning.gameObject.SetActive(hasMeaning);
            if (hasMeaning)
            {
                SetFont(_meaning, meaning, stamp: false);
                _meaning.text = meaning;
                _meaning.fontSize = L.MeaningSize;
                _meaning.rectTransform.sizeDelta = new Vector2(1600f, L.MeaningSize * 1.4f);
                _meaning.color = v.LineColor;
                _meaning.rectTransform.anchoredPosition = new Vector2(0f, 40f - _glyph.fontSize * 0.62f);
                SetAlpha(_meaning, 0f);
            }

            var seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            float pop = Mathf.Max(0.02f, L.IntroPop);
            seq.Insert(0f, Fade(_dim, L.DimAlpha, 0.15f));
            seq.Insert(0f, Fade(_banner, 1f, 0.15f));
            seq.Insert(0f, _glyph.rectTransform.DOScale(1.15f, pop * 0.68f).SetEase(Ease.OutBack));
            seq.Insert(pop * 0.68f, _glyph.rectTransform.DOScale(1f, pop * 0.32f));
            if (hasMeaning) seq.Insert(0.1f, Fade(_meaning, 1f, 0.15f));
            seq.AppendInterval(L.IntroHold);

            // The glyph flies into the popup's sign card (or fades where it is), and the card bounces.
            var anchor = SignAnchor(screen);
            float fly = Mathf.Max(0.02f, L.IntroFly);
            float at = seq.Duration();
            if (anchor != null)
            {
                var target = ToLocal(anchor);
                // The canvas is stretched over the screen: the intro root's local space equals the canvas'.
                float scale = Mathf.Clamp(target.height / Mathf.Max(1f, _glyph.fontSize), 0.15f, 1f);
                seq.Insert(at, MoveTo(_glyph.rectTransform, target.center, fly).SetEase(Ease.InCubic));
                seq.Insert(at, _glyph.rectTransform.DOScale(scale, fly).SetEase(Ease.InCubic));
                seq.Insert(at + fly * 0.6f, Fade(_glyph, 0f, fly * 0.4f));
            }
            else
            {
                seq.Insert(at, Fade(_glyph, 0f, fly));
            }
            seq.Insert(at, Fade(_banner, 0f, fly));
            if (hasMeaning) seq.Insert(at, Fade(_meaning, 0f, fly));
            seq.Insert(at, Fade(_dim, 0f, fly));
            seq.AppendCallback(() =>
            {
                if (anchor != null)
                {
                    anchor.DOKill(true);
                    anchor.DOPunchScale(Vector3.one * 0.15f, 0.25f, 6).SetUpdate(true).SetLink(anchor.gameObject);
                }
            });
            // OnKill runs after completion too (auto-kill), and when Clear() or a newer intro kills this one.
            seq.OnKill(Finish);
            _introSeq = seq;
        }

        // ---- practice combo ----

        private TMP_Text _counter;
        private RectTransform _praiseRoot;
        private CanvasGroup _praiseGroup;
        private TMP_Text _praise;
        private Image _praiseEmoji;
        private readonly Image[] _confetti = new Image[ConfettiCount];
        private readonly Image[] _praiseStars = new Image[4];
        private Sequence _counterSeq, _praiseSeq;

        private void BuildCombo()
        {
            _counter = Text("Combo", _root, 48f);
            _counter.rectTransform.pivot = new Vector2(1f, 1f);
            _counter.rectTransform.sizeDelta = new Vector2(400f, 70f);
            _counter.alignment = TextAlignmentOptions.TopRight;
            _praiseRoot = MakeRect("Praise", _root);
            _praiseGroup = _praiseRoot.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < ConfettiCount; i++)
            {
                _confetti[i] = Img("Confetti", _praiseRoot, _lib.Pixel, new Vector2(14f, 22f));
                _confetti[i].preserveAspect = false;
            }
            for (int i = 0; i < _praiseStars.Length; i++) _praiseStars[i] = Img("Star", _praiseRoot, _lib.Star, Vector2.one * 56f);
            _praise = Text("Word", _praiseRoot, 120f);
            _praiseEmoji = Img("Emoji", _praiseRoot, null, Vector2.one * 150f);
            HideCombo();
        }

        private void HideCombo()
        {
            _counter.gameObject.SetActive(false);
            _praiseGroup.alpha = 0f;
            _praiseRoot.gameObject.SetActive(false);
        }

        public void Combo(ComboStep step, UIScreen screen)
        {
            var cam = CameraRect(screen);
            _counterSeq?.Kill();
            _counter.gameObject.SetActive(step.ShowCounter);
            if (step.ShowCounter)
            {
                string text = SignFx.Texts.Counter(step.Streak);
                SetFont(_counter, text, stamp: true);
                _counter.text = text;
                _counter.fontSize = Layout.CounterSize;
                _counter.color = Color.white;
                Gradient(_counter, Visuals.PraiseTop, Visuals.PraiseBottom);
                _counter.rectTransform.anchoredPosition = new Vector2(cam.xMax - 16f, cam.yMax - 12f);
                _counter.rectTransform.localScale = Vector3.one;
                _counterSeq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
                    .Append(_counter.rectTransform.DOPunchScale(Vector3.one * 0.35f, 0.3f, 6));
            }
            if (step.Milestone) Milestone(step);
        }

        private void Milestone(ComboStep step)
        {
            _praiseSeq?.Kill();
            _praiseRoot.gameObject.SetActive(true);
            _praiseRoot.anchoredPosition = new Vector2(0f, 80f);
            _praiseGroup.alpha = 0f;
            var L = Layout;
            string word = SignFx.Texts.ComboPraise(step.Level);
            SetFont(_praise, word, stamp: true);
            _praise.text = word;
            _praise.fontSize = L.PraiseSize;
            _praise.rectTransform.sizeDelta = new Vector2(1400f, L.PraiseSize * 1.4f);
            _praise.color = Color.white;
            Gradient(_praise, Visuals.PraiseTop, Visuals.PraiseBottom);
            _praise.rectTransform.localScale = Vector3.zero;
            float width = Mathf.Min(_praise.GetPreferredValues(word).x, 1100f);
            var emoji = _lib.Emoji(step.Emoji);
            _praiseEmoji.gameObject.SetActive(emoji != null);
            _praiseEmoji.sprite = emoji;
            _praiseEmoji.rectTransform.anchoredPosition = new Vector2(width * 0.5f + 95f, 0f);
            _praiseEmoji.rectTransform.localScale = Vector3.zero;

            float delay = Mathf.Max(0f, L.PraiseDelay);
            var seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            seq.InsertCallback(delay, () => Sound.Play(SoundKeys.SignCombo));
            seq.Insert(delay, Fade(_praiseGroup, 1f, 0.1f));
            seq.Insert(delay, _praise.rectTransform.DOScale(1.2f, 0.18f).SetEase(Ease.OutBack));
            seq.Insert(delay + 0.18f, _praise.rectTransform.DOScale(1f, 0.1f));
            seq.Insert(delay + 0.05f, _praiseEmoji.rectTransform.DOScale(1f, 0.2f).SetEase(Ease.OutBack));
            for (int i = 0; i < ConfettiCount; i++)
            {
                var bit = _confetti[i];
                var rt = bit.rectTransform;
                rt.anchoredPosition = new Vector2(Random.Range(-500f, 500f), Random.Range(150f, 320f));
                rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                bit.color = Color.HSVToRGB(Random.value, 0.75f, 1f);
                float fall = Random.Range(500f, 800f);
                float t0 = delay + Random.Range(0f, 0.15f);
                seq.Insert(t0, MoveTo(rt, rt.anchoredPosition + new Vector2(Random.Range(-80f, 80f), -fall), 1.2f).SetEase(Ease.OutQuad));
                seq.Insert(t0, rt.DORotate(new Vector3(0f, 0f, Random.Range(-540f, 540f)), 1.2f, RotateMode.FastBeyond360));
                seq.Insert(t0 + 0.8f, Fade(bit, 0f, 0.4f));
            }
            for (int i = 0; i < _praiseStars.Length; i++)
            {
                var star = _praiseStars[i];
                var rt = star.rectTransform;
                rt.anchoredPosition = Vector2.zero;
                rt.localScale = Vector3.zero;
                star.color = Color.white;
                float angle = (i + 0.5f) / _praiseStars.Length * Mathf.PI * 2f;
                seq.Insert(delay, rt.DOScale(1f, 0.15f).SetEase(Ease.OutBack));
                seq.Insert(delay, MoveTo(rt, new Vector2(Mathf.Cos(angle) * 420f, Mathf.Sin(angle) * 160f), 0.6f).SetEase(Ease.OutCubic));
                seq.Insert(delay + 0.4f, Fade(star, 0f, 0.3f));
            }
            seq.Insert(delay + L.PraiseHold, Fade(_praiseGroup, 0f, 0.3f));
            seq.OnComplete(() => _praiseRoot.gameObject.SetActive(false));
            _praiseSeq = seq;
        }
    }
}
