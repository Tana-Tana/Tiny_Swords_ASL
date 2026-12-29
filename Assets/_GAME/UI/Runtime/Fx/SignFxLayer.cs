using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignQuest.UI
{
    /// <summary>A popup that shows the sign to perform: the "next sign" intro flies into this rect.</summary>
    public interface ISignFxAnchors
    {
        RectTransform SignAnchor { get; }
    }

    /// <summary>
    /// The sign feedback drawn over every popup (spec 2026-12-18 sign feedback FX): its own Screen Space Overlay
    /// canvas at order 18 (above PopupCanvas 10 and CombatHud_Front 15, under ToastCanvas 20), built in code and
    /// kept across scenes. Made at scene load when Resources/SignFxLibrary exists; it is then
    /// <see cref="SignFx.Player"/>. Widgets are built once and reused; every tween runs on unscaled time.
    /// </summary>
    public sealed partial class SignFxLayer : MonoBehaviour, ISignFxPlayer
    {
        public const int SortingOrder = 18;
        private static readonly Vector2 Reference = new Vector2(1920f, 1080f);

        private static SignFxLayer instance;

        private SignFxLibrary _lib;
        private RectTransform _root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null || SignFxLibrary.Load() == null) return;
            var go = new GameObject("SignFxLayer");
            DontDestroyOnLoad(go);
            go.AddComponent<SignFxLayer>();
        }

        private void Awake()
        {
            instance = this;
            _lib = SignFxLibrary.Load();
            // The library's words are the ones in use: Inspector edits show at the next effect, also in Play.
            if (_lib.Texts != null) SignFx.Texts = _lib.Texts;
            _root = MakeCanvas();
            BuildResult();
            BuildIntro();
            BuildCombo();
            BuildReward();
            SignFx.Player = this;
            RewardFx.Player = this;
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(SignFx.Player, this)) SignFx.Player = null;
            if (instance == this) instance = null;
            KillAll();
            TearDownReward();
            foreach (var m in _materials.Values)
                if (m != null) Destroy(m);
            _materials.Clear();
        }

        public void Clear()
        {
            KillAll();
            HideResult();
            HideIntro();
            HideCombo();
        }

        private void KillAll()
        {
            _resultSeq?.Kill();
            _frameSeq?.Kill();
            _introSeq?.Kill(); // calls the pending intro's done
            _counterSeq?.Kill();
            _praiseSeq?.Kill();
        }

        // ---- canvas and widgets ----

        private RectTransform MakeCanvas()
        {
            var go = new GameObject("SignFxCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Reference;
            scaler.matchWidthOrHeight = 0.5f;
            var group = go.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            return (RectTransform)go.transform;
        }

        private static RectTransform MakeRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            return rt;
        }

        private static Image Img(string name, Transform parent, Sprite sprite, Vector2 size)
        {
            var rt = MakeRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            rt.sizeDelta = size;
            return img;
        }

        private SignFxVisuals Visuals => _lib.Visuals ?? (_lib.Visuals = new SignFxVisuals());
        private SignFxLayout Layout => _lib.Layout ?? (_lib.Layout = new SignFxLayout());

        private TMP_Text Text(string name, Transform parent, float size)
        {
            var rt = MakeRect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.richText = true;
            t.raycastTarget = false;
            t.color = Color.white;
            rt.sizeDelta = new Vector2(1200f, size * 1.4f);
            SetFont(t, "", stamp: false);
            return t;
        }

        /// <summary>
        /// Puts <paramref name="text"/> in the library font (the fallback font when a glyph is missing) with the
        /// cartoon look of the "+EXP" text: thick ink outline, fatter letters, hard drop shadow. Stamps / big words
        /// get the heavy version, lines the light one. The look is re-read from the library each time.
        /// </summary>
        private void SetFont(TMP_Text t, string text, bool stamp)
        {
            if (_lib == null) return;
            var font = _lib.Font != null ? _lib.Font : _lib.FallbackFont;
            if (font == null) return;
            if (!string.IsNullOrEmpty(text))
            {
                font.TryAddCharacters(text);
                if (!font.HasCharacters(text) && _lib.FallbackFont != null)
                {
                    font = _lib.FallbackFont;
                    font.TryAddCharacters(text);
                }
            }
            if (t.font != font) t.font = font;
            t.fontSharedMaterial = Cartoon(font, stamp);
        }

        private readonly System.Collections.Generic.Dictionary<(TMP_FontAsset, bool), Material> _materials =
            new System.Collections.Generic.Dictionary<(TMP_FontAsset, bool), Material>();

        /// <summary>A runtime copy of the font's material in the cartoon look (made once, settings applied each call).</summary>
        private Material Cartoon(TMP_FontAsset font, bool stamp)
        {
            if (font.material == null) return null;
            if (!_materials.TryGetValue((font, stamp), out var m) || m == null)
            {
                m = new Material(font.material) { name = font.name + (stamp ? " (FX Stamp)" : " (FX Text)"), hideFlags = HideFlags.DontSave };
                // The mobile SDF shader renders these quads right here (see CombatHud) and has outline + underlay.
                var mobile = Shader.Find("TextMeshPro/Mobile/Distance Field");
                if (mobile != null) m.shader = mobile;
                m.EnableKeyword(ShaderUtilities.Keyword_Outline);
                m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                _materials[(font, stamp)] = m;
            }
            // A dynamic atlas grows / is re-made as glyphs are added: keep the copy on the live atlas.
            if (font.atlasTexture != null && m.GetTexture(ShaderUtilities.ID_MainTex) != font.atlasTexture)
                m.SetTexture(ShaderUtilities.ID_MainTex, font.atlasTexture);
            var v = Visuals;
            float outline = stamp ? v.StampOutline : v.TextOutline;
            float dilate = stamp ? v.StampDilate : v.TextDilate;
            m.SetFloat(ShaderUtilities.ID_OutlineWidth, outline);
            m.SetColor(ShaderUtilities.ID_OutlineColor, v.Ink);
            m.SetFloat(ShaderUtilities.ID_FaceDilate, dilate);
            m.SetColor(ShaderUtilities.ID_UnderlayColor, v.Ink);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, v.ShadowOffset.x);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, v.ShadowOffset.y);
            m.SetFloat(ShaderUtilities.ID_UnderlayDilate, outline + dilate);
            m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.02f);
            ShaderUtilities.UpdateShaderRatios(m);
            return m;
        }

        /// <summary>Top → bottom colour gradient (the text's own colour stays white; its alpha fades).</summary>
        private static void Gradient(TMP_Text t, Color top, Color bottom)
        {
            // TMP shaders here take vertex colours as linear: in a linear project, hand them linear colours.
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
            {
                top = top.linear;
                bottom = bottom.linear;
            }
            t.enableVertexGradient = true;
            t.colorGradient = new VertexGradient(top, top, bottom, bottom);
        }

        private (Color top, Color bottom) ToneColors(SignFxLook look)
        {
            var v = Visuals;
            if (look.Tone == SignFxTone.Ok)
                return look.Tier >= 2 ? (v.PerfectTop, v.PerfectBottom)
                    : look.Tier == 1 ? (v.StrongTop, v.StrongBottom)
                    : (v.OkTop, v.OkBottom);
            return look.Tone == SignFxTone.Wrong ? (v.WrongTop, v.WrongBottom) : (v.UnsureTop, v.UnsureBottom);
        }

        private static void SetAlpha(Graphic g, float a)
        {
            var c = g.color;
            c.a = a;
            g.color = c;
        }

        // ---- where the popup's camera and sign are ----

        /// <summary>The popup's camera rect in this canvas, or a 640×360 rect in the middle.</summary>
        private Rect CameraRect(UIScreen screen)
        {
            if (screen != null)
                foreach (var view in screen.GetComponentsInChildren<CameraFeedView>(false))
                    if (view.isActiveAndEnabled)
                        return ToLocal((RectTransform)view.transform);
            return new Rect(-320f, -180f, 640f, 360f);
        }

        /// <summary>The popup's sign card / glyph rect, or null.</summary>
        private static RectTransform SignAnchor(UIScreen screen)
        {
            if (screen == null || !screen.IsOpen) return null;
            if (screen is ISignFxAnchors anchors && anchors.SignAnchor != null && anchors.SignAnchor.gameObject.activeInHierarchy)
                return anchors.SignAnchor;
            foreach (var card in screen.GetComponentsInChildren<SignCardView>(false))
                if (card.isActiveAndEnabled)
                    return (RectTransform)card.transform;
            return null;
        }

        private readonly Vector3[] _corners = new Vector3[4];

        private Rect ToLocal(RectTransform target)
        {
            target.GetWorldCorners(_corners);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 4; i++)
            {
                var screenPoint = RectTransformUtility.WorldToScreenPoint(null, _corners[i]);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screenPoint, null, out var p);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static Tween Fade(Graphic g, float to, float seconds) =>
            DOTween.To(() => g.color.a, a => SetAlpha(g, a), to, seconds);

        private static Tween Fade(CanvasGroup g, float to, float seconds) =>
            DOTween.To(() => g.alpha, a => g.alpha = a, to, seconds);

        private static Tween MoveTo(RectTransform rt, Vector2 to, float seconds) =>
            DOTween.To(() => rt.anchoredPosition, v => rt.anchoredPosition = v, to, seconds);
    }
}
