using System.Collections.Generic;

namespace SignQuest.UI
{
    /// <summary>Where practice was opened from (UI_LAYOUT_SPEC §3.6).</summary>
    public enum PracticeSource
    {
        /// <summary>Daily round at a practice station: four phases of turns, the phase bar on top.</summary>
        Station,
        /// <summary>One sign picked in the Sign Book: free practice, no phase bar.</summary>
        SignBook,
    }

    /// <summary>One phase of a station round ("Khởi động", "Ôn điểm yếu"…), one result per turn.</summary>
    public sealed class PracticePhase
    {
        public string Name;
        /// <summary>Ok / Wrong / Uncertain once done, <see cref="AttemptResult.Next"/> for the current turn, Empty after.</summary>
        public List<AttemptResult> Turns = new List<AttemptResult>();
        /// <summary>"Kiểm tra nhanh": the sample video is hidden.</summary>
        public bool HidesVideo;
    }

    /// <summary>
    /// "Trạm Luyện Tập" / "Luyện 1 ký hiệu" popup (UI_LAYOUT_SPEC §3.6, Station.dc.html): the sign, its sample video and
    /// hint, the camera with the hold timer and the model's top two guesses, the last attempt, how to sign it, the
    /// progress to the next medal and where the sign shows up in the game.
    /// </summary>
    public sealed class PracticeModel
    {
        public const int RecentCount = 10;

        public PracticeSource Source;
        /// <summary>"Làng (33, 37) · lượt luyện hôm nay, chỉ lấy từ Sổ".</summary>
        public string Subtitle;
        public int ExpToday, ExpCap, CoinToday, CoinCap;
        /// <summary>Station only.</summary>
        public List<PracticePhase> Phases = new List<PracticePhase>();

        public SignLessonInfo Sign;
        public SignMedal Medal = SignMedal.New;
        /// <summary>"Học Viện Lâu đài"; empty hides the line.</summary>
        public string LearnedAt;
        /// <summary>Sign the player's attempts are often taken for ("S"), and how many times.</summary>
        public string OftenConfusedAs;
        public int ConfusedCount;
        /// <summary>Signs that look alike ("S", "A", "M", "N"); <see cref="OftenConfusedAs"/> is framed red.</summary>
        public List<string> Confusables = new List<string>();
        /// <summary>Null or level 0 hides the hint.</summary>
        public HintInfo Hint;

        public int CameraFps;
        /// <summary>How long the hand has been held still, against <see cref="HoldRequired"/>.</summary>
        public float HoldSeconds;
        public float HoldRequired = 0.4f;
        /// <summary>The model's best guess right now; empty when no hand is seen.</summary>
        public string TopGlyph;
        public string SecondGlyph;
        public float SecondProbability;

        /// <summary>What the model saw on the last attempt; empty before the first.</summary>
        public string LastGlyph;
        public bool LastCorrect;
        /// <summary>Feedback on the last attempt (rich text).</summary>
        public string Feedback;

        /// <summary>Mastery score "M".</summary>
        public int Mastery;
        public int CorrectCount, CorrectNeeded;
        /// <summary>Accuracy in percent and the percent the next medal needs.</summary>
        public int Accuracy, AccuracyNeeded;
        /// <summary>Last attempts, oldest first, at most <see cref="RecentCount"/>.</summary>
        public List<AttemptResult> Recent = new List<AttemptResult>();
        /// <summary>"Quái: goblin trại (35, 27)".</summary>
        public List<string> SeenIn = new List<string>();

        public bool IsSession => Source == PracticeSource.Station;

        // Body font: the pixel font has no Vietnamese accents.
        public string Title => IsSession ? "TRẠM LUYỆN TẬP" : "LUYỆN 1 KÝ HIỆU";

        public string DailyLabel => $"Hôm nay EXP {ExpToday}/{ExpCap} · coin {CoinToday}/{CoinCap}";

        // ---- Station round ----

        public int TotalTurns
        {
            get
            {
                int total = 0;
                foreach (var phase in Phases) total += phase.Turns.Count;
                return total;
            }
        }

        /// <summary>1-based number of the current turn over the whole round; TotalTurns + 1 when done.</summary>
        public int Turn
        {
            get
            {
                int done = 0;
                foreach (var phase in Phases)
                    foreach (var turn in phase.Turns)
                    {
                        if (turn == AttemptResult.Next || turn == AttemptResult.Empty) return done + 1;
                        done++;
                    }
                return done + 1;
            }
        }

        /// <summary>Index of the phase the current turn is in; -1 when the round is over (or not a session).</summary>
        public int CurrentPhase
        {
            get
            {
                if (!IsSession) return -1;
                for (int i = 0; i < Phases.Count; i++)
                    foreach (var turn in Phases[i].Turns)
                        if (turn == AttemptResult.Next || turn == AttemptResult.Empty) return i;
                return -1;
            }
        }

        /// <summary>The current phase also says which turn it is: "Ôn điểm yếu · lượt 5/10".</summary>
        public string PhaseLabel(int index) =>
            index == CurrentPhase ? $"{Phases[index].Name} · lượt {Turn}/{TotalTurns}" : Phases[index].Name;

        public bool VideoHidden
        {
            get
            {
                int phase = CurrentPhase;
                return phase >= 0 && Phases[phase].HidesVideo;
            }
        }

        public static ThemeToken TurnColor(AttemptResult result)
        {
            switch (result)
            {
                case AttemptResult.Next: return ThemeToken.Gold;
                case AttemptResult.Empty: return ThemeToken.Slate;
                default: return AttemptDots.FillColor(result);
            }
        }

        // ---- Sign card ----

        public string LearnedAtLabel => string.IsNullOrEmpty(LearnedAt) ? "" : "Học ở " + LearnedAt;

        public string ConfusedLabel => string.IsNullOrEmpty(OftenConfusedAs) || ConfusedCount <= 0
            ? ""
            : $"Hay nhầm thành {OftenConfusedAs} ({ConfusedCount} lần)";

        // ---- Camera ----

        /// <summary>"0,28 / 0,4 s".</summary>
        public string HoldLabel => $"{UIFormat.Fraction(HoldSeconds)} / {UIFormat.OneDecimal(HoldRequired)} s";

        public float HoldRatio => HoldRequired > 0f ? Clamp01(HoldSeconds / HoldRequired) : 0f;

        /// <summary>"top-2: S 0,08"; empty without a second guess.</summary>
        public string SecondLabel => string.IsNullOrEmpty(SecondGlyph)
            ? ""
            : $"top-2: {SecondGlyph} {UIFormat.Fraction(SecondProbability)}";

        // ---- Progress ----

        /// <summary>The medal after <see cref="Medal"/>; Diamond stays Diamond.</summary>
        public static SignMedal NextMedal(SignMedal medal) =>
            medal <= SignMedal.New ? SignMedal.Bronze : medal >= SignMedal.Diamond ? SignMedal.Diamond : medal + 1;

        public string NextMedalLabel => Medal >= SignMedal.Diamond
            ? "ĐÃ ĐẠT KIM CƯƠNG"
            : "TỚI " + SignMedals.Label(NextMedal(Medal));

        public string MasteryLabel => $"M = {Mastery}";
        public string CorrectLabel => $"{CorrectCount}/{CorrectNeeded}";
        public string AccuracyLabel => $"{Accuracy}/{AccuracyNeeded}";
        public float CorrectRatio => Ratio(CorrectCount, CorrectNeeded);
        public float AccuracyRatio => Ratio(Accuracy, AccuracyNeeded);

        public static float Ratio(int value, int needed) => needed > 0 ? Clamp01((float)value / needed) : 1f;

        // ---- Attempts ----

        /// <summary>
        /// Records an attempt: the last-attempt box, the 10 recent results, the correct count, and in a station
        /// round the current turn (the next one becomes current).
        /// </summary>
        public void Record(AttemptResult result, string seen, string feedback)
        {
            LastGlyph = seen;
            LastCorrect = result == AttemptResult.Ok;
            Feedback = feedback;
            Recent.Add(result);
            while (Recent.Count > RecentCount) Recent.RemoveAt(0);
            if (result == AttemptResult.Ok) CorrectCount++;
            AdvanceTurn(result);
        }

        /// <summary>"Bỏ qua": a station turn counts as missed; nothing else changes.</summary>
        public void Skip() => AdvanceTurn(AttemptResult.Wrong);

        private void AdvanceTurn(AttemptResult result)
        {
            if (!IsSession) return;
            bool marked = false;
            foreach (var phase in Phases)
                for (int i = 0; i < phase.Turns.Count; i++)
                {
                    var turn = phase.Turns[i];
                    if (!marked && (turn == AttemptResult.Next || turn == AttemptResult.Empty))
                    {
                        phase.Turns[i] = result;
                        marked = true;
                    }
                    else if (marked && turn == AttemptResult.Empty)
                    {
                        phase.Turns[i] = AttemptResult.Next;
                        return;
                    }
                }
        }

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
