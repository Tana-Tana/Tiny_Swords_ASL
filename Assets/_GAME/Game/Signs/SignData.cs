using System;
using System.Collections.Generic;
using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>Core = the demo script's must-work set (6 words + 12 letters); Extension = turned on after rehearsal.</summary>
    public enum SignTier
    {
        Core,
        Extension,
    }

    /// <summary>A sign this one is often confused with, and how to tell them apart.</summary>
    [Serializable]
    public sealed class Confusable
    {
        public string Glyph;
        public string Note;
    }

    /// <summary>
    /// Everything the game knows about one sign: meaning, how to sign it, hints, confusions and whether the game may
    /// use it. Plain data (the <see cref="SignDefinition"/> asset copies itself into one) so the rules are testable
    /// outside Unity.
    /// </summary>
    [Serializable]
    public sealed class SignData
    {
        public string Glyph;
        public SignKind Kind;
        /// <summary>Vietnamese meaning: "“xin chào”", "Chữ B".</summary>
        public string Meaning;
        public string Handshape;
        public string Location;
        public string Movement;
        /// <summary>Optional hint text per level 1..3; empty entries fall back to generated hints.</summary>
        public string[] Hints = Array.Empty<string>();
        public List<Confusable> Confusables = new List<Confusable>();
        public SignTier Tier = SignTier.Extension;
        /// <summary>Turned off when the sign fails rehearsal on the demo machine.</summary>
        public bool EnabledInGame = true;
        /// <summary>Set by the catalog sync: the recognizer has this label.</summary>
        public bool ModelSupported;
        /// <summary>Where the player first meets it (locked card in the Sign Book).</summary>
        public string SeenAt;

        public Confusable FirstConfusable => Confusables != null && Confusables.Count > 0 ? Confusables[0] : null;

        public SignLessonInfo ToLesson(string firstReward = "+5 coin · +15 EXP")
        {
            var confusable = FirstConfusable;
            return new SignLessonInfo
            {
                Kind = Kind, Glyph = Glyph, Meaning = Meaning, Handshape = Handshape, Location = Location,
                Movement = Movement, ConfusableGlyph = confusable?.Glyph, ConfusableNote = confusable?.Note,
                FirstReward = firstReward,
            };
        }
    }
}
