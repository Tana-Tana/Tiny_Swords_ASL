using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace SignQuest.UI.Editor
{
    /// <summary>
    /// Copies the Epic Toon FX emoji / symbol PNGs the sign feedback uses into UI/Sprites/Fx (the originals stay
    /// untouched: ETFX particle materials use them) and builds Resources/SignFxLibrary.asset. Safe to run again.
    /// </summary>
    public static class SignFxLibraryBuilder
    {
        private const string EtfxEmojis = "Assets/Epic Toon FX/Textures/Emojis/";
        private const string EtfxSymbols = "Assets/Epic Toon FX/Textures/Symbols/";
        private const string Folder = "Assets/_GAME/UI/Sprites/Fx";
        private const string AssetPath = "Assets/Resources/SignFxLibrary.asset";
        // Our own dynamic font asset of Bangers 2.100 (the Google Fonts release, full Vietnamese; the TMP example
        // Bangers.ttf has no Vietnamese marks). Own asset: the TMP example one would be rewritten at runtime.
        private const string FontSource = "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Bangers-Regular.ttf";
        private const string FontPath = "Assets/_GAME/UI/Fonts/FX_Bangers SDF.asset";
        // Padding / sampling size sets how thick the outline and shadow look: keep the ratio of the TMP Bangers SDF
        // the goblin +EXP/+COIN use (10 / 144), so the same outline numbers give the same look.
        private const int SamplingSize = 80, Padding = 5;
        private const string FallbackFont = "Assets/_GAME/UI/Fonts/Body_LiberationSans SDF.asset";
        private const string Pixel = "Assets/_GAME/UI/Sprites/UI_RoundRect_r32.png";

        private static readonly (SignFxEmoji key, string file)[] EmojiFiles =
        {
            (SignFxEmoji.Happy, "happy"), (SignFxEmoji.BigSmile, "bigsmile"), (SignFxEmoji.Cool, "cool"),
            (SignFxEmoji.Starstruck, "starstruck"), (SignFxEmoji.Sad, "sad"), (SignFxEmoji.Disappoint, "disappoint"),
            (SignFxEmoji.Shocked, "shocked"), (SignFxEmoji.Expressionless, "expressionless"),
            (SignFxEmoji.ThumbsUp, "thumbsup"), (SignFxEmoji.Heart, "heart"),
        };

        private static readonly string[] SymbolFiles = { "sym_star", "sym_question", "sym_heart" };

        // Reward pieces (spec 2026-12-18 reward FX): HeroEditor coin and gemstones, copied like the ETFX PNGs.
        private const string CoinFile = "Assets/HeroEditor4D/Common/Icons/Equipment/Supplies/Common/Currency/Coin.png";
        private const string GemFolder = "Assets/HeroEditor4D/FantasyHeroes/Icons/Equipment/Supplies/Basic/Currency/";
        private static readonly string[] GemFiles =
            { "BlueGemstone", "GreenGemstone", "PurpleGemstone", "RedGemstone", "YellowGemstone" };

        [MenuItem("Tools/SignQuest/UI/Build Sign FX Library")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_GAME/UI/Sprites", "Fx");
            int copied = 0;
            var emojis = new List<SignFxLibrary.EmojiEntry>();
            foreach (var (key, file) in EmojiFiles)
                emojis.Add(new SignFxLibrary.EmojiEntry { Key = key, Sprite = CopySprite(EtfxEmojis + file + ".png", ref copied) });
            var symbols = new Dictionary<string, Sprite>();
            foreach (var file in SymbolFiles) symbols[file] = CopySprite(EtfxSymbols + file + ".png", ref copied);
            var coin = CopySprite(CoinFile, ref copied);
            var gems = new List<Sprite>();
            foreach (var file in GemFiles) gems.Add(CopySprite(GemFolder + file + ".png", ref copied));

            var lib = AssetDatabase.LoadAssetAtPath<SignFxLibrary>(AssetPath);
            if (lib == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
                lib = ScriptableObject.CreateInstance<SignFxLibrary>();
                AssetDatabase.CreateAsset(lib, AssetPath);
            }
            lib.Emojis = emojis;
            lib.Star = symbols["sym_star"];
            lib.Question = symbols["sym_question"];
            lib.Heart = symbols["sym_heart"];
            lib.Pixel = AssetDatabase.LoadAssetAtPath<Sprite>(Pixel);
            lib.Coin = coin;
            lib.Gems = gems.ToArray();
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFont);
            // Sampling 64 / padding 14 (~0.22): room for the thick cartoon outline and the drop shadow.
            lib.Font = UIAssetSetup.EnsureFont(FontPath, FontSource, SamplingSize, Padding, 1024, Preload(), fallback);
            lib.FallbackFont = fallback;
            // Words, colours and sizes are left as they are: the user edits them in the Inspector.
            if (lib.Texts == null) lib.Texts = new SignFxTexts();
            if (lib.Visuals == null) lib.Visuals = new SignFxVisuals();
            if (lib.Layout == null) lib.Layout = new SignFxLayout();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();

            int missing = 0;
            foreach (var e in lib.Emojis) if (e.Sprite == null) missing++;
            foreach (var s in symbols.Values) if (s == null) missing++;
            if (lib.Pixel == null || lib.Font == null || lib.FallbackFont == null) missing++;
            if (lib.Coin == null) missing++;
            foreach (var g in lib.Gems) if (g == null) missing++;
            Debug.Log($"[SignFx] Library built: {copied} PNG copied, {emojis.Count} emoji + {symbols.Count} symbols + coin + {gems.Count} gems, {missing} missing → {AssetPath}");
        }

        /// <summary>Latin letters, digits, punctuation and every word the defaults show (Vietnamese marks included).</summary>
        private static string Preload()
        {
            var t = new SignFxTexts();
            var all = new System.Text.StringBuilder("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!?.,:·/+-×()");
            foreach (var list in new[] { t.Perfect, t.Strong, t.Pass, t.Learned, t.Wrong, t.Unsure, t.Combo3, t.Combo5, t.Combo10 })
                foreach (var s in list) all.Append(s);
            all.Append(t.ScoreLine).Append(t.SeenLine).Append(t.UnsureLine).Append(t.ComboCounter)
                .Append(t.NextSignBanner).Append(t.ThanksBanner)
                .Append(t.CoinGain).Append(t.ExpGain).Append(t.LevelUp);
            return all.ToString();
        }

        /// <summary>Copies <paramref name="source"/> into the Fx folder (unless already there) as a Single sprite.</summary>
        private static Sprite CopySprite(string source, ref int copied)
        {
            string target = Folder + "/" + Path.GetFileName(source);
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(target) == null)
            {
                if (!AssetDatabase.CopyAsset(source, target))
                {
                    Debug.LogWarning("[SignFx] Could not copy " + source);
                    return null;
                }
                copied++;
            }
            UIAssetSetup.ConfigureSprite(target, Vector4.zero);
            return AssetDatabase.LoadAssetAtPath<Sprite>(target);
        }
    }
}
