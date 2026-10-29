using System;

namespace SignQuest.UI
{
    /// <summary>
    /// Every threshold of attempt detection and scoring, in one place to tune after play testing
    /// (Docs/superpowers/plans/2026-10-28-recognizer-popups.md, decisions Q1, Q2, C2, C4, C5).
    /// </summary>
    [Serializable]
    public sealed class SignInputTuning
    {
        // Letters (held hand shape).
        public float LetterMinConfidence = 0.8f;
        public float LetterHoldSeconds = 0.4f;
        /// <summary>Another letter must be held this long to count as wrong (passing shapes while changing).</summary>
        public float LetterWrongHoldSeconds = 0.8f;
        /// <summary>Hand in view this long without holding any letter: uncertain.</summary>
        public float LetterUncertainSeconds = 3f;
        /// <summary>Frames of another label tolerated inside a hold.</summary>
        public int LetterGraceFrames = 1;
        /// <summary>Model labels that are never a letter attempt.</summary>
        public string[] IgnoredLetters = { "nothing", "del", "space" };
        /// <summary>Mean landmark movement per frame, as a share of the hand size, that scores stability 0.</summary>
        public float MaxJitter = 0.05f;
        public float LetterFastSeconds = 1f;
        public float LetterSlowSeconds = 4f;

        // Words (segments).
        public int WordFastFrames = 20;
        public int WordSlowFrames = 64;
        /// <summary>Several choices accepted: the best must beat the second by this much.</summary>
        public float ChoiceMargin = 0.2f;

        // Score q = c·Wc + s·Ws + v·Wv.
        public float WeightConfidence = 0.6f;
        public float WeightStability = 0.2f;
        public float WeightSpeed = 0.2f;

        /// <summary>Free recognition (HUD): probability that scores 60 (AslSettings.wordsMinConfidence).</summary>
        public float FreeWordsFloor = 0.5f;
        /// <summary>Auto retry is allowed again only after staying connected this long.</summary>
        public float AutoRetryAfterConnectedSeconds = 60f;
    }
}
