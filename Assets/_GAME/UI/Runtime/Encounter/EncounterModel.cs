using UnityEngine;

namespace SignQuest.UI
{
    public enum EncounterKind
    {
        Monster,
        Chest,
    }

    /// <summary>
    /// What the encounter popup shows once the player pressed F (UI_LAYOUT_SPEC §3.2, Combat.dc.html).
    /// Filled by the fight / chest presenter, rendered by <see cref="EncounterScreen"/>.
    /// </summary>
    public sealed class EncounterModel
    {
        public EncounterKind Kind;

        // Target card.
        public string TargetName;
        /// <summary>"Lv 3" for a monster, the place for a chest.</summary>
        public string TargetSub;
        /// <summary>Monster HP; unused for chests.</summary>
        public int TargetHp;
        public int TargetHpMax = 1;
        /// <summary>Closed chest picture; null keeps the prefab's default chest.</summary>
        public Sprite TargetPicture;
        /// <summary>"5 coin · 20 EXP".</summary>
        public string Reward;

        public string PlayerName = "Pim";
        public int PlayerHp;
        public int PlayerHpMax = 1;

        // Monster only: time until its next attack.
        /// <summary>0..1 of the wait already elapsed.</summary>
        public float AttackProgress;
        /// <summary>Real seconds left before the attack.</summary>
        public float AttackSecondsLeft;
        /// <summary>Game time scale during Sign Stance (0.25).</summary>
        public float TimeScale = 0.25f;

        public SignCardInfo Sign;
        public HintInfo Hint;
        /// <summary>Signs often confused with this one; empty hides the box.</summary>
        public string Confusion;

        // Live recognition.
        /// <summary>A hand is in view and being recognized.</summary>
        public bool Recognizing;
        /// <summary>Top-1 sign the model sees right now; empty while nothing is recognized.</summary>
        public string Recognized;
        /// <summary>Last scored attempt; null before the first.</summary>
        public SignScoreResult Score;
        public int CameraFps;
    }

    /// <summary>Texts of the encounter popup, kept out of the view so they can be tested.</summary>
    public static class EncounterFormat
    {
        public static string Title(EncounterKind kind) => kind == EncounterKind.Monster ? "SIGN STANCE" : "MỞ RƯƠNG";

        public static string Tag(EncounterKind kind) => kind == EncounterKind.Monster ? "Ký để ra đòn" : "Ký để giải khoá";

        public static string PromptAction(EncounterKind kind, string targetName) =>
            kind == EncounterKind.Monster ? "Đánh " + targetName : "Mở rương";

        /// <summary>The four score bands with what each does, worst first.</summary>
        public static string TierLabel(EncounterKind kind, int tier)
        {
            switch (tier)
            {
                case 0: return kind == EncounterKind.Monster ? "<60 · Tịt đòn" : "<60 · Vẫn khoá";
                case 1: return kind == EncounterKind.Monster ? "60–74 · Thường" : "60–74 · Mở";
                case 2: return kind == EncounterKind.Monster ? "75–89 · Mạnh" : "75–89 · Mở";
                default: return "90+ · Perfect";
            }
        }

        /// <summary>Result under the big score: "Đòn mạnh", "Mở"…</summary>
        public static string ScoreLabel(EncounterKind kind, int score)
        {
            int tier = SignScoreTiers.Index(score);
            if (kind == EncounterKind.Chest) return tier == 0 ? "Vẫn khoá" : tier == 3 ? "Perfect" : "Mở";
            switch (tier)
            {
                case 0: return "Tịt đòn";
                case 1: return "Đòn thường";
                case 2: return "Đòn mạnh";
                default: return "Perfect";
            }
        }

        /// <summary>"Thời gian ×0,25 · quái ra đòn sau 3,2 s".</summary>
        public static string AttackTimer(float timeScale, float secondsLeft) =>
            $"Thời gian ×{UIFormat.Fraction(timeScale)} · quái ra đòn sau {UIFormat.OneDecimal(Mathf.Max(0f, secondsLeft))} s";

        public static string PlayerHp(EncounterModel m) => $"HP {m.PlayerName} {m.PlayerHp} / {m.PlayerHpMax}";

        public static string Reward(EncounterModel m) => "Thưởng " + m.Reward;
    }
}
