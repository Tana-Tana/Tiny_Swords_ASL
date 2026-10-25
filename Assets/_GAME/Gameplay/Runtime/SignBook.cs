using System;
using System.Collections.Generic;

namespace SignQuest
{
    /// <summary>
    /// The player's Sign Book (Sổ Ký Hiệu): which signs have been learned. Signs are identified by their glyph
    /// ("T", "HUNGRY"). The full book (medals, accuracy, review dates) comes later; the UI only needs this.
    /// </summary>
    public interface ISignBook
    {
        bool Contains(string glyph);
        void Add(string glyph);
    }

    /// <summary>Sign book kept in memory: test scenes and tests.</summary>
    public sealed class InMemorySignBook : ISignBook
    {
        private readonly HashSet<string> _signs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public InMemorySignBook(params string[] known)
        {
            foreach (var glyph in known) _signs.Add(glyph);
        }

        public int Count => _signs.Count;

        public bool Contains(string glyph) => !string.IsNullOrEmpty(glyph) && _signs.Contains(glyph);

        public void Add(string glyph)
        {
            if (!string.IsNullOrEmpty(glyph)) _signs.Add(glyph);
        }

        public void Remove(string glyph) => _signs.Remove(glyph);
    }
}
