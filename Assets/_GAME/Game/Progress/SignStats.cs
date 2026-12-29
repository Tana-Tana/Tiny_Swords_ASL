using System;
using System.Collections.Generic;
using System.Linq;
using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>One sign in the player's book: learned or not, and how every attempt went.</summary>
    public sealed class SignStats
    {
        public const int RecentCount = 10;

        public SignKind Kind;
        public string Glyph;
        public bool Learned;
        public int LearnedOrder;
        public string LearnedAt;
        public int Attempts;
        public int Correct;
        public int LastScore = -1;
        /// <summary>The <see cref="PlayerProgress.Day"/> of the last attempt; -1 before the first.</summary>
        public int LastAttemptDay = -1;
        public readonly List<AttemptResult> Recent = new List<AttemptResult>();
        /// <summary>What the model saw instead of this sign, and how often.</summary>
        public readonly Dictionary<string, int> Confusions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Percent correct; -1 before the first attempt.</summary>
        public int Accuracy => Attempts > 0 ? (int)Math.Round(100.0 * Correct / Attempts, MidpointRounding.ToEven) : -1;

        public KeyValuePair<string, int> TopConfusion => Confusions.OrderByDescending(c => c.Value).FirstOrDefault();

        public bool LastMissed => Recent.Count > 0 && Recent[Recent.Count - 1] != AttemptResult.Ok;
    }
}
