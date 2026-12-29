using System.Collections.Generic;
using DG.Tweening;
using SignQuest.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace SignQuest.UI
{
    /// <summary>
    /// The reward flight of <see cref="SignFxLayer"/> (spec 2026-12-18 reward FX): pumps <see cref="RewardFx.Queue"/>,
    /// flies coins / gems / stars into the HUD, counts the numbers up as they land, and plays the level-up banner.
    /// Not touched by <see cref="SignFx.Clear"/> (a sign popup closing must not cut a reward).
    /// </summary>
    public sealed partial class SignFxLayer : IRewardFxPlayer
    {
        private const int LevelConfetti = 16;
        private const float CoinSoundGap = 0.06f;

        private RectTransform _rewardRoot;
        private readonly List<Image> _piecePool = new List<Image>();
        private TMP_Text _coinGain, _expGain;
        private Image _expFlash;
        private RectTransform _levelRoot;
        private CanvasGroup _levelGroup;
        private TMP_Text _levelText;
        private readonly Image[] _levelConfetti = new Image[LevelConfetti];
        private readonly Image[] _levelStars = new Image[4];
        private Sequence _flightSeq, _coinGainSeq, _expGainSeq, _levelSeq, _flashSeq;
        private Tween _coinPunch, _levelPunch;

        private RewardFxRequest _flying;
        private int _expSoFar, _coinsSoFar, _shownLevel;
        private bool _expSoundPlayed;
        private float _lastCoinSound = -1f;

        private void BuildReward()
        {
            _rewardRoot = MakeRect("Reward", _root);
            _rewardRoot.anchorMin = Vector2.zero;
            _rewardRoot.anchorMax = Vector2.one;
            _rewardRoot.sizeDelta = Vector2.zero;
            _expFlash = Img("ExpFlash", _rewardRoot, null, Vector2.zero);
            _expFlash.preserveAspect = false;
            _expFlash.gameObject.SetActive(false);
            _coinGain = GainText("CoinGain");
            _expGain = GainText("ExpGain");

            _levelRoot = MakeRect("LevelUp", _root);
            _levelGroup = _levelRoot.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < LevelConfetti; i++)
            {
                _levelConfetti[i] = Img("Confetti", _levelRoot, _lib.Pixel, new Vector2(14f, 22f));
                _levelConfetti[i].preserveAspect = false;
            }
            for (int i = 0; i < _levelStars.Length; i++) _levelStars[i] = Img("Star", _levelRoot, _lib.Star, Vector2.one * 64f);
            _levelText = Text("Word", _levelRoot, 130f);
            _levelRoot.gameObject.SetActive(false);
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private TMP_Text GainText(string name)
        {
            var t = Text(name, _rewardRoot, 48f);
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.rectTransform.pivot = new Vector2(0f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(500f, 70f);
            t.gameObject.SetActive(false);
            return t;
        }

        private void OnSceneUnloaded(Scene scene) => RewardFx.Clear();

        private void TearDownReward()
        {
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            if (ReferenceEquals(RewardFx.Player, this)) RewardFx.Player = null;
            Stop();
            _levelSeq?.Kill();
        }

        // ---- queue pump ----

        private void Update()
        {
            var q = RewardFx.Queue;
            if (q.Current == null)
            {
                _flying = null;
                if (q.Pending == 0) return;
                if (RewardFx.Hud == null)
                {
                    // No HUD in this scene: nothing to fly into, so rewards just land.
                    while (q.TryStart(true) != null)
                    {
                        DropPile(q.Current);
                        q.Finish();
                    }
                    return;
                }
                var next = q.TryStart(RewardFx.CanStart);
                if (next != null) Play(next);
                return;
            }
            if (RewardFx.Hud == null || !RewardFx.Hud.Visible)
            {
                Flush();
                return;
            }
            if (_flying != q.Current) Play(q.Current); // started elsewhere (should not happen): show it anyway
        }

        /// <summary>
        /// A popup hid the HUD (or it went away) mid-flight: the numbers jump to the end, the next reward waits.
        /// A level crossed on the way still gets its banner (over the popup) and its event.
        /// </summary>
        private void Flush()
        {
            var q = RewardFx.Queue;
            var r = q.Current;
            Stop();
            DropPile(r);
            if (r != null) Show(r, r.After);
            _flying = null;
            q.Finish();
        }

        public void Stop()
        {
            _flightSeq?.Kill();
            _flightSeq = null;
            _coinGainSeq?.Kill();
            _expGainSeq?.Kill();
            _flashSeq?.Kill();
            foreach (var img in _piecePool) img.gameObject.SetActive(false);
            if (_coinGain != null) _coinGain.gameObject.SetActive(false);
            if (_expGain != null) _expGain.gameObject.SetActive(false);
            if (_expFlash != null) _expFlash.gameObject.SetActive(false);
        }

        private static void DropPile(RewardFxRequest r)
        {
            if (r?.Origin?.Pieces == null) return;
            foreach (var p in r.Origin.Pieces)
                if (p.World != null)
                    Destroy(p.World.gameObject);
        }

        // ---- one reward ----

        private void Play(RewardFxRequest r)
        {
            Stop();
            _flying = r;
            _expSoFar = _coinsSoFar = 0;
            _expSoundPlayed = false;
            _shownLevel = r.Before.Level;
            var hud = RewardFx.Hud;
            var L = Layout;
            Sound.Play(SoundKeys.QuestReward);

            var pieces = new List<(RewardPiece piece, Vector2 from, bool burst)>();
            if (r.Origin != null && r.Origin.Kind == RewardOriginKind.Pile)
                foreach (var p in r.Origin.Pieces)
                {
                    if (p.World == null) continue;
                    pieces.Add((p, WorldToLocal(p.World.position), false));
                    Destroy(p.World.gameObject);
                    p.World = null;
                }
            if (pieces.Count == 0)
            {
                var origin = OriginPoint(r.Origin, hud);
                foreach (var p in MakePieces(r)) pieces.Add((p, origin, true));
            }

            var coinTarget = AnchorCenter(hud.CoinAnchor, new Vector2(-760f, 430f));
            var seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            float firstLanding = float.MaxValue;
            for (int i = 0; i < pieces.Count; i++)
            {
                var (piece, from, burst) = pieces[i];
                var img = PoolPiece(i);
                img.sprite = piece.Sprite;
                img.color = piece.Kind == RewardPieceKind.Exp && piece.Sprite == _lib.Star ? Visuals.ExpTint : Color.white;
                var rt = img.rectTransform;
                rt.sizeDelta = Vector2.one * L.PieceSize;
                rt.anchoredPosition = from;
                rt.localRotation = Quaternion.identity;
                float start = i * L.PieceStagger;
                if (burst)
                {
                    rt.localScale = Vector3.zero;
                    var pop = from + Random.insideUnitCircle * 150f + Vector2.up * 40f;
                    seq.Insert(start * 0.5f, rt.DOScale(1f, L.PieceBurst).SetEase(Ease.OutBack));
                    seq.Insert(start * 0.5f, MoveTo(rt, pop, L.PieceBurst).SetEase(Ease.OutCubic));
                    start += L.PieceBurst;
                }
                else
                {
                    rt.localScale = Vector3.one;
                }
                firstLanding = Mathf.Min(firstLanding, start + L.PieceFly);
                var k = 0f;
                Vector2 a = from, end = coinTarget, mid = from; // read again when the flight starts (after the burst)
                var current = piece;
                seq.InsertCallback(start, () =>
                {
                    a = rt.anchoredPosition;
                    end = current.Kind == RewardPieceKind.Coin ? coinTarget : ExpEnd(RewardFx.Hud);
                    mid = Vector2.Lerp(a, end, 0.5f) + new Vector2(Random.Range(-120f, 120f), 220f);
                });
                seq.Insert(start, DOTween.To(() => k, v =>
                {
                    k = v;
                    var ab = Vector2.Lerp(a, mid, v);
                    var bc = Vector2.Lerp(mid, end, v);
                    rt.anchoredPosition = Vector2.Lerp(ab, bc, v);
                    rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.5f, v);
                }, 1f, L.PieceFly).SetEase(Ease.InQuad));
                seq.Insert(start, rt.DORotate(new Vector3(0f, 0f, Random.Range(-200f, 200f)), L.PieceFly, RotateMode.FastBeyond360));
                seq.InsertCallback(start + L.PieceFly, () =>
                {
                    img.gameObject.SetActive(false);
                    Land(current);
                });
            }
            if (pieces.Count == 0) firstLanding = 0f;
            if (r.Coins > 0) seq.InsertCallback(firstLanding, () => Gain(_coinGain, SignFx.Texts.Coin(r.Coins), RewardFx.Hud?.CoinAnchor, true));
            if (r.Exp > 0) seq.InsertCallback(firstLanding, () => Gain(_expGain, SignFx.Texts.ExpText(r.Exp), RewardFx.Hud?.ExpAnchor, false));
            seq.AppendInterval(0.05f);
            seq.OnComplete(() => Complete(r));
            _flightSeq = seq;
        }

        private List<RewardPiece> MakePieces(RewardFxRequest r)
        {
            var L = Layout;
            var list = new List<RewardPiece>();
            var coins = RewardSplit.Values(r.Coins, RewardSplit.CoinPieces(r.Coins, L.CoinPiecesMin, L.CoinPiecesMax));
            foreach (int v in coins) list.Add(new RewardPiece { Kind = RewardPieceKind.Coin, Value = v, Sprite = _lib.Coin });
            var exps = RewardSplit.Values(r.Exp, RewardSplit.ExpPieces(r.Exp, L.ExpPerPiece, L.ExpPiecesMin, L.ExpPiecesMax));
            for (int i = 0; i < exps.Length; i++)
                list.Add(new RewardPiece { Kind = RewardPieceKind.Exp, Value = exps[i], Sprite = ExpSprite(i) });
            // Mix coins and EXP so both counters move together.
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return list;
        }

        /// <summary>EXP pieces alternate a random gemstone and a star (tinted EXP blue).</summary>
        internal Sprite ExpSprite(int i)
        {
            bool gem = i % 2 == 0 && _lib.Gems != null && _lib.Gems.Length > 0;
            if (!gem) return _lib.Star;
            var g = _lib.Gems[Random.Range(0, _lib.Gems.Length)];
            return g != null ? g : _lib.Star;
        }

        private void Land(RewardPiece piece)
        {
            var r = _flying;
            var hud = RewardFx.Hud;
            if (r == null || hud == null) return;
            if (piece.Kind == RewardPieceKind.Coin)
            {
                _coinsSoFar += piece.Value;
                _coinPunch?.Complete();
                if (hud.CoinAnchor != null)
                    _coinPunch = hud.CoinAnchor.DOPunchScale(Vector3.one * 0.15f, 0.2f, 6).SetUpdate(true).SetLink(hud.CoinAnchor.gameObject);
                if (Time.unscaledTime - _lastCoinSound >= CoinSoundGap)
                {
                    _lastCoinSound = Time.unscaledTime;
                    Sound.Play(SoundKeys.RewardCoin);
                }
            }
            else
            {
                _expSoFar += piece.Value;
                if (!_expSoundPlayed)
                {
                    _expSoundPlayed = true;
                    Sound.Play(SoundKeys.RewardExp);
                }
            }
            Show(r, ExpFill.At(r.Before, r.After, _expSoFar, _coinsSoFar));
        }

        private void Complete(RewardFxRequest r)
        {
            _flightSeq = null;
            if (_flying != r) return;
            Show(r, r.After);
            _flying = null;
            if (RewardFx.Queue.Current == r) RewardFx.Queue.Finish();
        }

        /// <summary>Puts <paramref name="s"/> on the HUD; crossing into a new level fires the level-up.</summary>
        private void Show(RewardFxRequest r, RewardStats s)
        {
            RewardFx.Queue.SetShown(s);
            var hud = RewardFx.Hud;
            hud?.ShowStats(s);
            if (s.Level <= _shownLevel) return;
            for (int lvl = _shownLevel + 1; lvl <= s.Level; lvl++) RewardFx.RaiseLevel(lvl);
            _shownLevel = s.Level;
            LevelBanner(s.Level);
            if (hud == null) return;
            FlashExpBar(hud.ExpAnchor);
            _levelPunch?.Complete();
            if (hud.LevelAnchor != null)
                _levelPunch = hud.LevelAnchor.DOPunchScale(Vector3.one * 0.4f, 0.35f, 6).SetUpdate(true).SetLink(hud.LevelAnchor.gameObject);
        }

        // ---- pieces, texts, banner ----

        private Image PoolPiece(int i)
        {
            while (_piecePool.Count <= i)
            {
                var img = Img("Piece", _rewardRoot, null, Vector2.one * 56f);
                img.gameObject.SetActive(false);
                _piecePool.Add(img);
            }
            var piece = _piecePool[i];
            piece.gameObject.SetActive(true);
            piece.transform.SetAsLastSibling();
            return piece;
        }

        private void Gain(TMP_Text t, string text, RectTransform anchor, bool coin)
        {
            var seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (coin) { _coinGainSeq?.Kill(); _coinGainSeq = seq; }
            else { _expGainSeq?.Kill(); _expGainSeq = seq; }
            var L = Layout;
            SetFont(t, text, stamp: true);
            t.text = text;
            t.fontSize = L.GainSize;
            t.color = Color.white;
            if (coin) Gradient(t, Visuals.CoinTop, Visuals.CoinBottom);
            else Gradient(t, Visuals.ExpTop, Visuals.ExpBottom);
            // One column right of the player card: "+N EXP" on the EXP bar's row, "+N COIN" on the coin row.
            var bar = ExpBarRect(RewardFx.Hud);
            var row = anchor != null ? ToLocal(anchor) : new Rect(-760f, 400f, 0f, 0f);
            var at = new Vector2(bar.xMax + 24f, coin ? row.center.y : bar.center.y);
            var rt = t.rectTransform;
            rt.anchoredPosition = at;
            rt.localScale = Vector3.zero;
            t.gameObject.SetActive(true);
            seq.Append(rt.DOScale(1f, 0.2f).SetEase(Ease.OutBack));
            seq.Join(MoveTo(rt, at + Vector2.right * 24f, L.GainHold + 0.2f).SetEase(Ease.OutCubic));
            seq.Insert(0.2f + L.GainHold, Fade(t, 0f, 0.25f));
            seq.OnComplete(() => t.gameObject.SetActive(false));
        }

        /// <summary>The EXP bar's whole frame flashes white when a level is reached.</summary>
        private void FlashExpBar(RectTransform expFill)
        {
            if (expFill == null) return;
            var bar = expFill.parent as RectTransform ?? expFill;
            var rect = ToLocal(bar);
            _flashSeq?.Kill();
            _expFlash.rectTransform.anchoredPosition = rect.center;
            _expFlash.rectTransform.sizeDelta = rect.size + Vector2.one * 8f;
            _expFlash.color = new Color(1f, 1f, 1f, 0f);
            _expFlash.gameObject.SetActive(true);
            _flashSeq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
                .Append(Fade(_expFlash, 0.9f, 0.08f))
                .Append(Fade(_expFlash, 0f, 0.12f))
                .OnComplete(() => _expFlash.gameObject.SetActive(false));
        }

        private void LevelBanner(int level)
        {
            _levelSeq?.Kill();
            var L = Layout;
            string word = SignFx.Texts.Level(level);
            _levelRoot.gameObject.SetActive(true);
            _levelRoot.anchoredPosition = new Vector2(0f, 260f);
            _levelGroup.alpha = 0f;
            SetFont(_levelText, word, stamp: true);
            _levelText.text = word;
            _levelText.fontSize = L.LevelUpSize;
            _levelText.rectTransform.sizeDelta = new Vector2(1600f, L.LevelUpSize * 1.4f);
            _levelText.color = Color.white;
            Gradient(_levelText, Visuals.PerfectTop, Visuals.PerfectBottom);
            _levelText.rectTransform.localScale = Vector3.zero;

            var seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            seq.InsertCallback(0f, () => Sound.Play(SoundKeys.SignLevelup));
            seq.Insert(0f, Fade(_levelGroup, 1f, 0.1f));
            seq.Insert(0f, _levelText.rectTransform.DOScale(1.15f, 0.2f).SetEase(Ease.OutBack));
            seq.Insert(0.2f, _levelText.rectTransform.DOScale(1f, 0.1f));
            for (int i = 0; i < LevelConfetti; i++)
            {
                var bit = _levelConfetti[i];
                var rt = bit.rectTransform;
                rt.anchoredPosition = new Vector2(Random.Range(-560f, 560f), Random.Range(60f, 220f));
                rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                bit.color = Color.HSVToRGB(Random.value, 0.75f, 1f);
                float t0 = Random.Range(0f, 0.15f);
                seq.Insert(t0, MoveTo(rt, rt.anchoredPosition + new Vector2(Random.Range(-80f, 80f), -Random.Range(450f, 700f)), 1.2f).SetEase(Ease.OutQuad));
                seq.Insert(t0, rt.DORotate(new Vector3(0f, 0f, Random.Range(-540f, 540f)), 1.2f, RotateMode.FastBeyond360));
                seq.Insert(t0 + 0.8f, Fade(bit, 0f, 0.4f));
            }
            for (int i = 0; i < _levelStars.Length; i++)
            {
                var star = _levelStars[i];
                var rt = star.rectTransform;
                rt.anchoredPosition = Vector2.zero;
                rt.localScale = Vector3.zero;
                star.color = Color.white;
                float angle = (i + 0.5f) / _levelStars.Length * Mathf.PI * 2f;
                seq.Insert(0f, rt.DOScale(1f, 0.15f).SetEase(Ease.OutBack));
                seq.Insert(0f, MoveTo(rt, new Vector2(Mathf.Cos(angle) * 480f, Mathf.Sin(angle) * 160f), 0.6f).SetEase(Ease.OutCubic));
                seq.Insert(0.4f, Fade(star, 0f, 0.3f));
            }
            seq.Insert(L.LevelUpHold, Fade(_levelGroup, 0f, 0.3f));
            seq.OnComplete(() => _levelRoot.gameObject.SetActive(false));
            _levelSeq = seq;
        }

        // ---- positions ----

        private Vector2 OriginPoint(RewardOrigin origin, IRewardHud hud)
        {
            if (origin == null) return Vector2.zero;
            switch (origin.Kind)
            {
                case RewardOriginKind.Quest:
                    return hud?.QuestAnchor != null ? ToLocal(hud.QuestAnchor).center : Vector2.zero;
                case RewardOriginKind.World:
                    return origin.Target != null ? WorldToLocal(origin.Target.position + Vector3.up * 0.6f) : Vector2.zero;
                default:
                    return Vector2.zero;
            }
        }

        private Vector2 AnchorCenter(RectTransform anchor, Vector2 fallback) =>
            anchor != null ? ToLocal(anchor).center : fallback;

        /// <summary>The whole EXP bar (the fill's parent frame), or a spot top-left.</summary>
        private Rect ExpBarRect(IRewardHud hud)
        {
            var fill = hud?.ExpAnchor;
            if (fill == null) return new Rect(-760f, 400f, 0f, 0f);
            return ToLocal(fill.parent as RectTransform ?? fill);
        }

        /// <summary>The running end of the EXP bar (the fill's right edge).</summary>
        private Vector2 ExpEnd(IRewardHud hud)
        {
            if (hud?.ExpAnchor == null) return new Vector2(-700f, 400f);
            var r = ToLocal(hud.ExpAnchor);
            return new Vector2(r.xMax, r.center.y);
        }

        private Vector2 WorldToLocal(Vector3 world)
        {
            var cam = Camera.main;
            if (cam == null) return Vector2.zero;
            Vector2 screen = cam.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, null, out var p);
            return p;
        }
    }
}
