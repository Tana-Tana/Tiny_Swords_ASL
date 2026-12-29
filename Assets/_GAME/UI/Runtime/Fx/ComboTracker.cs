namespace SignQuest.UI
{
    /// <summary>One attempt's effect on the practice combo.</summary>
    public struct ComboStep
    {
        public int Streak;
        /// <summary>Show the "Combo xN" label (streak ≥ 2).</summary>
        public bool ShowCounter;
        /// <summary>3, 5, 10, then every 5: praise + confetti.</summary>
        public bool Milestone;
        /// <summary>Milestone level: 1 = 3 in a row, 2 = 5, 3 = 10 and more; 0 = no milestone.
        /// The words come from <see cref="SignFxTexts.ComboPraise"/>.</summary>
        public int Level;
        public SignFxEmoji Emoji;
        /// <summary>Pass it to the layer: a right or wrong sign (the counter shows or hides); an uncertain one
        /// changes nothing, so the label does not bounce as if rewarded.</summary>
        public bool Notify;
    }

    /// <summary>
    /// Right signs in a row at the practice station. A wrong sign ends the streak; an uncertain one (the model's
    /// doubt, not the learner's mistake) leaves it as it is.
    /// </summary>
    public sealed class ComboTracker
    {
        public int Streak { get; private set; }

        public void Reset() => Streak = 0;

        public ComboStep Record(AttemptResult r)
        {
            if (r == AttemptResult.Ok) Streak++;
            else if (r == AttemptResult.Wrong) Streak = 0;
            var step = new ComboStep { Streak = Streak, ShowCounter = Streak >= 2, Notify = r == AttemptResult.Ok || r == AttemptResult.Wrong };
            step.Milestone = Streak == 3 || Streak == 5 || (Streak >= 10 && Streak % 5 == 0);
            if (step.Milestone)
            {
                if (Streak == 3) { step.Level = 1; step.Emoji = SignFxEmoji.ThumbsUp; }
                else if (Streak == 5) { step.Level = 2; step.Emoji = SignFxEmoji.Heart; }
                else { step.Level = 3; step.Emoji = SignFxEmoji.Starstruck; }
            }
            return step;
        }
    }
}
