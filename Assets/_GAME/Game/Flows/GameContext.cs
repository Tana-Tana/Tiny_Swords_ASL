using System;
using AslRecognition;
using SignQuest.UI;
using SignQuest.Audio;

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

        /// <summary>
        /// Adds EXP and coins at once (the save is right even if the show is cut short), toasts <paramref name="toast"/>
        /// when given, and queues the reward show: pieces fly from <paramref name="origin"/> (screen centre by default)
        /// into the HUD once no popup hides it, then <paramref name="done"/> runs. Sounds and the level-up banner play
        /// with the show (spec 2026-12-18 reward FX).
        /// </summary>
        public void Reward(int exp, int coins, string toast, RewardOrigin origin = null, Action done = null)
        {
            var before = Progress.Stats();
            Progress.Reward(exp, coins);
            // Queue first: the HUD refresh then shows the held numbers, never the new ones ahead of the pieces.
            ShowReward(before, exp, coins, origin, done);
            RefreshHud();
            if (!string.IsNullOrEmpty(toast)) Toast.Show(toast);
        }

        /// <summary>Queues the show of a reward already added to <see cref="Progress"/> (from <paramref name="before"/>).</summary>
        public void ShowReward(RewardStats before, int exp, int coins, RewardOrigin origin = null, Action done = null) =>
            RewardFx.Give(new RewardFxRequest
            {
                Before = before,
                After = Progress.Stats(),
                Exp = exp,
                Coins = coins,
                Origin = origin ?? RewardOrigin.Center,
                Done = done,
            });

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
                // No known confusable: "unsure", which the book does not count as a confusion.
                Seen = correct ? target : Catalog.Find(target)?.FirstConfusable?.Glyph ?? "?",
                Score = correct
                    ? new SignScoreResult { Score = 86, Confidence = 0.92f, Stability = 0.88f, Speed = 0.74f }
                    : new SignScoreResult { Score = 31, Confidence = 0.35f, Stability = 0.42f, Speed = 0.5f },
                Owner = Input?.Owner,
            };
        }
    }
}
