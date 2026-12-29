namespace SignQuest.UI
{
    /// <summary>Stamp, line, emoji and stars for one attempt (spec 2026-12-18 sign feedback FX §4.3).</summary>
    public static class SignFxStyle
    {
        /// <summary>The look of <paramref name="r"/> with <paramref name="t"/>'s words (null = the built-in ones).</summary>
        public static SignFxLook For(SignFxResult r, SignFxTexts t = null)
        {
            t = t ?? SignFxTexts.Default;
            var d = SignFxTexts.Default;
            switch (r.Result)
            {
                case AttemptResult.Ok:
                    return Ok(r, t);
                case AttemptResult.Wrong:
                    return new SignFxLook
                    {
                        Stamp = r.Quiet ? null : SignFxTexts.Pick(t.Wrong, d.Wrong),
                        Line = HasSeen(r.Seen) ? SignFxTexts.Format(t.SeenLine, r.Seen, d.SeenLine) : "",
                        Emojis = new[] { SignFxEmoji.Sad, SignFxEmoji.Disappoint, SignFxEmoji.Shocked },
                        Tone = SignFxTone.Wrong,
                        // Quiet = the goblin fight, whose miss already flashes the screen frame.
                        FlashPulses = r.Quiet ? 0 : 1,
                    };
                default:
                    return new SignFxLook
                    {
                        Stamp = r.Quiet ? null : SignFxTexts.Pick(t.Unsure, d.Unsure),
                        Line = string.IsNullOrWhiteSpace(t.UnsureLine) ? d.UnsureLine : t.UnsureLine,
                        Emojis = new[] { SignFxEmoji.Expressionless },
                        Tone = SignFxTone.Unsure,
                        FlashPulses = r.Quiet ? 0 : 1,
                    };
            }
        }

        private static SignFxLook Ok(SignFxResult r, SignFxTexts t)
        {
            var d = SignFxTexts.Default;
            int tier = SignScoreTiers.Index(r.Score);
            var look = new SignFxLook { Tone = SignFxTone.Ok, FlashPulses = 1, Line = SignFxTexts.Format(t.ScoreLine, r.Score, d.ScoreLine) };
            if (r.Learned)
            {
                look.Stamp = SignFxTexts.Pick(t.Learned, d.Learned);
                look.Emojis = new[] { SignFxEmoji.Starstruck };
                look.Stars = 7;
                look.FlashPulses = 2;
                look.Tier = 2;
            }
            else if (tier >= 3)
            {
                look.Stamp = SignFxTexts.Pick(t.Perfect, d.Perfect);
                look.Emojis = new[] { SignFxEmoji.Starstruck };
                look.Stars = 7;
                look.FlashPulses = 2;
                look.Tier = 2;
            }
            else if (tier == 2)
            {
                look.Stamp = SignFxTexts.Pick(t.Strong, d.Strong);
                look.Emojis = new[] { SignFxEmoji.Cool };
                look.Stars = 5;
                look.Tier = 1;
            }
            else
            {
                look.Stamp = SignFxTexts.Pick(t.Pass, d.Pass);
                look.Emojis = new[] { SignFxEmoji.Happy, SignFxEmoji.BigSmile };
                look.Stars = 3;
            }
            if (r.Quiet)
            {
                look.Stamp = null;
                look.FlashPulses = 0;
            }
            if (!string.IsNullOrEmpty(r.Sub)) look.Line += " · " + r.Sub;
            return look;
        }

        private static bool HasSeen(string seen) => !string.IsNullOrEmpty(seen) && seen != "?";
    }
}
