using System;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>Draws the sign feedback; in Play this is <see cref="SignFxLayer"/>.</summary>
    public interface ISignFxPlayer
    {
        void Result(SignFxLook look, UIScreen screen);
        /// <summary>Must call <paramref name="done"/> exactly once, also when cancelled.</summary>
        void NewSign(string glyph, string meaning, string banner, UIScreen screen, Action done);
        void Combo(ComboStep step, UIScreen screen);
        void Clear();
    }

    /// <summary>
    /// Sign feedback from anywhere: the result of an attempt, the "next sign" intro and the practice combo.
    /// With no player (library missing, tests, quitting) every call does nothing, and NewSign's callback still runs.
    /// </summary>
    public static class SignFx
    {
        public static ISignFxPlayer Player { get; set; }

        /// <summary>The words in use: the library's (edited in the Inspector, live in Play) once the layer is up.</summary>
        public static SignFxTexts Texts { get; set; } = new SignFxTexts();

        // Domain reload is off: a player from the last Play session must not survive into the next.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Player = null;
            Texts = new SignFxTexts();
        }

        public static void Result(SignFxResult r, UIScreen screen)
        {
            if (r == null) return;
            Player?.Result(SignFxStyle.For(r, Texts), screen);
        }

        public static void NewSign(string glyph, string meaning, UIScreen screen, Action done, string banner = null)
        {
            if (Player == null)
            {
                done?.Invoke();
                return;
            }
            if (string.IsNullOrEmpty(banner)) banner = Texts?.NextSignBanner;
            if (string.IsNullOrEmpty(banner)) banner = SignFxTexts.Default.NextSignBanner;
            Player.NewSign(glyph, meaning, banner, screen, done);
        }

        public static void Combo(ComboStep step, UIScreen screen) => Player?.Combo(step, screen);

        public static void Clear() => Player?.Clear();
    }
}
