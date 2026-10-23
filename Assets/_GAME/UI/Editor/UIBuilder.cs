using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SignQuest.UI.Editor
{
    /// <summary>
    /// Helpers that turn the mockup's CSS (px on a 1280×720 frame) into UGUI objects, so the prefab builders read
    /// like the layout files: <c>left/top/width/height</c> → <see cref="TopLeft"/>, <c>border-radius</c> + <c>border</c>
    /// → <see cref="Panel"/>, <c>box-shadow: 0 4px 0 X</c> → a UGUI Shadow 4px down.
    /// Builders pass mockup px everywhere; these helpers convert them once with <see cref="Px(float)"/> to the
    /// canvas units of the 1920×1080 reference resolution. Code that sets RectTransform values directly must
    /// convert too.
    /// </summary>
    public static class UIBuilder
    {
        /// <summary>The frame the mockups are drawn on.</summary>
        public static readonly Vector2 MockupResolution = new Vector2(1280f, 720f);
        /// <summary>Canvas Scaler reference resolution.</summary>
        public static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        /// <summary>Canvas units per mockup px.</summary>
        public const float MockupScale = 1.5f;

        /// <summary>Mockup px → canvas units.</summary>
        public static float Px(float mockupPx) => mockupPx * MockupScale;

        public static Vector2 Px(Vector2 mockupPx) => mockupPx * MockupScale;

        public static Vector2 Px(float x, float y) => new Vector2(x, y) * MockupScale;

        public static GameObject New(string name, Transform parent, params Type[] components)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            if (parent != null) go.transform.SetParent(parent, false);
            foreach (var type in components) go.AddComponent(type);
            return go;
        }

        public static RectTransform Rect(GameObject go) => (RectTransform)go.transform;

        // ---- Placement (CSS absolute positioning, y down) ----

        public static RectTransform TopLeft(RectTransform rt, float left, float top, float width, float height) =>
            Corner(rt, new Vector2(0f, 1f), new Vector2(left, -top), width, height);

        public static RectTransform TopRight(RectTransform rt, float right, float top, float width, float height) =>
            Corner(rt, new Vector2(1f, 1f), new Vector2(-right, -top), width, height);

        public static RectTransform BottomLeft(RectTransform rt, float left, float bottom, float width, float height) =>
            Corner(rt, new Vector2(0f, 0f), new Vector2(left, bottom), width, height);

        public static RectTransform BottomRight(RectTransform rt, float right, float bottom, float width, float height) =>
            Corner(rt, new Vector2(1f, 0f), new Vector2(-right, bottom), width, height);

        /// <summary>Centered on the parent, moved by (dx, dy) in CSS direction (dy &gt; 0 = down).</summary>
        public static RectTransform Center(RectTransform rt, float width, float height, float dx = 0f, float dy = 0f)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Px(width, height);
            rt.anchoredPosition = Px(dx, -dy);
            return rt;
        }

        /// <summary>CSS <c>left: L; top: T; bottom: B; width: W</c>: a full-height column anchored to the left edge.</summary>
        public static RectTransform ColumnLeft(RectTransform rt, float left, float top, float width, float bottom)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.offsetMin = Px(left, bottom);
            rt.offsetMax = Px(left + width, -top);
            return rt;
        }

        /// <summary>CSS <c>right: R; top: T; bottom: B; width: W</c>: a full-height column anchored to the right edge.</summary>
        public static RectTransform ColumnRight(RectTransform rt, float right, float top, float width, float bottom)
        {
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.offsetMin = Px(-right - width, bottom);
            rt.offsetMax = Px(-right, -top);
            return rt;
        }

        /// <summary>
        /// Stretched between <paramref name="left"/> and <paramref name="right"/> margins, <paramref name="height"/> tall
        /// from <paramref name="top"/>: the middle area between two side columns, wider or narrower with the screen.
        /// </summary>
        public static RectTransform TopStretch(RectTransform rt, float left, float top, float right, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = Px(left, -top - height);
            rt.offsetMax = Px(-right, -top);
            return rt;
        }

        /// <summary>Like <see cref="TopStretch"/> but sitting <paramref name="bottom"/> above the bottom edge.</summary>
        public static RectTransform BottomStretch(RectTransform rt, float left, float bottom, float right, float height)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = Px(left, bottom);
            rt.offsetMax = Px(-right, bottom + height);
            return rt;
        }

        /// <summary><c>left: 50%; top: T; transform: translateX(-50%)</c>.</summary>
        public static RectTransform TopCenter(RectTransform rt, float top, float width, float height) =>
            Corner(rt, new Vector2(0.5f, 1f), new Vector2(0f, -top), width, height);

        /// <summary>CSS <c>left/top/right/bottom</c> all set (or <c>inset</c>): stretches with those margins.</summary>
        public static RectTransform Stretch(RectTransform rt, float left = 0f, float top = 0f, float right = 0f,
            float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Px(left, bottom);
            rt.offsetMax = Px(-right, -top);
            return rt;
        }

        private static RectTransform Corner(RectTransform rt, Vector2 corner, Vector2 position, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = corner;
            rt.sizeDelta = Px(width, height);
            rt.anchoredPosition = Px(position);
            return rt;
        }

        // ---- Graphics ----

        /// <summary>Flat image with rounded corners, colored by a theme token.</summary>
        public static Image Rounded(GameObject go, ThemeToken token, float radius, float alpha = 1f)
        {
            if (!go.TryGetComponent<Image>(out var image)) image = go.AddComponent<Image>();
            SetRadius(image, radius);
            Themed(image, token, alpha);
            return image;
        }

        /// <summary>
        /// Sets the corner radius on a rounded-rect image. The sprite's corners are <see cref="UIAssetSetup.RoundRectRadius"/>
        /// px; pixelsPerUnitMultiplier scales them. Radius 0 = plain rectangle. Large radii (999px pills) are
        /// clamped to half the smaller side when <paramref name="size"/> is known.
        /// </summary>
        public static void SetRadius(Image image, float radius, Vector2 size = default)
        {
            if (size != default) radius = Mathf.Min(radius, Mathf.Min(size.x, size.y) * 0.5f);
            if (radius <= 0f)
            {
                image.sprite = null;
                image.type = Image.Type.Simple;
                return;
            }
            image.sprite = UIAssetSetup.RoundRectSprite;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = UIAssetSetup.RoundRectRadius / Px(radius);
        }

        /// <summary>
        /// Rounded image in a color that is not a theme token (one-off mockup colors such as bar tracks).
        /// Prefer <see cref="Rounded"/> whenever a token fits.
        /// </summary>
        public static Image Flat(GameObject go, Color color, float radius)
        {
            if (!go.TryGetComponent<Image>(out var image)) image = go.AddComponent<Image>();
            SetRadius(image, radius);
            image.color = color;
            return image;
        }

        public static T Themed<T>(T graphic, ThemeToken token, float alpha = 1f) where T : Graphic
        {
            if (!graphic.TryGetComponent<ThemeColor>(out var themeColor))
                themeColor = graphic.gameObject.AddComponent<ThemeColor>();
            themeColor.Set(token, alpha);
            return graphic;
        }

        /// <summary>
        /// Panel with a <c>border: W solid X</c> and <c>border-radius: R</c>: an outer image in the border color and an
        /// inner "Fill" inset by W with radius R − W. Returns the fill; put the content there.
        /// </summary>
        public static RectTransform Panel(GameObject go, ThemeToken fill, float radius, float borderWidth = 0f,
            ThemeToken border = ThemeToken.InkBorder)
        {
            if (borderWidth <= 0f)
            {
                Rounded(go, fill, radius);
                return Rect(go);
            }
            Rounded(go, border, radius);
            var inner = New("Fill", go.transform);
            Rounded(inner, fill, Mathf.Max(0f, radius - borderWidth));
            return Stretch(Rect(inner), borderWidth, borderWidth, borderWidth, borderWidth);
        }

        /// <summary><c>box-shadow: 0 Npx 0 X</c>: a copy of the graphic N px lower.</summary>
        public static Shadow DropShadow(Graphic graphic, Color color, float offsetY)
        {
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = Px(0f, -offsetY);
            shadow.useGraphicAlpha = true;
            return shadow;
        }

        /// <summary>TMP text with the theme font, a CSS weight and a color token. Vietnamese is fine in the body font.</summary>
        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size,
            ThemeFont font = ThemeFont.Body, int weight = 400, ThemeToken color = ThemeToken.Ink,
            TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft)
        {
            var go = New(name, parent);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = Px(size);
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            go.AddComponent<ThemeText>().Set(font, weight);
            Themed(tmp, color);
            return tmp;
        }

        /// <summary>
        /// Flat button: <c>background</c>, <c>border: W solid X</c>, <c>border-radius</c> and a centered label.
        /// Pressed/hover states tint the whole button (Tiny Swords has no pressed sprites in this pack).
        /// </summary>
        public static Button FlatButton(Transform parent, string name, string label, Vector2 size, ThemeToken background,
            ThemeToken border, float borderWidth, float radius, ThemeToken textColor, float fontSize, int weight)
        {
            var go = New(name, parent);
            Rect(go).sizeDelta = Px(size);
            var fill = Panel(go, background, radius, borderWidth, border);
            var button = go.AddComponent<Button>();
            // Tint the fill: with a border, the root image is only the thin outline.
            button.targetGraphic = fill.GetComponent<Image>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            var text = Text(fill, "Label", label, fontSize, ThemeFont.Body, weight, textColor, TextAlignmentOptions.Center);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(text.rectTransform, 6f, 0f, 6f, 0f);
            var element = go.AddComponent<LayoutElement>();
            element.preferredWidth = Px(size.x);
            element.preferredHeight = Px(size.y);
            return button;
        }

        // ---- Tiny Swords art ----

        /// <summary>
        /// Draws <paramref name="art"/> behind <paramref name="go"/> at <paramref name="scale"/> mockup px per source px.
        /// The rect of <paramref name="go"/> is the visible part of the sprite: the "Art" child reaches out over the
        /// transparent margins, so layouts and placement work with what the player sees. Sliced sprites keep their
        /// borders at that scale. Returns the Art image.
        /// </summary>
        public static Image ArtFrame(GameObject go, TinyArt art, float scale)
        {
            var bg = New("Art", go.transform, typeof(Image));
            bg.transform.SetAsFirstSibling();
            var image = bg.GetComponent<Image>();
            SetArt(image, art, scale);
            var m = art.Margin;
            Stretch(Rect(bg), -m.x * scale, -m.y * scale, -m.z * scale, -m.w * scale);
            Ignore(bg);
            return image;
        }

        /// <summary>Puts the sprite of <paramref name="art"/> on <paramref name="image"/> (sliced when it has borders).</summary>
        public static void SetArt(Image image, TinyArt art, float scale)
        {
            var sprite = art.Sprite;
            if (sprite == null) Debug.LogWarning("[UI] Sprite missing: " + art.Path);
            image.sprite = sprite;
            image.raycastTarget = false;
            bool sliced = sprite != null && sprite.border != Vector4.zero;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.fillCenter = true;
            // Canvas units per source px = (referencePixelsPerUnit / spritePPU) / multiplier.
            if (sprite != null) image.pixelsPerUnitMultiplier = 100f / sprite.pixelsPerUnit / Px(scale);
            image.color = Color.white;
        }

        /// <summary>Padding that puts content inside the art's content area, plus <paramref name="extraX"/>/<paramref name="extraY"/>.</summary>
        public static Vector4 ArtPadding(TinyArt art, float scale, float extraX = 0f, float extraY = 0f)
        {
            var c = art.Content;
            var m = art.Margin;
            return new Vector4((c.x - m.x) * scale + extraX, (c.y - m.y) * scale + extraY, (c.z - m.z) * scale + extraX,
                (c.w - m.w) * scale + extraY);
        }

        /// <summary>Visible size of the whole sprite at <paramref name="scale"/>.</summary>
        public static Vector2 ArtSize(TinyArt art, float scale)
        {
            var sprite = art.Sprite;
            var m = art.Margin;
            return sprite == null ? Vector2.zero
                : new Vector2((sprite.rect.width - m.x - m.z) * scale, (sprite.rect.height - m.y - m.w) * scale);
        }

        /// <summary><see cref="Box{T}"/> with an <see cref="ArtPadding"/> (left, top, right, bottom).</summary>
        public static T Box<T>(GameObject go, Vector4 padding, float gap, TextAnchor alignment, bool stretchCross = false)
            where T : HorizontalOrVerticalLayoutGroup =>
            Box<T>(go, padding.x, padding.z, padding.y, padding.w, gap, alignment, stretchCross);

        /// <summary>Light text over art: white-ish with the dark outline material.</summary>
        public static TextMeshProUGUI Outlined(TextMeshProUGUI text)
        {
            text.GetComponent<ThemeText>().Outline = true;
            return text;
        }

        /// <summary>
        /// Bar frame (<paramref name="frame"/> at <paramref name="scale"/>) whose visible height is fixed by the art;
        /// returns the GameObject (place or lay it out) and the inner slot. <paramref name="fill"/> is anchored to the
        /// slot's left edge with its right anchor at 0.7; views move that anchor to the ratio.
        /// </summary>
        public static GameObject ArtBar(Transform parent, string name, TinyArt frame, float scale, out RectTransform slot,
            out RectTransform fill)
        {
            var bar = New(name, parent);
            float height = ArtSize(frame, scale).y;
            Rect(bar).sizeDelta = Px(100f, height);
            Size(bar, -1f, height);
            ArtFrame(bar, frame, scale);
            var pad = ArtPadding(frame, scale);
            slot = Stretch(Rect(New("Slot", bar.transform)), pad.x, pad.y, pad.z, pad.w);
            fill = Rect(New("Fill", slot));
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0.7f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            return bar;
        }

        /// <summary>The red striped bar fill; its transparent rows reach over the frame like in the source art.</summary>
        public static void RedBarFill(RectTransform fill, float scale)
        {
            var image = fill.gameObject.AddComponent<Image>();
            SetArt(image, TinyArt.BarFillRed, 1f);
            float overhang = TinyArt.BarFillRed.Margin.y * scale;
            fill.offsetMin = Px(0f, -overhang);
            fill.offsetMax = Px(0f, overhang);
        }

        /// <summary>
        /// Text button on a 9-sliced Tiny Swords button sprite. Its height is <paramref name="height"/>; the width
        /// follows the label unless the caller sizes it (e.g. flexible in a row).
        /// </summary>
        public static Button ArtButton(Transform parent, string name, string label, TinyArt art, float scale,
            float height, float fontSize = 12f, int weight = 600)
        {
            var go = New(name, parent);
            var image = ArtFrame(go, art, scale);
            image.raycastTarget = true;
            Box<HorizontalLayoutGroup>(go, ArtPadding(art, scale, 8f), 0f, TextAnchor.MiddleCenter);
            Size(go, -1f, height);
            Rect(go).sizeDelta = Px(100f, height);
            var text = Outlined(Text(go.transform, "Label", label, fontSize, ThemeFont.Body, weight, ThemeToken.White,
                TextAlignmentOptions.Center));
            text.textWrappingMode = TextWrappingModes.NoWrap;

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            return button;
        }

        /// <summary>Key cap: a tiny blue button with the key letter ("E", "N").</summary>
        public static TextMeshProUGUI KeyCap(Transform parent, string name, string key, float size, float fontSize)
        {
            var cap = New(name, parent);
            Size(cap, size, size);
            ArtFrame(cap, TinyArt.TinyButtonBlue, size / 60f);
            var label = Outlined(NoWrap(Text(cap.transform, "Text", key, fontSize, ThemeFont.Body, 800, ThemeToken.White,
                TextAlignmentOptions.Center)));
            Stretch(label.rectTransform, 0f, -4f, 0f, -2f);
            return label;
        }

        /// <summary>Small blue ribbon sized to its content ("Lv 3", area name). Its visible height is fixed by the art.</summary>
        public static GameObject SmallRibbon(Transform parent, string name, float scale, float gap = 6f,
            TinyArt art = null)
        {
            art = art ?? TinyArt.SmallRibbonBlue;
            var ribbon = New(name, parent);
            float height = ArtSize(art, scale).y;
            ArtFrame(ribbon, art, scale);
            Box<HorizontalLayoutGroup>(ribbon, ArtPadding(art, scale, 2f), gap, TextAnchor.MiddleCenter);
            Fit(ribbon, true, false);
            Size(ribbon, -1f, height);
            Rect(ribbon).sizeDelta = Px(80f, height);
            return ribbon;
        }

        public static TextMeshProUGUI NoWrap(TextMeshProUGUI text)
        {
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        // ---- Layout (CSS flex) ----

        /// <summary>
        /// <c>display: flex</c> (row = <see cref="HorizontalLayoutGroup"/>, column = <see cref="VerticalLayoutGroup"/>)
        /// with <c>padding</c> (border width included) and <c>gap</c>. Children keep their preferred size unless
        /// <paramref name="stretchCross"/> (CSS default <c>align-items: stretch</c> on the cross axis). The "Fill"
        /// child made by <see cref="Panel"/> is left out of the layout.
        /// </summary>
        public static T Box<T>(GameObject go, float left, float right, float top, float bottom, float gap,
            TextAnchor alignment, bool stretchCross = false) where T : HorizontalOrVerticalLayoutGroup
        {
            var layout = go.AddComponent<T>();
            layout.padding = new RectOffset(Mathf.RoundToInt(Px(left)), Mathf.RoundToInt(Px(right)),
                Mathf.RoundToInt(Px(top)), Mathf.RoundToInt(Px(bottom)));
            layout.spacing = Px(gap);
            layout.childAlignment = alignment;
            layout.childControlWidth = layout.childControlHeight = true;
            bool vertical = layout is VerticalLayoutGroup;
            layout.childForceExpandWidth = vertical && stretchCross;
            layout.childForceExpandHeight = !vertical && stretchCross;
            var fill = go.transform.Find("Fill");
            if (fill != null) Ignore(fill.gameObject);
            var art = go.transform.Find("Art");
            if (art != null) Ignore(art.gameObject);
            if (go.TryGetComponent<Image>(out _)) go.AddComponent<LayoutGroupSize>();
            return layout;
        }

        /// <summary>Sizes <paramref name="go"/> to its content (CSS width/height: auto).</summary>
        public static ContentSizeFitter Fit(GameObject go, bool width, bool height)
        {
            var fitter = go.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = width ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = height ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            return fitter;
        }

        /// <summary>
        /// Fixed size inside a layout group (negative = unset); <paramref name="flexibleWidth"/> /
        /// <paramref name="flexibleHeight"/> 1 = <c>flex: 1</c> along that axis.
        /// </summary>
        public static LayoutElement Size(GameObject go, float width, float height, float flexibleWidth = -1f,
            float flexibleHeight = -1f)
        {
            if (!go.TryGetComponent<LayoutElement>(out var element)) element = go.AddComponent<LayoutElement>();
            element.preferredWidth = width >= 0f ? Px(width) : -1f;
            element.preferredHeight = height >= 0f ? Px(height) : -1f;
            if (width >= 0f) element.minWidth = Px(width);
            if (height >= 0f) element.minHeight = Px(height);
            element.flexibleWidth = flexibleWidth;
            element.flexibleHeight = flexibleHeight;
            return element;
        }

        /// <summary>Takes <paramref name="go"/> out of its parent's layout (CSS position: absolute).</summary>
        public static void Ignore(GameObject go)
        {
            if (!go.TryGetComponent<LayoutElement>(out var element)) element = go.AddComponent<LayoutElement>();
            element.ignoreLayout = true;
        }

        // ---- Canvas, prefabs, references ----

        /// <summary>Screen Space Overlay canvas, Canvas Scaler 1280×720 match 0.5 (UI_LAYOUT_SPEC §1).</summary>
        public static Canvas Canvas(string name, Transform parent, int sortingOrder)
        {
            var go = New(name, parent, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            return canvas;
        }

        /// <summary>Saves <paramref name="root"/> as a prefab (overwriting) and destroys the scene copy.</summary>
        public static GameObject SavePrefab(GameObject root, string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
                if (!success) throw new InvalidOperationException("SaveAsPrefabAsset failed: " + path);
                Debug.Log("[UI] Prefab written to " + path);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        public static GameObject Instantiate(GameObject prefab, Transform parent)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            return instance;
        }

        public static void Assign(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
                throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'");
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetBool(Object target, string field, bool value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
                throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'");
            property.boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetFloat(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
                throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'");
            property.floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetEnum(Object target, string field, int value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
                throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'");
            property.enumValueIndex = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
