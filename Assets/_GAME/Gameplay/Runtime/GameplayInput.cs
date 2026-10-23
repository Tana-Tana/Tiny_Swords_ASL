using System;
using System.Collections.Generic;
using UnityEngine;

namespace SignQuest
{
    /// <summary>
    /// Whether world input (movement, attack keys) is allowed. Popups block it while open; gameplay scripts
    /// such as Player check <see cref="Blocked"/> before reading the keyboard.
    /// Several owners can block at once; input comes back when the last one unblocks.
    /// </summary>
    public static class GameplayInput
    {
        private static readonly HashSet<object> Blockers = new HashSet<object>();

        public static bool Blocked => Blockers.Count > 0;

        /// <summary>Raised with the new value of <see cref="Blocked"/> when it changes.</summary>
        public static event Action<bool> BlockedChanged;

        public static void SetBlocked(object owner, bool blocked)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            bool before = Blocked;
            if (blocked) Blockers.Add(owner);
            else Blockers.Remove(owner);
            if (Blocked != before) BlockedChanged?.Invoke(Blocked);
        }

        // Domain reload is off in this project (Enter Play Mode Options): statics survive between Play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetForPlayMode()
        {
            Blockers.Clear();
            BlockedChanged = null;
        }
    }
}
