using System;

namespace SignQuest.UI
{
    /// <summary>How many treasure pieces a reward breaks into, and what each one is worth.</summary>
    public static class RewardSplit
    {
        public static int CoinPieces(int coins, int min, int max) => coins <= 0 ? 0 : Clamp(coins, min, max);

        public static int ExpPieces(int exp, int perPiece, int min, int max) =>
            exp <= 0 ? 0 : Clamp(exp / Math.Max(1, perPiece), min, max);

        /// <summary><paramref name="amount"/> over <paramref name="count"/> pieces, summing exactly (the first ones take the remainder).</summary>
        public static int[] Values(int amount, int count)
        {
            if (count <= 0) return Array.Empty<int>();
            amount = Math.Max(0, amount);
            var values = new int[count];
            int each = amount / count, extra = amount % count;
            for (int i = 0; i < count; i++) values[i] = each + (i < extra ? 1 : 0);
            return values;
        }

        private static int Clamp(int v, int min, int max) => Math.Max(min, Math.Min(max, v));
    }
}
