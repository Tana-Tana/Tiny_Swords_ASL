using System.Collections.Generic;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>
    /// Lets a non-popup overlay (the new-area banner) clear the HUD's corner blocks (quest + minimap, menu, small
    /// camera) without knowing the HUD. Each owner asks for an amount 0..1; the HUD fades those blocks to
    /// 1 − <see cref="Amount"/>, so they cross-fade with the overlay. The player card stays.
    /// </summary>
    public static class HudCorners
    {
        private static readonly Dictionary<object, float> Requests = new Dictionary<object, float>();

        /// <summary>How hidden the corners should be: the largest request, 0 when nobody asks.</summary>
        public static float Amount
        {
            get
            {
                float amount = 0f;
                foreach (var request in Requests.Values)
                    if (request > amount) amount = request;
                return amount;
            }
        }

        /// <summary>Asks for the corners to be <paramref name="amount"/> hidden; 0 withdraws the request.</summary>
        public static void Set(object owner, float amount)
        {
            if (owner == null) return;
            if (amount <= 0f) Requests.Remove(owner);
            else Requests[owner] = Mathf.Min(1f, amount);
        }

        // Domain reload is off: statics survive between Play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetForPlayMode() => Requests.Clear();
    }
}
