using System;
using System.Collections.Generic;
using System.Linq;
using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>
    /// The quest being played and its step, kept in <see cref="PlayerProgress"/> (QuestId / QuestStep). Only the event
    /// of the current step moves it on; each step pays its reward once ever; a finished quest starts the next.
    /// </summary>
    public sealed class QuestLog
    {
        private readonly PlayerProgress _progress;
        private readonly List<QuestData> _quests;

        public event Action<QuestStepDef> StepStarted;
        public event Action<QuestStepDef> StepCompleted;
        /// <summary>A step paid its reward (once ever); true when it levelled the player up.</summary>
        public event Action<QuestStepDef, bool> StepRewarded;
        /// <summary>The player's numbers just before the last step reward (where its show counts up from).</summary>
        public RewardStats RewardBefore { get; private set; }
        public event Action<QuestData> QuestCompleted;
        public event Action Changed;

        public QuestLog(PlayerProgress progress, GameEvents events, IReadOnlyList<QuestData> quests)
        {
            _progress = progress;
            _quests = (quests ?? Array.Empty<QuestData>()).Where(q => q != null && !string.IsNullOrEmpty(q.Id)).ToList();
            Current = Find(progress.QuestId);
            // A hand-edited or older save may point past the last step: treat it as finished.
            if (Current != null && progress.QuestStep > Current.Steps.Count) progress.QuestStep = Current.Steps.Count;
            if (progress.QuestStep < 0) progress.QuestStep = 0;
            events.Raised += OnEvent;
            // A quest finished in a build where it had no next quest: go on to the one added since.
            if (IsFinished && Find(Current.NextId) != null) Start(Current.NextId);
            else SkipDoneStep();
        }

        public QuestData Current { get; private set; }

        public int StepIndex => _progress.QuestStep;

        public bool IsFinished => Current != null && StepIndex >= Current.Steps.Count;

        public QuestStepDef CurrentStep => Current != null && !IsFinished ? Current.Steps[StepIndex] : null;

        /// <summary>The event that completes the current step; null when there is none.</summary>
        public string CurrentTarget => CurrentStep?.CompleteOn;

        public void Start(string questId)
        {
            var quest = Find(questId);
            if (quest == null) return;
            Current = quest;
            _progress.QuestId = quest.Id;
            _progress.QuestStep = 0;
            if (CurrentStep != null) StepStarted?.Invoke(CurrentStep);
            Changed?.Invoke();
            SkipDoneStep();
        }

        /// <summary>
        /// A step whose object was finished before the step asked for it (an old save, a preset, a goblin beaten early)
        /// completes at once, so the story never waits on something that is already gone.
        /// </summary>
        private void SkipDoneStep()
        {
            var step = CurrentStep;
            if (step != null && !string.IsNullOrEmpty(step.CompleteOn) && _progress.Flags.Contains(Interactable.DoneFlag(step.CompleteOn)))
                OnEvent(step.CompleteOn);
        }

        /// <summary>
        /// True once the story has reached <paramref name="questId"/>'s step <paramref name="step"/> (an empty quest id
        /// is always reached). Quests compare by their order in the list.
        /// </summary>
        public bool HasReached(string questId, int step)
        {
            if (string.IsNullOrEmpty(questId)) return true;
            int wanted = _quests.FindIndex(q => string.Equals(q.Id, questId, StringComparison.OrdinalIgnoreCase));
            int now = Current == null ? -1 : _quests.IndexOf(Current);
            if (wanted < 0 || now < 0) return false;
            return now > wanted || (now == wanted && StepIndex >= step);
        }

        public QuestTrackerInfo Tracker()
        {
            if (Current == null) return null;
            var info = new QuestTrackerInfo
            {
                Category = (Current.Type == QuestType.Main ? "QUEST CHÍNH · " : "VIỆC PHỤ · ") + Current.Chapter,
                Id = Current.Id,
                Title = Current.Title,
            };
            for (int i = 0; i < Current.Steps.Count; i++)
            {
                var state = i < StepIndex ? QuestStepState.Done : i == StepIndex ? QuestStepState.Current : QuestStepState.Upcoming;
                info.Steps.Add(new QuestStep(Current.Steps[i].Text, state));
            }
            return info;
        }

        private void OnEvent(string id)
        {
            var step = CurrentStep;
            if (step == null || !string.Equals(step.CompleteOn, id, StringComparison.OrdinalIgnoreCase)) return;

            string paidFlag = $"quest:{Current.Id}:{StepIndex}";
            if (_progress.Flags.Add(paidFlag) && (step.RewardExp > 0 || step.RewardCoins > 0))
            {
                RewardBefore = _progress.Stats();
                bool levelled = _progress.Reward(step.RewardExp, step.RewardCoins);
                StepRewarded?.Invoke(step, levelled);
            }
            _progress.QuestStep++;
            StepCompleted?.Invoke(step);

            if (IsFinished)
            {
                var done = Current;
                QuestCompleted?.Invoke(done);
                if (Find(done.NextId) != null)
                {
                    Start(done.NextId);
                    return;
                }
            }
            else
            {
                StepStarted?.Invoke(CurrentStep);
            }
            Changed?.Invoke();
            SkipDoneStep();
        }

        private QuestData Find(string id) =>
            string.IsNullOrEmpty(id) ? null : _quests.FirstOrDefault(q => string.Equals(q.Id, id, StringComparison.OrdinalIgnoreCase));
    }
}
