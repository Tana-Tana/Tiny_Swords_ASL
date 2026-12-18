using System.Collections.Generic;
using DG.Tweening;
using SignQuest.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The fight's screen overlay, built in code. Two canvases around the popup canvas (order 10): under it the cinema
/// bars and the boss HP bar (so the popup stays readable on top), over it the praise text, the coloured screen
/// frame, banners ("SIGN STANCE!", "K.O.!"), damage numbers and world hints. All motion runs on unscaled time.
/// </summary>
public sealed class CombatHud : MonoBehaviour
{
    public const int BackOrder = 9;
    public const int FrontOrder = 15;
    private static readonly Vector2 Reference = new Vector2(1280f, 720f);

    // Tier colours: top / bottom of the text gradient.
    public static readonly Color PerfectTop = new Color32(0xFF, 0xF1, 0x4D, 0xFF);
    public static readonly Color PerfectBottom = new Color32(0xFF, 0x4F, 0xB8, 0xFF);
    public static readonly Color StrongTop = new Color32(0xFF, 0xC8, 0x3D, 0xFF);
    public static readonly Color StrongBottom = new Color32(0xFF, 0x4A, 0x1F, 0xFF);
    public static readonly Color NormalTop = new Color32(0x9B, 0xFF, 0x6B, 0xFF);
    public static readonly Color NormalBottom = new Color32(0x1F, 0xB5, 0xFF, 0xFF);
    public static readonly Color MissTop = new Color32(0xE8, 0xE8, 0xE8, 0xFF);
    public static readonly Color MissBottom = new Color32(0x7C, 0x80, 0x8C, 0xFF);
    private static readonly Color Ink = new Color32(0x2A, 0x14, 0x3D, 0xFF);
    private const string PraiseGlyphs = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!?.-+× điểmĐÒNÉẸP·";

    private static readonly string[][] Lines =
    {
        new[] { "OOPS!", "MISS!", "SO CLOSE!" },
        new[] { "GOOD!", "NICE!", "COOL!" },
        new[] { "GREAT!", "AWESOME!", "SUPER!", "EXCELLENT!" },
        new[] { "PERFECT!", "AMAZING!", "UNSTOPPABLE!", "INCREDIBLE!" },
    };

    private RectTransform backRoot, frontRoot;
    private RectTransform letterTop, letterBottom;
    private RectTransform bossBar;
    private CanvasGroup bossGroup;
    private RectTransform bossFill, bossGhost;
    private TMP_Text bossName, bossHpText;
    private RectTransform pipsRow;
    private readonly List<Image> pips = new List<Image>();
    private readonly Image[] frame = new Image[4];
    private TMP_FontAsset praiseFont, bodyFont;
    private Material praiseMaterial, bodyMaterial;
    private float bossRatio = 1f;
    private Tween ghostTween, letterTween, bossTween;
    private Sequence frameSeq;
    private readonly List<(RectTransform rt, Transform follow, Vector3 offset)> followers = new List<(RectTransform, Transform, Vector3)>();

    public static CombatHud Create(Transform parent)
    {
        var go = new GameObject("CombatHud");
        go.transform.SetParent(parent, false);
        var hud = go.AddComponent<CombatHud>();
        hud.Build();
        return hud;
    }

    // ---- building ----

    private void Build()
    {
        var lib = CombatFxLibrary.Load();
        bodyFont = lib != null && lib.BodyFont != null ? lib.BodyFont : TMP_Settings.defaultFontAsset;
        praiseFont = lib != null && lib.PraiseFont != null ? lib.PraiseFont : bodyFont;
        // Dynamic fonts start with an empty atlas: add the glyphs first, the material copy must point at the real atlas.
        praiseFont.TryAddCharacters(PraiseGlyphs);
        bodyFont.TryAddCharacters(PraiseGlyphs);
        praiseMaterial = CartoonMaterial(praiseFont, 0.42f, 0.18f);
        bodyMaterial = CartoonMaterial(bodyFont, 0.24f, 0f);

        backRoot = MakeCanvas("CombatHud_Back", BackOrder);
        frontRoot = MakeCanvas("CombatHud_Front", FrontOrder);

        letterTop = Bar(backRoot, "LetterboxTop", true);
        letterBottom = Bar(backRoot, "LetterboxBottom", false);
        BuildBossBar();
        BuildFrame();
    }

    private RectTransform MakeCanvas(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = Reference;
        scaler.matchWidthOrHeight = 0.5f;
        return (RectTransform)go.transform;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static Image Img(string name, Transform parent, Sprite sprite, Color color)
    {
        var rt = Rect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static RectTransform Bar(RectTransform parent, string name, bool top)
    {
        var img = Img(name, parent, CombatArt.White, Color.black);
        var rt = img.rectTransform;
        rt.anchorMin = new Vector2(0f, top ? 1f : 0f);
        rt.anchorMax = new Vector2(1f, top ? 1f : 0f);
        rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
        rt.sizeDelta = new Vector2(0f, 0f);
        rt.anchoredPosition = Vector2.zero;
        return rt;
    }

    private TMP_Text Text(Transform parent, string name, string value, float size, bool praise)
    {
        var rt = Rect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = praise ? praiseFont : bodyFont;
        if (praise ? praiseMaterial != null : bodyMaterial != null) t.fontSharedMaterial = praise ? praiseMaterial : bodyMaterial;
        var font = praise ? praiseFont : bodyFont;
        font.TryAddCharacters(value);
        var mat = praise ? praiseMaterial : bodyMaterial;
        if (mat != null && font.atlasTexture != null && mat.GetTexture(ShaderUtilities.ID_MainTex) != font.atlasTexture)
            mat.SetTexture(ShaderUtilities.ID_MainTex, font.atlasTexture);
        t.fontSize = size;
        t.text = value;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.color = Color.white;
        return t;
    }

    /// <summary>A copy of the font's material with a thick dark outline, a soft drop shadow and fatter letters.</summary>
    public string DebugFonts()
    {
        string One(TMP_FontAsset f, Material m)
        {
            if (f == null) return "null";
            var tex = m != null ? m.GetTexture(ShaderUtilities.ID_MainTex) : null;
            f.characterLookupTable.TryGetValue('P', out var ch);
            return $"{f.name} mode={f.atlasPopulationMode} src={(f.sourceFontFile != null ? f.sourceFontFile.name : "NULL")} atlas={(f.atlasTexture != null ? f.atlasTexture.name + " " + f.atlasTexture.width + " " + f.atlasTexture.format + " id" + f.atlasTexture.GetInstanceID() : "NULL")} atlasCount={f.atlasTextures?.Length} matTex={(tex != null ? tex.name + " id" + tex.GetInstanceID() : "NULL")} chars={f.characterTable.Count} P={(ch != null ? ch.glyph.glyphRect.ToString() : "none")} shader={m?.shader.name} grad={m?.GetFloat(ShaderUtilities.ID_GradientScale)}";
        }
        return One(praiseFont, praiseMaterial) + " || " + One(bodyFont, bodyMaterial);
    }

    private static Material CartoonMaterial(TMP_FontAsset font, float outline, float dilate)
    {
        if (font == null || font.material == null) return null;
        var m = new Material(font.material) { name = font.name + " (Cartoon)", hideFlags = HideFlags.DontSave };
        // The project's full "TextMeshPro/Distance Field" shader draws whole glyph quads here; the mobile one renders fine
        // and still has the outline and underlay we need.
        var mobile = Shader.Find("TextMeshPro/Mobile/Distance Field");
        if (mobile != null && m.shader != mobile) m.shader = mobile;
        m.EnableKeyword(ShaderUtilities.Keyword_Outline);
        m.SetFloat(ShaderUtilities.ID_OutlineWidth, outline);
        m.SetColor(ShaderUtilities.ID_OutlineColor, Ink);
        m.SetFloat(ShaderUtilities.ID_FaceDilate, dilate);
        m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        // A hard ink drop under the outline: the letters read as puffy 3D cartoon type.
        m.SetColor(ShaderUtilities.ID_UnderlayColor, Ink);
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.35f);
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -1f);
        m.SetFloat(ShaderUtilities.ID_UnderlayDilate, outline + dilate);
        m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.02f);
        ShaderUtilities.UpdateShaderRatios(m);
        return m;
    }

    private static void Gradient(TMP_Text t, Color top, Color bottom)
    {
        // The TMP shaders here take vertex colours as linear: in a linear project, hand them linear colours or they wash out.
        if (QualitySettings.activeColorSpace == ColorSpace.Linear) { top = top.linear; bottom = bottom.linear; }
        t.enableVertexGradient = true;
        t.colorGradient = new VertexGradient(top, top, bottom, bottom);
    }

    private void BuildBossBar()
    {
        bossBar = Rect("BossBar", backRoot);
        bossBar.anchorMin = bossBar.anchorMax = new Vector2(0.5f, 1f);
        bossBar.pivot = new Vector2(0.5f, 1f);
        bossBar.sizeDelta = new Vector2(520f, 58f);
        bossBar.anchoredPosition = new Vector2(0f, 90f);
        bossGroup = bossBar.gameObject.AddComponent<CanvasGroup>();
        bossGroup.alpha = 0f;

        bossName = Text(bossBar, "Name", "Goblin", 20f, false);
        var nameRt = bossName.rectTransform;
        nameRt.anchorMin = new Vector2(0f, 1f);
        nameRt.anchorMax = new Vector2(1f, 1f);
        nameRt.pivot = new Vector2(0f, 1f);
        nameRt.sizeDelta = new Vector2(0f, 26f);
        nameRt.anchoredPosition = new Vector2(4f, 0f);
        bossName.alignment = TextAlignmentOptions.Left;

        pipsRow = Rect("HitsLeft", bossBar);
        pipsRow.anchorMin = pipsRow.anchorMax = new Vector2(1f, 1f);
        pipsRow.pivot = new Vector2(1f, 1f);
        pipsRow.sizeDelta = new Vector2(220f, 22f);
        pipsRow.anchoredPosition = new Vector2(-4f, -2f);
        var layout = pipsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleRight;
        layout.spacing = 5f;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        var frameImg = Img("Frame", bossBar, CombatArt.White, new Color(0.08f, 0.05f, 0.12f, 0.95f));
        var frameRt = frameImg.rectTransform;
        frameRt.anchorMin = new Vector2(0f, 0f);
        frameRt.anchorMax = new Vector2(1f, 0f);
        frameRt.pivot = new Vector2(0.5f, 0f);
        frameRt.sizeDelta = new Vector2(0f, 26f);
        frameRt.anchoredPosition = new Vector2(0f, 2f);

        var inner = Rect("Inner", frameRt);
        inner.anchorMin = Vector2.zero;
        inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(3f, 3f);
        inner.offsetMax = new Vector2(-3f, -3f);
        Img("Back", inner, CombatArt.White, new Color(0.25f, 0.08f, 0.1f, 1f)).rectTransform.Stretch();
        bossGhost = Img("Ghost", inner, CombatArt.White, new Color(1f, 0.96f, 0.85f, 1f)).rectTransform.Stretch();
        bossFill = Img("Fill", inner, CombatArt.White, new Color32(0xE8, 0x2B, 0x3A, 0xFF)).rectTransform.Stretch();
        var shine = Img("Shine", bossFill, CombatArt.White, new Color(1f, 1f, 1f, 0.22f)).rectTransform;
        shine.anchorMin = new Vector2(0f, 0.55f);
        shine.anchorMax = Vector2.one;
        shine.offsetMin = shine.offsetMax = Vector2.zero;

        bossHpText = Text(frameRt, "Hp", "20 / 20", 16f, false);
        bossHpText.rectTransform.Stretch();
    }

    private void BuildFrame()
    {
        for (int i = 0; i < 4; i++)
        {
            bool horizontal = i < 2; // 0 bottom, 1 top, 2 left, 3 right
            var img = Img("Frame" + i, frontRoot, horizontal ? CombatArt.Edge : CombatArt.EdgeH, Color.clear);
            var rt = img.rectTransform;
            if (horizontal)
            {
                rt.anchorMin = new Vector2(0f, i == 0 ? 0f : 1f);
                rt.anchorMax = new Vector2(1f, i == 0 ? 0f : 1f);
                rt.sizeDelta = new Vector2(0f, 120f);
                rt.localScale = new Vector3(1f, i == 0 ? 1f : -1f, 1f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = Vector2.zero;
            }
            else
            {
                rt.anchorMin = new Vector2(i == 2 ? 0f : 1f, 0f);
                rt.anchorMax = new Vector2(i == 2 ? 0f : 1f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(120f, 0f);
                rt.localScale = new Vector3(i == 2 ? 1f : -1f, 1f, 1f);
                rt.anchoredPosition = Vector2.zero;
            }
            frame[i] = img;
        }
    }

    // ---- cinema bars ----

    public void Letterbox(float height, float duration = 0.35f)
    {
        letterTween?.Kill();
        letterTween = DOTween.To(() => letterTop.sizeDelta.y, h =>
        {
            letterTop.sizeDelta = new Vector2(0f, h);
            letterBottom.sizeDelta = new Vector2(0f, h);
        }, height, duration).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
    }

    // ---- boss bar ----

    public void ShowBossBar(string name, int hp, int hpMax)
    {
        bossName.text = name;
        bossBar.localScale = Vector3.one;
        SetBossHp(hp, hpMax, false);
        bossTween?.Kill();
        bossTween = DOTween.Sequence()
            .Join(DOTween.To(() => bossBar.anchoredPosition, v => bossBar.anchoredPosition = v, new Vector2(0f, -8f), 0.4f).SetEase(Ease.OutBack))
            .Join(DOTween.To(() => bossGroup.alpha, a => bossGroup.alpha = a, 1f, 0.25f))
            .SetUpdate(true).SetLink(gameObject);
    }

    public void HideBossBar(float delay = 0f)
    {
        bossTween?.Kill();
        bossTween = DOTween.Sequence().SetDelay(delay)
            .Join(DOTween.To(() => bossBar.anchoredPosition, v => bossBar.anchoredPosition = v, new Vector2(0f, 90f), 0.3f).SetEase(Ease.InCubic))
            .Join(DOTween.To(() => bossGroup.alpha, a => bossGroup.alpha = a, 0f, 0.3f))
            .SetUpdate(true).SetLink(gameObject);
    }

    /// <summary>Strong blows needed to finish the monster (10 damage each): the pips left of the bar.</summary>
    public static int HitsLeft(int hp) => hp <= 0 ? 0 : Mathf.CeilToInt(hp / (float)EncounterRules.Damage(SignQuest.UI.SignScoreTiers.Strong));

    public void SetBossHp(int hp, int hpMax, bool animate)
    {
        float ratio = hpMax > 0 ? Mathf.Clamp01(hp / (float)hpMax) : 0f;
        bossHpText.text = $"{Mathf.Max(0, hp)} / {hpMax}";
        SetFill(bossFill, ratio);
        ghostTween?.Kill();
        if (!animate || ratio >= bossRatio)
        {
            SetFill(bossGhost, ratio);
        }
        else
        {
            SetFill(bossGhost, bossRatio);
            ghostTween = DOTween.To(() => bossGhost.anchorMax.x, x => SetFill(bossGhost, x), ratio, 0.55f)
                .SetDelay(0.35f).SetEase(Ease.InQuad).SetUpdate(true).SetLink(gameObject);
            bossBar.DOKill(true);
            bossBar.PunchBar();
        }
        bossRatio = ratio;
        UpdatePips(HitsLeft(hp), animate);
    }

    private void UpdatePips(int count, bool animate)
    {
        count = Mathf.Clamp(count, 0, 12);
        while (pips.Count < count)
        {
            var pip = Img("Pip", pipsRow, CombatArt.Circle, new Color32(0xFF, 0x5A, 0x5A, 0xFF));
            pip.rectTransform.sizeDelta = new Vector2(16f, 16f);
            var inner = Img("Core", pip.rectTransform, CombatArt.Circle, new Color32(0xFF, 0xD6, 0xD6, 0xFF));
            inner.rectTransform.sizeDelta = new Vector2(7f, 7f);
            pips.Add(pip);
        }
        for (int i = pips.Count - 1; i >= count; i--)
        {
            var pip = pips[i];
            pips.RemoveAt(i);
            if (!animate)
            {
                Destroy(pip.gameObject);
                continue;
            }
            pip.transform.SetParent(bossBar, true);
            DOTween.Sequence()
                .Join(pip.transform.DOScale(2.4f, 0.35f))
                .Join(DOTween.To(() => pip.color.a, a => pip.color = new Color(1f, 1f, 1f, a), 0f, 0.35f))
                .SetUpdate(true).SetLink(pip.gameObject).OnComplete(() => Destroy(pip.gameObject));
        }
    }

    public void BreakBossBar()
    {
        bossTween?.Kill();
        bossTween = DOTween.Sequence()
            .Append(bossBar.DOShakePosition(0.35f, 14f, 40).SetUpdate(true))
            .Append(bossBar.DOScale(1.25f, 0.25f))
            .Join(DOTween.To(() => bossGroup.alpha, a => bossGroup.alpha = a, 0f, 0.25f))
            .SetUpdate(true).SetLink(gameObject)
            .OnComplete(() => bossBar.anchoredPosition = new Vector2(0f, 90f));
    }

    private static void SetFill(RectTransform fill, float ratio)
    {
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(ratio, 1f);
        fill.offsetMin = fill.offsetMax = Vector2.zero;
    }

    // ---- praise ----

    public static (Color top, Color bottom) TierColors(StrikeTier tier) => tier switch
    {
        StrikeTier.Perfect => (PerfectTop, PerfectBottom),
        StrikeTier.Strong => (StrongTop, StrongBottom),
        StrikeTier.Normal => (NormalTop, NormalBottom),
        _ => (MissTop, MissBottom),
    };

    /// <summary>Hyper-casual praise ("PERFECT!") popping up the middle of the screen, a sun burst behind it.</summary>
    /// <param name="sub">Line under the word; with <paramref name="countTo"/> &gt; 0 its {0} counts up to that score.</param>
    /// <param name="hold">Extra seconds the word stays big before it drifts away (to read the score).</param>
    public void Praise(StrikeTier tier, string sub = null, float hold = 0f, int countTo = 0)
    {
        var (top, bottom) = TierColors(tier);
        var lines = Lines[(int)tier];
        string word = lines[Random.Range(0, lines.Length)];
        float size = tier == StrikeTier.Perfect ? 118f : tier == StrikeTier.Strong ? 104f : tier == StrikeTier.Normal ? 92f : 84f;

        var root = Rect("Praise", frontRoot);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = new Vector2(0f, 150f);
        var group = root.gameObject.AddComponent<CanvasGroup>();

        Image burst = null;
        if (tier != StrikeTier.Miss)
        {
            burst = Img("Burst", root, CombatArt.Burst, new Color(top.r, top.g, top.b, 0.75f));
            burst.rectTransform.sizeDelta = Vector2.one * (tier == StrikeTier.Perfect ? 640f : 500f);
            var glow = Img("Glow", root, CombatArt.Glow, new Color(bottom.r, bottom.g, bottom.b, 0.55f));
            glow.rectTransform.sizeDelta = new Vector2(520f, 260f);
            var ring = Img("Ring", root, CombatArt.Ring, top);
            ring.rectTransform.sizeDelta = Vector2.one * 160f;
            DOTween.Sequence()
                .Join(ring.rectTransform.DOScale(4f, 0.5f).SetEase(Ease.OutCubic))
                .Join(DOTween.To(() => ring.color.a, a => ring.color = new Color(top.r, top.g, top.b, a), 0f, 0.5f))
                .SetUpdate(true).SetLink(ring.gameObject);
        }

        var text = Text(root, "Word", word, size, true);
        text.rectTransform.sizeDelta = new Vector2(900f, 160f);
        Gradient(text, top, bottom);
        text.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-8f, 8f));

        if (!string.IsNullOrEmpty(sub))
        {
            var subBack = Img("SubBack", root, CombatArt.Glow, new Color(Ink.r, Ink.g, Ink.b, 0.75f));
            subBack.rectTransform.sizeDelta = new Vector2(320f, 90f);
            subBack.rectTransform.anchoredPosition = new Vector2(0f, -86f);
            var subText = Text(root, "Sub", countTo > 0 ? string.Format(sub, 0) : sub, countTo > 0 ? 42f : 36f, false);
            subText.rectTransform.sizeDelta = new Vector2(700f, 60f);
            subText.rectTransform.anchoredPosition = new Vector2(0f, -86f);
            Gradient(subText, Color.white, top);
            if (countTo > 0)
            {
                subBack.rectTransform.sizeDelta = new Vector2(420f, 100f);
                int shown = 0;
                DOTween.To(() => shown, v => { shown = v; subText.text = string.Format(sub, v); }, countTo, 0.5f)
                    .SetDelay(0.15f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(subText.gameObject)
                    .OnComplete(() => subText.rectTransform.DOPunchScale(Vector3.one * 0.25f, 0.3f, 6).SetUpdate(true));
            }
        }

        if (tier == StrikeTier.Perfect) Sparkles(root, top, 10, 260f);

        root.localScale = Vector3.zero;
        var seq = DOTween.Sequence().SetUpdate(true).SetLink(root.gameObject);
        seq.Append(root.DOScale(1.35f, 0.18f).SetEase(Ease.OutBack));
        seq.Append(root.DOScale(1f, 0.12f).SetEase(Ease.InOutSine));
        if (tier == StrikeTier.Miss) seq.Join(text.rectTransform.ShakeUI(0.45f, 22f));
        else seq.Join(text.rectTransform.DOPunchRotation(new Vector3(0f, 0f, 10f), 0.4f, 8));
        if (hold > 0f) seq.AppendInterval(hold);
        seq.Append(DOTween.To(() => root.anchoredPosition, v => root.anchoredPosition = v, new Vector2(0f, 290f), 0.75f).SetEase(Ease.OutQuad));
        seq.Insert(0.75f + hold, DOTween.To(() => group.alpha, a => group.alpha = a, 0f, 0.35f));
        if (burst != null) seq.Insert(0f, burst.rectTransform.DORotate(new Vector3(0f, 0f, -120f - 100f * hold), 1.1f + hold, RotateMode.FastBeyond360).SetEase(Ease.Linear));
        seq.OnComplete(() => Destroy(root.gameObject));
    }

    private static void Sparkles(RectTransform parent, Color color, int count, float distance)
    {
        for (int i = 0; i < count; i++)
        {
            var star = Img("Star", parent, CombatArt.Star, Color.Lerp(color, Color.white, Random.value * 0.6f));
            var rt = star.rectTransform;
            rt.sizeDelta = Vector2.one * Random.Range(26f, 46f);
            float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
            var to = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f) * distance * Random.Range(0.7f, 1.1f);
            rt.localScale = Vector3.zero;
            DOTween.Sequence()
                .Append(rt.DOScale(1f, 0.15f).SetEase(Ease.OutBack))
                .Join(DOTween.To(() => rt.anchoredPosition, v => rt.anchoredPosition = v, to, 0.7f).SetEase(Ease.OutCubic))
                .Join(rt.DORotate(new Vector3(0f, 0f, Random.Range(-360f, 360f)), 0.7f, RotateMode.FastBeyond360))
                .Insert(0.45f, DOTween.To(() => star.color.a, a => star.color = new Color(star.color.r, star.color.g, star.color.b, a), 0f, 0.35f))
                .SetUpdate(true).SetLink(star.gameObject);
        }
    }

    // ---- screen frame ----

    /// <summary>The screen edges glow in <paramref name="color"/> and fade, <paramref name="pulses"/> times.</summary>
    public void FrameFlash(Color color, int pulses = 1, float strength = 0.85f)
    {
        frameSeq?.Kill();
        frameSeq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        for (int p = 0; p < pulses; p++)
        {
            frameSeq.Append(DOTween.To(() => 0f, a => SetFrame(color, a), strength, 0.08f));
            frameSeq.Append(DOTween.To(() => strength, a => SetFrame(color, a), 0f, 0.38f).SetEase(Ease.InQuad));
        }
    }

    private void SetFrame(Color c, float alpha)
    {
        foreach (var img in frame)
            if (img != null)
                img.color = new Color(c.r, c.g, c.b, alpha);
    }

    // ---- banners, numbers, hints ----

    /// <summary>A big word slammed in the middle ("SIGN STANCE!", "K.O.!").</summary>
    public void Banner(string word, Color top, Color bottom, float size = 110f, float hold = 0.6f)
    {
        var root = Rect("Banner", frontRoot);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = new Vector2(0f, 40f);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var glow = Img("Glow", root, CombatArt.Glow, new Color(bottom.r, bottom.g, bottom.b, 0.6f));
        glow.rectTransform.sizeDelta = new Vector2(900f, 300f);
        var text = Text(root, "Word", word, size, true);
        text.rectTransform.sizeDelta = new Vector2(1100f, 200f);
        Gradient(text, top, bottom);
        root.localScale = Vector3.one * 2.6f;
        group.alpha = 0f;
        DOTween.Sequence()
            .Append(root.DOScale(1f, 0.22f).SetEase(Ease.InCubic))
            .Join(DOTween.To(() => group.alpha, a => group.alpha = a, 1f, 0.12f))
            .Append(root.ShakeUI(0.25f, 12f, 30))
            .AppendInterval(hold)
            .Append(root.DOScale(1.15f, 0.25f))
            .Join(DOTween.To(() => group.alpha, a => group.alpha = a, 0f, 0.25f))
            .SetUpdate(true).SetLink(root.gameObject)
            .OnComplete(() => Destroy(root.gameObject));
    }

    /// <summary>"-10" bouncing up from the monster; a perfect blow says CRITICAL.</summary>
    public void DamageNumber(Vector3 world, int damage, StrikeTier tier)
    {
        var root = Rect("Damage", frontRoot);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = ToCanvas(world);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var (top, bottom) = TierColors(tier);
        bool crit = tier == StrikeTier.Perfect;
        var text = Text(root, "Value", crit ? $"CRITICAL!\n-{damage}" : $"-{damage}", crit ? 64f : tier == StrikeTier.Strong ? 60f : 50f, true);
        text.rectTransform.sizeDelta = new Vector2(400f, 180f);
        text.lineSpacing = -30f;
        Gradient(text, crit ? top : Color.white, crit ? bottom : top);
        root.localScale = Vector3.zero;
        var drift = new Vector2(Random.Range(-40f, 40f), 120f);
        DOTween.Sequence()
            .Append(root.DOScale(crit ? 1.5f : 1.25f, 0.14f).SetEase(Ease.OutBack))
            .Append(root.DOScale(1f, 0.1f))
            .Join(DOTween.To(() => root.anchoredPosition, v => root.anchoredPosition = v, root.anchoredPosition + drift, 0.9f).SetEase(Ease.OutQuad))
            .Insert(0.65f, DOTween.To(() => group.alpha, a => group.alpha = a, 0f, 0.3f))
            .SetUpdate(true).SetLink(root.gameObject)
            .OnComplete(() => Destroy(root.gameObject));
    }

    /// <summary>A respawn countdown over a spot: a big number and a small caption; the caller updates and destroys it.</summary>
    public (RectTransform root, TMP_Text number) Countdown(Transform follow, Vector3 offset, string caption)
    {
        var root = Rect("Countdown", frontRoot);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        followers.Add((root, follow, offset));
        root.anchoredPosition = ToCanvas(follow.position + offset);
        var back = Img("Back", root, CombatArt.Glow, new Color(Ink.r, Ink.g, Ink.b, 0.6f));
        back.rectTransform.sizeDelta = new Vector2(240f, 170f);
        var number = Text(root, "Number", "30", 72f, true);
        number.rectTransform.sizeDelta = new Vector2(240f, 90f);
        number.rectTransform.anchoredPosition = new Vector2(0f, 12f);
        Gradient(number, Color.white, new Color(1f, 0.55f, 0.3f));
        var label = Text(root, "Caption", caption, 24f, false);
        label.rectTransform.sizeDelta = new Vector2(320f, 36f);
        label.rectTransform.anchoredPosition = new Vector2(0f, -40f);
        Gradient(label, Color.white, new Color(1f, 0.8f, 0.6f));
        root.localScale = Vector3.zero;
        root.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(root.gameObject);
        return (root, number);
    }

    /// <summary>"+20 EXP" and "+5 COIN" popping up over Pim, one after the other, following him.</summary>
    public void RewardPop(Transform follow, int exp, int coins)
    {
        if (follow == null) return;
        var root = Rect("Reward", frontRoot);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        var offset = Vector3.up * 2f;
        followers.Add((root, follow, offset));
        root.anchoredPosition = ToCanvas(follow.position + offset);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var lines = new List<(string text, Color top, Color bottom)>();
        if (exp > 0) lines.Add(($"+{exp} EXP", new Color(0.75f, 1f, 1f), new Color(0.2f, 0.65f, 1f)));
        if (coins > 0) lines.Add(($"+{coins} COIN", new Color(1f, 0.95f, 0.55f), new Color(1f, 0.6f, 0.1f)));
        var stack = Rect("Stack", root);
        var seq = DOTween.Sequence().SetUpdate(true).SetLink(root.gameObject);
        for (int i = 0; i < lines.Count; i++)
        {
            var line = Rect("Line", stack);
            line.anchoredPosition = new Vector2(0f, -i * 62f);
            var text = Text(line, "Text", lines[i].text, 58f, true);
            text.rectTransform.sizeDelta = new Vector2(500f, 80f);
            Gradient(text, lines[i].top, lines[i].bottom);
            if (lines[i].text.EndsWith("COIN"))
            {
                var icon = Img("Coin", line, CombatArt.Coin, Color.white);
                icon.rectTransform.sizeDelta = Vector2.one * 50f;
                icon.rectTransform.anchoredPosition = new Vector2(-text.preferredWidth * 0.5f - 34f, 2f);
            }
            line.localScale = Vector3.zero;
            seq.Insert(i * 0.18f, line.DOScale(1.25f, 0.16f).SetEase(Ease.OutBack));
            seq.Insert(i * 0.18f + 0.16f, line.DOScale(1f, 0.1f));
        }
        seq.Insert(0.3f, stack.DOAnchorPosY(70f, 1.2f).SetEase(Ease.OutQuad));
        seq.Insert(1.5f, DOTween.To(() => group.alpha, a => group.alpha = a, 0f, 0.35f));
        seq.OnComplete(() => Destroy(root.gameObject));
    }

    /// <summary>Pim's HP over his head after a hit: a bar draining from <paramref name="before"/> to
    /// <paramref name="after"/> (white ghost catching up) and "HP 70/100"; stays a few seconds.</summary>
    public void PlayerHp(Transform follow, int before, int after, int max, float seconds = 3f)
    {
        if (follow == null || max <= 0) return;
        var root = Rect("PlayerHp", frontRoot);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        var offset = Vector3.up * 1.75f;
        followers.Add((root, follow, offset));
        root.anchoredPosition = ToCanvas(follow.position + offset);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        const float w = 120f, h = 12f;
        var frame = Img("Frame", root, CombatArt.White, Ink);
        frame.rectTransform.sizeDelta = new Vector2(w + 5f, h + 5f);
        var back = Img("Back", root, CombatArt.White, new Color(0.25f, 0.08f, 0.1f));
        back.rectTransform.sizeDelta = new Vector2(w, h);
        RectTransform Bar(string name, Color color)
        {
            var img = Img(name, root, CombatArt.White, color);
            var rt = img.rectTransform;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(-w * 0.5f, 0f);
            return rt;
        }
        var ghost = Bar("Ghost", Color.white);
        var fill = Bar("Fill", new Color(0.3f, 0.85f, 0.35f));
        float from = Mathf.Clamp01(before / (float)max), to = Mathf.Clamp01(after / (float)max);
        ghost.localScale = fill.localScale = new Vector3(from, 1f, 1f);
        var fillImg = fill.GetComponent<Image>();
        fillImg.color = to < 0.3f ? new Color(0.95f, 0.3f, 0.25f) : to < 0.6f ? new Color(1f, 0.75f, 0.2f) : new Color(0.3f, 0.85f, 0.35f);
        var label = Text(root, "Label", $"HP {after}/{max}", 18f, false);
        label.rectTransform.sizeDelta = new Vector2(200f, 26f);
        label.rectTransform.anchoredPosition = new Vector2(0f, 19f);
        Gradient(label, Color.white, new Color(1f, 0.85f, 0.8f));
        root.localScale = Vector3.zero;
        DOTween.Sequence()
            .Append(root.DOScale(1f, 0.2f).SetEase(Ease.OutBack))
            .Append(fill.DOScaleX(to, 0.25f).SetEase(Ease.OutCubic))
            .Join(root.DOShakeAnchorPos(0.3f, 6f, 30))
            .Append(ghost.DOScaleX(to, 0.5f).SetEase(Ease.InOutSine).SetDelay(0.25f))
            .AppendInterval(Mathf.Max(0f, seconds - 1.5f))
            .Append(DOTween.To(() => group.alpha, a => group.alpha = a, 0f, 0.3f))
            .SetUpdate(true).SetLink(root.gameObject)
            .OnComplete(() => Destroy(root.gameObject));
    }

    /// <summary>"+4" floating up in green from a healing Pim.</summary>
    public void HealNumber(Vector3 world, int amount)
    {
        var root = Rect("Heal", frontRoot);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = ToCanvas(world) + new Vector2(Random.Range(-50f, 50f), 0f);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var text = Text(root, "Value", $"+{amount}", 46f, true);
        text.rectTransform.sizeDelta = new Vector2(300f, 90f);
        Gradient(text, new Color(0.85f, 1f, 0.7f), new Color(0.2f, 0.85f, 0.35f));
        root.localScale = Vector3.zero;
        DOTween.Sequence()
            .Append(root.DOScale(1.2f, 0.12f).SetEase(Ease.OutBack))
            .Append(root.DOScale(1f, 0.08f))
            .Join(DOTween.To(() => root.anchoredPosition, v => root.anchoredPosition = v, root.anchoredPosition + new Vector2(0f, 110f), 0.8f).SetEase(Ease.OutQuad))
            .Insert(0.55f, DOTween.To(() => group.alpha, a => group.alpha = a, 0f, 0.3f))
            .SetUpdate(true).SetLink(root.gameObject)
            .OnComplete(() => Destroy(root.gameObject));
    }

    /// <summary>Manga "impact frame": speed lines rushing in from the screen edges for a split second.</summary>
    public void ImpactLines(Color color, float seconds)
    {
        var lines = Img("ImpactLines", backRoot, CombatArt.Burst, new Color(color.r, color.g, color.b, 0f));
        var rt = lines.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.one * 2600f;
        rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        rt.localScale = Vector3.one * 1.4f;
        var hole = Img("Hole", rt, CombatArt.Glow, new Color(1f, 1f, 1f, 0f));
        hole.rectTransform.sizeDelta = Vector2.one * 900f;
        float a = 0f;
        DOTween.Sequence()
            .Append(DOTween.To(() => a, v => { a = v; lines.color = new Color(color.r, color.g, color.b, 0.38f * v); hole.color = new Color(1f, 1f, 1f, 0.12f * v); }, 1f, 0.04f))
            .Join(rt.DOScale(1f, seconds).SetEase(Ease.OutCubic))
            .Join(rt.DORotate(new Vector3(0f, 0f, rt.localEulerAngles.z + 25f), seconds))
            .Append(DOTween.To(() => a, v => { a = v; lines.color = new Color(color.r, color.g, color.b, 0.38f * v); hole.color = new Color(1f, 1f, 1f, 0.12f * v); }, 0f, seconds * 0.6f))
            .SetUpdate(true).SetLink(lines.gameObject)
            .OnComplete(() => Destroy(lines.gameObject));
    }

    /// <summary>A short line over a character for a few seconds ("Space · Lướt né!").</summary>
    public void WorldHint(Transform follow, Vector3 offset, string message, Color color, float seconds = 1.4f)
    {
        if (follow == null) return;
        var root = Rect("Hint", frontRoot);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var text = Text(root, "Text", message, 30f, false);
        text.rectTransform.sizeDelta = new Vector2(500f, 50f);
        Gradient(text, Color.white, color);
        followers.Add((root, follow, offset));
        root.anchoredPosition = ToCanvas(follow.position + offset);
        root.localScale = Vector3.zero;
        DOTween.Sequence()
            .Append(root.DOScale(1f, 0.2f).SetEase(Ease.OutBack))
            .Append(root.DOPunchScale(Vector3.one * 0.12f, 0.4f, 6))
            .AppendInterval(Mathf.Max(0f, seconds - 0.85f))
            .Append(DOTween.To(() => group.alpha, a => group.alpha = a, 0f, 0.25f))
            .SetUpdate(true).SetLink(root.gameObject)
            .OnComplete(() => Destroy(root.gameObject));
    }

    private Vector2 ToCanvas(Vector3 world)
    {
        var cam = Camera.main;
        if (cam == null) return Vector2.zero;
        Vector2 screen = cam.WorldToScreenPoint(world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(frontRoot, screen, null, out var local);
        return local;
    }

    private void LateUpdate()
    {
        for (int i = followers.Count - 1; i >= 0; i--)
        {
            var (rt, follow, offset) = followers[i];
            if (rt == null || follow == null)
            {
                if (rt != null) Destroy(rt.gameObject);
                followers.RemoveAt(i);
                continue;
            }
            rt.anchoredPosition = ToCanvas(follow.position + offset);
        }
    }

    private void OnDestroy()
    {
        if (praiseMaterial != null) Destroy(praiseMaterial);
        if (bodyMaterial != null) Destroy(bodyMaterial);
    }
}

internal static class CombatHudLayout
{
    public static RectTransform Stretch(this RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    /// <summary>Shakes a UI element in place (core DOTween only: no UI module needed).</summary>
    public static Tween ShakeUI(this RectTransform rt, float duration, float strength, int vibrato = 20)
    {
        var start = rt.anchoredPosition;
        Vector3 offset = Vector3.zero;
        return DOTween.Shake(() => offset, v =>
            {
                offset = v;
                if (rt != null) rt.anchoredPosition = start + (Vector2)v;
            }, duration, new Vector3(strength, strength, 0f), vibrato, 90f, true)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                if (rt != null) rt.anchoredPosition = start;
            });
    }

    public static Tween PunchBar(this RectTransform rt) =>
        rt.DOPunchScale(new Vector3(0.04f, 0.18f, 0f), 0.3f, 8).SetUpdate(true);
}
