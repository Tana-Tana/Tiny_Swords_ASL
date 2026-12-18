using System;
using System.Linq;
using SignQuest.Audio;
using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>
    /// Turns the session's events into sounds: sign attempts, quests, learning, new areas, and the music for fights and
    /// the D1 dungeon. One per <see cref="Game"/>; disposed with it so a restart never doubles the sounds.
    /// </summary>
    public sealed class SoundHooks : IDisposable
    {
        /// <summary>Regions that play the dungeon music (Chapter 1 content ids).</summary>
        public static readonly string[] DungeonRegions = { "ham-d1", "tien-sanh-d1" };

        private readonly GameContext _ctx;
        private readonly ISoundOut _sound;
        private readonly Action<UnityEngine.Transform> _onEngaged;
        private readonly Action<RegionData> _onRegion;
        private RegionTracker _regions;
        private bool _inCombat;
        private bool _inDungeon;
        private bool _disposed;

        public SoundHooks(GameContext ctx, ISoundOut sound)
        {
            _ctx = ctx;
            _sound = sound;
            _onEngaged = t => OnEngaged(t != null);
            _onRegion = r => OnRegion(r?.Id);

            if (_ctx.Input != null) _ctx.Input.AttemptCompleted += OnAttempt;
            if (_ctx.Progress != null) _ctx.Progress.Learned += OnLearned;
            if (_ctx.Events != null) _ctx.Events.Raised += OnEvent;
            if (_ctx.Quests != null)
            {
                _ctx.Quests.StepStarted += OnStepStarted;
                _ctx.Quests.StepRewarded += OnStepRewarded;
                _ctx.Quests.QuestCompleted += OnQuestCompleted;
            }
            CombatStage.EngagedChanged += _onEngaged;
            _sound.Music(SoundKeys.MusicExplore);
        }

        public void Attach(RegionTracker regions)
        {
            if (_disposed || regions == null) return;
            _regions = regions;
            _regions.Changed += _onRegion;
        }

        internal void OnEngaged(bool engaged)
        {
            if (_disposed || engaged == _inCombat) return;
            _inCombat = engaged;
            if (engaged) _sound.PushMusic(SoundKeys.MusicCombat);
            else _sound.PopMusic(SoundKeys.MusicCombat);
        }

        internal void OnRegion(string regionIdOrNull)
        {
            if (_disposed) return;
            bool dungeon = regionIdOrNull != null && DungeonRegions.Contains(regionIdOrNull);
            if (dungeon == _inDungeon) return;
            _inDungeon = dungeon;
            if (dungeon) _sound.PushMusic(SoundKeys.MusicDungeon);
            else _sound.PopMusic(SoundKeys.MusicDungeon);
        }

        private void OnAttempt(SignAttempt a)
        {
            if (a == null) return;
            if (a.Result == AttemptResult.Ok) _sound.Play(SoundKeys.SignOk);
            else if (a.Result == AttemptResult.Wrong) _sound.Play(SoundKeys.SignWrong);
            // Uncertain: the recognizer was not sure, so no "wrong" sound.
        }

        private void OnLearned(string glyph, SignStats stats) => _sound.Play(SoundKeys.SignLearned);

        private void OnEvent(string id)
        {
            if (id.StartsWith("enter:", StringComparison.OrdinalIgnoreCase)) _sound.Play(SoundKeys.WorldArea);
        }

        private void OnStepStarted(QuestStepDef step) => _sound.Play(SoundKeys.QuestStep);

        private void OnStepRewarded(QuestStepDef step, bool levelled)
        {
            _sound.Play(SoundKeys.QuestReward);
            if (levelled) _sound.Play(SoundKeys.SignLevelup);
        }

        private void OnQuestCompleted(QuestData quest) => _sound.Play(SoundKeys.QuestComplete);

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_ctx.Input != null) _ctx.Input.AttemptCompleted -= OnAttempt;
            if (_ctx.Progress != null) _ctx.Progress.Learned -= OnLearned;
            if (_ctx.Events != null) _ctx.Events.Raised -= OnEvent;
            if (_ctx.Quests != null)
            {
                _ctx.Quests.StepStarted -= OnStepStarted;
                _ctx.Quests.StepRewarded -= OnStepRewarded;
                _ctx.Quests.QuestCompleted -= OnQuestCompleted;
            }
            CombatStage.EngagedChanged -= _onEngaged;
            if (_regions != null) _regions.Changed -= _onRegion;
        }
    }
}
