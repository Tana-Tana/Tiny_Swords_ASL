using System;
using System.Collections.Generic;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>
    /// Reward show from anywhere (spec 2026-12-18 reward FX): treasure pieces fly into the HUD, coins count up, the EXP
    /// bar runs. Rewards wait while a popup hides the HUD or something <see cref="Hold"/>s them (the chest scene), then
    /// fly one by one. With no player (library missing, tests) every reward is done at once.
    /// </summary>
    public static class RewardFx
    {
        public static IRewardFxPlayer Player { get; set; }
        public static IRewardHud Hud { get; set; }
        public static RewardQueue Queue { get; private set; } = new RewardQueue();

        /// <summary>A level was reached during a count-up (Pim's level-up burst in the world hangs on it).</summary>
        public static event Action<int> LevelReached;

        private static readonly HashSet<object> Holders = new HashSet<object>();

        // Domain reload is off: nothing from the last Play session may survive into the next.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Player = null;
            Hud = null;
            Queue = new RewardQueue();
            Holders.Clear();
            LevelReached = null;
        }

        public static void Give(RewardFxRequest r)
        {
            if (r == null) return;
            if (Player == null)
            {
                r.Done?.Invoke();
                return;
            }
            Queue.Enqueue(r);
        }

        /// <summary>What the HUD shows instead of the live numbers; null = the live numbers.</summary>
        public static RewardStats? Shown => Player != null ? Queue.Shown : null;

        public static bool Held => Holders.Count > 0;

        /// <summary>Keeps rewards from flying until <paramref name="owner"/> releases them.</summary>
        public static void Hold(object owner)
        {
            if (owner != null) Holders.Add(owner);
        }

        public static void Release(object owner)
        {
            if (owner != null) Holders.Remove(owner);
        }

        /// <summary>The next reward may fly: the HUD is there and visible, and nothing holds the queue.</summary>
        public static bool CanStart => Hud != null && Hud.Visible && !Held;

        internal static void RaiseLevel(int level) => LevelReached?.Invoke(level);

        /// <summary>Stops the flight and drops every reward (each still calls its Done once).</summary>
        public static void Clear()
        {
            Player?.Stop();
            Holders.Clear();
            Queue.Clear();
        }
    }
}
