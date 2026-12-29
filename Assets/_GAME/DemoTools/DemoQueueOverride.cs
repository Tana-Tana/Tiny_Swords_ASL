using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SignQuest.Game.DemoTools
{
    /// <summary>"Every pick of this spot is this sign" (kịch bản: goblin 1 → B, goblin 2 → O, Rương Chữ → a sure letter).</summary>
    [Serializable]
    public sealed class ForcedSign
    {
        [Tooltip("EventId của điểm: defeat:goblin-1, open:ruong-chu")]
        public string SpotId;
        public string Glyph;
    }

    /// <summary>
    /// The demo's seeded sign queue: a spot listed here always gets its sign (never used up, so a goblin needing two or
    /// three blows asks the same sign each time); every other pick follows the rules.
    /// </summary>
    public sealed class DemoQueueOverride : ISignQueueOverride
    {
        private readonly List<ForcedSign> _signs;

        public DemoQueueOverride(IEnumerable<ForcedSign> signs)
        {
            _signs = (signs ?? Enumerable.Empty<ForcedSign>())
                .Where(s => s != null && !string.IsNullOrWhiteSpace(s.SpotId) && !string.IsNullOrWhiteSpace(s.Glyph)).ToList();
        }

        public bool TryNext(PickContext context, string spotId, out string glyph)
        {
            glyph = null;
            if (string.IsNullOrEmpty(spotId)) return false;
            var hit = _signs.FirstOrDefault(s => string.Equals(s.SpotId.Trim(), spotId, StringComparison.OrdinalIgnoreCase));
            if (hit == null) return false;
            glyph = hit.Glyph.Trim();
            return true;
        }
    }
}
