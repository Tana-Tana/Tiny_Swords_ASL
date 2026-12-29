using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>
    /// Everything the sign feedback layer uses: emoji / star sprites, the font, and the words, colours, sizes and
    /// timings, all editable here in the Inspector (changes apply at the next effect, also in Play). Lives in
    /// Resources so the layer finds it without scene references; made by Tools > SignQuest > UI > Build Sign FX
    /// Library (running it again keeps the words / colours / sizes).
    /// </summary>
    [CreateAssetMenu(menuName = "SignQuest/Sign FX Library", fileName = "SignFxLibrary")]
    public sealed class SignFxLibrary : ScriptableObject
    {
        public const string ResourcePath = "SignFxLibrary";

        [Serializable]
        public sealed class EmojiEntry
        {
            public SignFxEmoji Key;
            public Sprite Sprite;
        }

        public SignFxTexts Texts = new SignFxTexts();
        public SignFxVisuals Visuals = new SignFxVisuals();
        public SignFxLayout Layout = new SignFxLayout();

        [Header("Font & sprites")]
        [Tooltip("Font of every feedback text (Bangers 2.100: comic, full Vietnamese).")]
        public TMP_FontAsset Font;
        [Tooltip("Used when Font lacks a glyph of the text.")]
        public TMP_FontAsset FallbackFont;
        public List<EmojiEntry> Emojis = new List<EmojiEntry>();
        public Sprite Star;
        public Sprite Question;
        public Sprite Heart;
        [Tooltip("Plain sprite for the camera frame bars and confetti.")]
        public Sprite Pixel;

        [Header("Phần thưởng")]
        [Tooltip("Coin bay vào ô coin")] public Sprite Coin;
        [Tooltip("Đá quý (trang trí, bay vào thanh EXP cùng sao)")] public Sprite[] Gems = new Sprite[0];

        private static SignFxLibrary cached;

        public static SignFxLibrary Load()
        {
            if (cached == null) cached = Resources.Load<SignFxLibrary>(ResourcePath);
            return cached;
        }

        public Sprite Emoji(SignFxEmoji e)
        {
            foreach (var entry in Emojis)
                if (entry != null && entry.Key == e)
                    return entry.Sprite;
            return null;
        }
    }
}
