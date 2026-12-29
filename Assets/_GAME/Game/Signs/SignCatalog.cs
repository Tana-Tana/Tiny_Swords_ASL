using System;
using System.Collections.Generic;
using System.Linq;
using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>
    /// The signs of the game, looked up by glyph. Only <see cref="IsUsable"/> signs may be asked of the player; content
    /// that names an unusable sign falls back through <see cref="Resolve"/>.
    /// </summary>
    public sealed class SignCatalog
    {
        private readonly List<SignData> _signs = new List<SignData>();
        private readonly Dictionary<string, SignData> _byGlyph = new Dictionary<string, SignData>(StringComparer.OrdinalIgnoreCase);

        public SignCatalog(IEnumerable<SignData> signs)
        {
            foreach (var sign in signs ?? Enumerable.Empty<SignData>())
            {
                if (sign == null || string.IsNullOrWhiteSpace(sign.Glyph)) continue;
                string key = sign.Glyph.Trim();
                if (_byGlyph.ContainsKey(key)) continue;
                _byGlyph[key] = sign;
                _signs.Add(sign);
            }
        }

        public IReadOnlyList<SignData> All => _signs;

        public SignData Find(string glyph) =>
            !string.IsNullOrWhiteSpace(glyph) && _byGlyph.TryGetValue(glyph.Trim(), out var sign) ? sign : null;

        /// <summary>Known, recognized by the model and turned on for the game.</summary>
        public bool IsUsable(string glyph)
        {
            var sign = Find(glyph);
            return sign != null && sign.ModelSupported && sign.EnabledInGame;
        }

        /// <summary><paramref name="glyph"/> if usable, else <paramref name="fallback"/> if usable, else null.</summary>
        public string Resolve(string glyph, string fallback)
        {
            if (IsUsable(glyph)) return Find(glyph).Glyph;
            if (IsUsable(fallback)) return Find(fallback).Glyph;
            return null;
        }

        public IEnumerable<SignData> Usable(SignKind? kind = null) =>
            _signs.Where(s => s.ModelSupported && s.EnabledInGame && (kind == null || s.Kind == kind));
    }
}
