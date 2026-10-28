using System;
using AslRecognition;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>
    /// Score 0–100 of an attempt. A correct attempt scores 60 + 40·q with q = weighted confidence, stability and
    /// speed (each 0..1), so it always passes; a wrong one scores 59 × the target's probability, so it never does.
    /// </summary>
    public static class SignScorer
    {
        public static SignScoreResult Score(bool correct, float c, float s, float v, float targetProbability,
            SignInputTuning t)
        {
            c = Mathf.Clamp01(c);
            s = Mathf.Clamp01(s);
            v = Mathf.Clamp01(v);
            float q = c * t.WeightConfidence + s * t.WeightStability + v * t.WeightSpeed;
            int score = correct
                ? SignScoreTiers.Pass + Round((100 - SignScoreTiers.Pass) * q)
                : Round((SignScoreTiers.Pass - 1) * Mathf.Clamp01(targetProbability));
            return new SignScoreResult { Score = Mathf.Clamp(score, 0, 100), Confidence = c, Stability = s, Speed = v };
        }

        public static int Round(float x) => (int)Math.Round(x, MidpointRounding.AwayFromZero);

        public static float LetterConfidence(float meanConfidence, SignInputTuning t) =>
            Mathf.Clamp01((meanConfidence - t.LetterMinConfidence) / (1f - t.LetterMinConfidence));

        /// <summary>Verification probability above the word's threshold.</summary>
        public static float WordConfidence(AslWordVerification v) =>
            v.Threshold >= 1f ? 1f : Mathf.Clamp01((v.Probability - v.Threshold) / (1f - v.Threshold));

        /// <summary>Mean movement of the 21 points between two frames, divided by the hand size (wrist → middle
        /// finger base). 0 when a frame lacks points.</summary>
        public static float HandJitter(Vector2[] previous, Vector2[] current)
        {
            if (previous == null || current == null || previous.Length < 21 || current.Length < 21) return 0f;
            float size = Vector2.Distance(current[0], current[9]);
            if (size < 1e-5f) return 0f;
            float sum = 0f;
            for (int i = 0; i < 21; i++) sum += Vector2.Distance(previous[i], current[i]);
            return sum / 21f / size;
        }

        public static float Stability(float meanJitter, SignInputTuning t) =>
            1f - Mathf.Clamp01(meanJitter / t.MaxJitter);

        public static float LetterSpeed(float seconds, SignInputTuning t) =>
            1f - Mathf.Clamp01((seconds - t.LetterFastSeconds) / (t.LetterSlowSeconds - t.LetterFastSeconds));

        public static float WordSpeed(int frames, SignInputTuning t) =>
            1f - Mathf.Clamp01((float)(frames - t.WordFastFrames) / (t.WordSlowFrames - t.WordFastFrames));

        /// <summary>Free recognition (no target): 60 at the floor probability, 100 when certain.</summary>
        public static int FreeScore(float probability, SignInputTuning t) =>
            SignScoreTiers.Pass + Round((100 - SignScoreTiers.Pass) *
                                        Mathf.Clamp01((probability - t.FreeWordsFloor) / (1f - t.FreeWordsFloor)));
    }
}
