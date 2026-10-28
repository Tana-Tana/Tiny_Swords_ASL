using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace SignQuest.UI.Editor
{
    /// <summary>
    /// Creates the shared UI assets: the rounded-rect sprite import settings, the TMP font assets with their
    /// outline material presets and the <see cref="UITheme"/>. Safe to run again: existing assets are kept,
    /// material settings are re-applied.
    /// </summary>
    public static class UIAssetSetup
    {
        public const string Root = "Assets/_GAME/UI";
        public const string RoundRectPath = Root + "/Sprites/UI_RoundRect_r32.png";
        /// <summary>Corner radius drawn in the sprite, in pixels (= its 9-slice border).</summary>
        public const float RoundRectRadius = 32f;
        /// <summary>White ring (64 px, 7 px thick): empty attempt slots.</summary>
        public const string RingPath = Root + "/Sprites/UI_Ring_64.png";
        /// <summary>White corner brackets (64 px): expand / shrink the sample video.</summary>
        public const string ExpandPath = Root + "/Sprites/UI_Expand_64.png";
        public const string CollapsePath = Root + "/Sprites/UI_Collapse_64.png";
        public const string ThemePath = Root + "/Resources/" + UITheme.ResourcePath + ".asset";

        // Temporary fonts until Be Vietnam Pro / Pixelify Sans are added (UI_LAYOUT_SPEC §1.2):
        // LiberationSans has every Vietnamese letter, Pribambas is a pixel font with ASCII only.
        public const string BodyFontPath = Root + "/Fonts/Body_LiberationSans SDF.asset";
        public const string PixelFontPath = Root + "/Fonts/Pixel_Pribambas SDF.asset";
        public const string BodyOutlinePath = Root + "/Fonts/Body_LiberationSans SDF Outline.mat";
        public const string PixelOutlinePath = Root + "/Fonts/Pixel_Pribambas SDF Outline.mat";
        private const string BodySourcePath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        private const string PixelSourcePath = "Assets/HeroEditor4D/Common/Fonts/Pribambas [by Misha Panfilov].ttf";

        private const string Ascii =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~";

        [MenuItem("Tools/SignQuest/UI/Setup Theme and Fonts")]
        public static UITheme EnsureAll()
        {
            ConfigureRoundRectSprite();
            ConfigureSprite(RingPath, Vector4.zero);
            ConfigureSprite(ExpandPath, Vector4.zero);
            ConfigureSprite(CollapsePath, Vector4.zero);
            // Sizes keep each font in a single atlas (a 1024 atlas is ~2 MB of text in the repo); SDF stays sharp
            // up to the largest mockup text (72 px). The padding (SDF spread) is ~20 % of the sampling size so
            // outlines stay visible on 10–13 px text.
            var body = EnsureFont(BodyFontPath, BodySourcePath, 54, 10, 1024,
                Ascii + VietnameseLetters() + "·…–—“”‘’×←→√○", null);
            var pixel = EnsureFont(PixelFontPath, PixelSourcePath, 36, 8, 512, Ascii, body);
            // Dark text on paper looks thin at 11–13 px (SDF edges in linear color space): thicken it a little.
            SetFloat(body.material, "_FaceDilate", 0.15f);
            // Body text is smaller (10–13 px) than the pixel-font sign names, so its outline is relatively wider.
            var bodyOutline = EnsureOutline(BodyOutlinePath, body, 0.5f);
            var pixelOutline = EnsureOutline(PixelOutlinePath, pixel, 0.3f);
            var theme = EnsureTheme(body, pixel, bodyOutline, pixelOutline);
            AssetDatabase.SaveAssets();
            return theme;
        }

        public static Sprite RoundRectSprite => AssetDatabase.LoadAssetAtPath<Sprite>(RoundRectPath);
        public static Sprite RingSprite => AssetDatabase.LoadAssetAtPath<Sprite>(RingPath);
        public static Sprite ExpandSprite => AssetDatabase.LoadAssetAtPath<Sprite>(ExpandPath);
        public static Sprite CollapseSprite => AssetDatabase.LoadAssetAtPath<Sprite>(CollapsePath);

        private static void ConfigureSprite(string path, Vector4 border)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) return;
            // New PNGs may be auto-sliced (Multiple): then only the first slice would be used.
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single &&
                importer.spriteBorder == border) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static void ConfigureRoundRectSprite()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(RoundRectPath);
            if (importer == null)
            {
                AssetDatabase.ImportAsset(RoundRectPath);
                importer = (TextureImporter)AssetImporter.GetAtPath(RoundRectPath);
            }
            var border = new Vector4(RoundRectRadius, RoundRectRadius, RoundRectRadius, RoundRectRadius);
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteBorder == border) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.spriteBorder = border;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static TMP_FontAsset EnsureFont(string path, string sourcePath, int samplingSize, int padding,
            int atlasSize, string preload, TMP_FontAsset fallback)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null) return existing;

            var source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null) throw new FileNotFoundException("Font not found", sourcePath);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var asset = TMP_FontAsset.CreateFontAsset(source, samplingSize, padding, GlyphRenderMode.SDFAA,
                atlasSize, atlasSize, AtlasPopulationMode.Dynamic, true);
            asset.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            asset.material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            foreach (var texture in asset.atlasTextures)
            {
                texture.name = asset.name + " Atlas";
                AssetDatabase.AddObjectToAsset(texture, asset);
            }

            if (fallback != null) asset.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            // Keep the repo diff small: the dynamic atlas is rebuilt at runtime in builds.
            var serialized = new SerializedObject(asset);
            var clear = serialized.FindProperty("m_ClearDynamicDataOnBuild");
            if (clear != null)
            {
                clear.boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            asset.TryAddCharacters(preload, out string missing);
            if (!string.IsNullOrEmpty(missing))
                Debug.Log($"[UI] {asset.name}: no glyph for \"{missing}\" (falls back to the body font if set)");
            if (asset.atlasTextures.Length > 1)
                Debug.LogWarning($"[UI] {asset.name}: preload needs {asset.atlasTextures.Length} atlases; lower the sampling size");
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>
        /// Light text drawn over Tiny Swords art (ribbons, buttons, wood) needs a dark outline to stay readable.
        /// A material preset shares the font atlas, so outlined texts still batch together.
        /// </summary>
        private static Material EnsureOutline(string path, TMP_FontAsset font, float width)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(font.material) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_MainTex", font.atlasTexture);
            // The mobile SDF shader only draws the outline with this keyword. The outline is centered on the glyph
            // edge, so the face is dilated to keep the letters as thick as without it.
            material.EnableKeyword("OUTLINE_ON");
            SetFloat(material, "_FaceDilate", width);
            SetFloat(material, "_OutlineWidth", width);
            if (material.HasProperty("_OutlineColor")) material.SetColor("_OutlineColor", UITheme.Hex("#1A1410"));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SetFloat(Material material, string property, float value)
        {
            if (!material.HasProperty(property) || Mathf.Approximately(material.GetFloat(property), value)) return;
            material.SetFloat(property, value);
            EditorUtility.SetDirty(material);
        }

        private static UITheme EnsureTheme(TMP_FontAsset body, TMP_FontAsset pixel, Material bodyOutline,
            Material pixelOutline)
        {
            var theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            if (theme == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ThemePath));
                theme = ScriptableObject.CreateInstance<UITheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }
            if (theme.bodyFont == null) theme.bodyFont = body;
            if (theme.pixelFont == null) theme.pixelFont = pixel;
            if (theme.bodyOutline == null) theme.bodyOutline = bodyOutline;
            if (theme.pixelOutline == null) theme.pixelOutline = pixelOutline;
            EditorUtility.SetDirty(theme);
            return theme;
        }

        /// <summary>All Vietnamese letters with diacritics, upper and lower case.</summary>
        public static string VietnameseLetters()
        {
            var chars = new System.Text.StringBuilder("ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư");
            for (int c = 0x1EA0; c <= 0x1EF9; c++) chars.Append((char)c);
            return chars.ToString();
        }
    }
}
