using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>Fight and chest rules: a hit needs an Ok attempt at pass score; the score tier sets the damage.</summary>
    public static class EncounterRules
    {
        public static bool IsHit(SignAttempt a) =>
            a != null && a.Result == AttemptResult.Ok && (a.Score?.Score ?? 0) >= SignScoreTiers.Pass;

        public static int Damage(int score) =>
            score >= SignScoreTiers.Perfect ? 14 : score >= SignScoreTiers.Strong ? 10 : 7;

        /// <summary>Hints grow by one level per wrong sign, up to 3; unsure attempts do not count.</summary>
        public static int NextHintLevel(int level, AttemptResult result) =>
            result == AttemptResult.Wrong ? (level >= 3 ? 3 : level + 1) : level;
    }
}
