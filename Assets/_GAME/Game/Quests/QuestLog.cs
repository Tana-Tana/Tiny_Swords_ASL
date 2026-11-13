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
        public event Action<QuestData> QuestCompleted;
        public event Action Changed;

        public QuestLog(PlayerProgress progress, GameEvents events, IReadOnlyList<QuestData> quests)
        {
            _progress = progress;
            _quests = (quests ?? Array.Empty<QuestData>()).Where(q => q != null && !string.IsNullOrEmpty(q.Id)).ToList();
            Current = Find(progress.QuestId);
            events.Raised += OnEvent;
            // A quest finished in a build where it had no next quest: go on to the one added since.
            if (IsFinished && Find(Current.NextId) != null) Start(Current.NextId);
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
                _progress.Reward(step.RewardExp, step.RewardCoins);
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
        }

        private QuestData Find(string id) =>
            string.IsNullOrEmpty(id) ? null : _quests.FirstOrDefault(q => string.Equals(q.Id, id, StringComparison.OrdinalIgnoreCase));
    }
}
