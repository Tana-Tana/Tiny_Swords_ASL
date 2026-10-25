using System.Globalization;
using UnityEngine;

namespace SignQuest.UI
{
    public enum SignKind
    {
        /// <summary>Fingerspelled letter (A–Z): big glyph.</summary>
        Letter,
        Word,
    }

    /// <summary>The sign to perform, as shown by <see cref="SignCardView"/>.</summary>
    public sealed class SignCardInfo
    {
        public SignKind Kind;
        /// <summary>"T", "APPLE".</summary>
        public string Glyph;
        /// <summary>Vietnamese meaning: "Chữ T", "“quả táo”".</summary>
        public string Meaning;
        /// <summary>Why this sign was picked ("ÔN ĐIỂM YẾU"); empty hides it.</summary>
        public string Reason;
        /// <summary>Optional illustration (words); null hides it.</summary>
        public Sprite Picture;
    }

    /// <summary>Hint for the current sign (GDD 10.1). Level 0 shows nothing; from level 2 the sample video is offered.</summary>
    public sealed class HintInfo
    {
        public const int VideoLevel = 2;

        public int Level;
        public string Text;
    }

    /// <summary>One scored attempt: overall score 0–100 and its parts, each 0..1.</summary>
    public sealed class SignScoreResult
    {
        public int Score;
        /// <summary>Model confidence.</summary>
        public float Confidence;
        /// <summary>How still the hand was held.</summary>
        public float Stability;
        /// <summary>How quickly the sign was made.</summary>
        public float Speed;
    }

    /// <summary>Score bands shared by fights, chests and practice: &lt;60 · 60–74 · 75–89 · 90+.</summary>
    public static class SignScoreTiers
    {
        public const int Count = 4;
        public const int Pass = 60;
        public const int Strong = 75;
        public const int Perfect = 90;

        /// <summary>0 = failed, 1 = pass, 2 = strong, 3 = perfect.</summary>
        public static int Index(int score) =>
            score >= Perfect ? 3 : score >= Strong ? 2 : score >= Pass ? 1 : 0;
    }

    /// <summary>Vietnamese number formats used in the UI.</summary>
    public static class UIFormat
    {
        /// <summary>0.88 → "0,88".</summary>
        public static string Fraction(float value) => value.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');

        /// <summary>3.2 → "3,2".</summary>
        public static string OneDecimal(float value) => value.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');
    }
}
