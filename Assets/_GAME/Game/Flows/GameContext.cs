using System;
using AslRecognition;
using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>The services every flow and interactable shares during one play session.</summary>
    public sealed class GameContext
    {
        public ISignInput Input;
        public SignCatalog Catalog;
        public PlayerProgress Progress;
        public SignQueue Queue;
        public QuestLog Quests;
        public GameEvents Events;
        public LearningLog Log;
        public SignVideoLibrary Videos;
        /// <summary>Redraws the HUD (stats, quest tracker).</summary>
        public Action RefreshHud = () => { };
        /// <summary>Runs an action after unscaled seconds (the game's coroutine runner).</summary>
        public Action<float, Action> After = (_, action) => action();
        /// <summary>What the player is doing now ("npc", "chest", "monster", "station"): stamped on log lines.</summary>
        public string Source = "";

        /// <summary>Adds EXP and coins, toasts <paramref name="toast"/> and "Lên cấp N!" on a level-up.</summary>
        public void Reward(int exp, int coins, string toast)
        {
            bool levelled = Progress.Reward(exp, coins);
            RefreshHud();
            if (!string.IsNullOrEmpty(toast)) Toast.Show(toast);
            if (levelled) Toast.Show($"Lên cấp {Progress.Level}!");
        }

        /// <summary>The lesson card of a sign, with its sample video.</summary>
        public SignLessonInfo Lesson(string glyph)
        {
            var lesson = Catalog.Find(glyph)?.ToLesson()
                         ?? new SignLessonInfo { Kind = glyph != null && glyph.Length == 1 ? SignKind.Letter : SignKind.Word, Glyph = glyph, Meaning = glyph };
            if (Videos != null) Videos.Fill(lesson);
            return lesson;
        }

        public SignKind KindOf(string glyph) =>
            Catalog.Find(glyph)?.Kind ?? (glyph != null && glyph.Length == 1 ? SignKind.Letter : SignKind.Word);

        /// <summary>
        /// A made-up attempt at <paramref name="target"/> (F5 right / F6 wrong on stage), handled exactly like one from
        /// the model.
        /// </summary>
        public SignAttempt ForcedAttempt(string target, bool correct)
        {
            var kind = KindOf(target);
            return new SignAttempt
            {
                Result = correct ? AttemptResult.Ok : AttemptResult.Wrong,
                Mode = kind == SignKind.Letter ? AslMode.Alphabet : AslMode.Words,
                Target = target,
                ChoiceIndex = correct ? 0 : -1,
                Seen = correct ? target : WrongGuess(target, kind),
                Score = correct
                    ? new SignScoreResult { Score = 86, Confidence = 0.92f, Stability = 0.88f, Speed = 0.74f }
                    : new SignScoreResult { Score = 31, Confidence = 0.35f, Stability = 0.42f, Speed = 0.5f },
                Owner = Input?.Owner,
            };
        }

        private string WrongGuess(string target, SignKind kind)
        {
            var confusable = Catalog.Find(target)?.FirstConfusable;
            if (!string.IsNullOrEmpty(confusable?.Glyph)) return confusable.Glyph;
            if (kind == SignKind.Letter) return target == "A" ? "S" : "A";
            return target == "NO" ? "YES" : "NO";
        }
    }
}
