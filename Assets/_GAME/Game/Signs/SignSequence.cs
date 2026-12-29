using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>
    /// Signs made one after another to open something (rune door: F then OPEN), with a fallback sequence for when
    /// one of them is turned off (castle gate: POLICE, PLEASE → OPEN).
    /// </summary>
    [Serializable]
    public sealed class SignSequence
    {
        [Tooltip("Ký theo thứ tự")] public string[] Signs = Array.Empty<string>();
        [Tooltip("Dùng khi một ký hiệu ở trên bị tắt / model không có")] public string[] Fallback = Array.Empty<string>();

        /// <summary><see cref="Signs"/> if all usable, else <see cref="Fallback"/> if all usable, else empty.</summary>
        public IReadOnlyList<string> Resolve(SignCatalog catalog)
        {
            var main = Usable(Signs, catalog);
            if (main != null) return main;
            return Usable(Fallback, catalog) ?? (IReadOnlyList<string>)Array.Empty<string>();
        }

        private static IReadOnlyList<string> Usable(string[] signs, SignCatalog catalog)
        {
            var list = (signs ?? Array.Empty<string>()).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            if (list.Count == 0 || !list.All(catalog.IsUsable)) return null;
            return list.Select(s => catalog.Find(s).Glyph).ToList();
        }
    }
}
