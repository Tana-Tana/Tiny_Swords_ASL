namespace SignQuest.UI
{
    /// <summary>The HUD numbers part-way through a reward's count-up, levelling up as the EXP bar fills.</summary>
    public static class ExpFill
    {
        /// <summary>
        /// <paramref name="before"/> plus <paramref name="expSoFar"/> EXP and <paramref name="coinsSoFar"/> coins. Each level's
        /// EXP cap grows by the same step as from <paramref name="before"/> to <paramref name="after"/>, and the level never
        /// passes <paramref name="after"/>'s (so the end always lands on it).
        /// </summary>
        public static RewardStats At(RewardStats before, RewardStats after, int expSoFar, int coinsSoFar)
        {
            int levels = after.Level - before.Level;
            int step = levels > 0 ? (after.ExpMax - before.ExpMax) / levels : 0;
            int level = before.Level, max = before.ExpMax, exp = before.Exp + expSoFar;
            while (level < after.Level && max > 0 && exp >= max)
            {
                exp -= max;
                level++;
                max += step;
            }
            if (level == after.Level) max = after.ExpMax;
            return new RewardStats(level, exp, max, before.Coins + coinsSoFar);
        }
    }
}
