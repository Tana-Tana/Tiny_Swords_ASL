namespace SignQuest.UI
{
    /// <summary>Epic Toon FX emoji pictures the sign feedback uses (copied into UI/Sprites/Fx).</summary>
    public enum SignFxEmoji { Happy, BigSmile, Cool, Starstruck, Sad, Disappoint, Shocked, Expressionless, ThumbsUp, Heart }

    /// <summary>Colour family of a feedback: green, red or grey.</summary>
    public enum SignFxTone { Ok, Wrong, Unsure }

    /// <summary>One sign attempt as the feedback layer shows it.</summary>
    public sealed class SignFxResult
    {
        public AttemptResult Result;
        public int Score;
        /// <summary>What the model saw; empty or "?" shows no "Máy thấy" line.</summary>
        public string Seen;
        /// <summary>Extra line after the score, e.g. "2/3" in a lesson.</summary>
        public string Sub;
        /// <summary>The lesson is complete with this attempt ("ĐÃ THUỘC!").</summary>
        public bool Learned;
        /// <summary>No stamp, only the emoji and the seen line (the goblin fight has its own show).</summary>
        public bool Quiet;

        public static SignFxResult From(SignAttempt a) => new SignFxResult
        {
            Result = a.Result,
            Score = a.Score?.Score ?? 0,
            Seen = a.Seen,
        };
    }

    /// <summary>What to draw for a <see cref="SignFxResult"/> (made by <see cref="SignFxStyle.For"/>).</summary>
    public sealed class SignFxLook
    {
        /// <summary>Big stamp word; null for a quiet result.</summary>
        public string Stamp;
        /// <summary>Rich-text line under the stamp; may be empty.</summary>
        public string Line;
        /// <summary>Pick one at random.</summary>
        public SignFxEmoji[] Emojis;
        public int Stars;
        public SignFxTone Tone;
        /// <summary>For an Ok tone: 0 pass, 1 strong, 2 perfect/learned (picks the stamp colours).</summary>
        public int Tier;
        public int FlashPulses;
    }
}
