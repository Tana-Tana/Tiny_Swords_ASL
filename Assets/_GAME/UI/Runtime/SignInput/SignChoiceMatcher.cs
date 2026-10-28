using System.Collections.Generic;
using AslRecognition;

namespace SignQuest.UI
{
    /// <summary>
    /// Picks the expected word a segment matches when there are several (dialogue answers, YES / NO), from one
    /// verification per expected word, in the same order (plan decision Q4).
    /// </summary>
    public static class SignChoiceMatcher
    {
        /// <summary>Several words were accepted with probabilities too close to tell apart.</summary>
        public const int Ambiguous = -2;

        /// <summary>Final score: -1 if none is accepted, the only accepted one, or the most probable accepted one
        /// if it beats the second by <paramref name="margin"/>; otherwise <see cref="Ambiguous"/>.</summary>
        public static int PickFinal(IReadOnlyList<AslWordVerification> verifications, float margin)
        {
            int best = -1, second = -1;
            for (int i = 0; i < verifications.Count; i++)
            {
                if (!verifications[i].Accepted) continue;
                if (best < 0 || verifications[i].Probability > verifications[best].Probability)
                {
                    second = best;
                    best = i;
                }
                else if (second < 0 || verifications[i].Probability > verifications[second].Probability)
                {
                    second = i;
                }
            }
            if (best < 0 || second < 0) return best;
            return verifications[best].Probability - verifications[second].Probability >= margin ? best : Ambiguous;
        }

        /// <summary>Early score: the accepted word, or -1. Early acceptance needs the word to be the model's best
        /// label, so at most one can pass.</summary>
        public static int PickEarly(IReadOnlyList<AslWordVerification> verifications)
        {
            for (int i = 0; i < verifications.Count; i++)
                if (verifications[i].Accepted) return i;
            return -1;
        }

        /// <summary>Early score: the expected word that is currently the model's best label, or -1.</summary>
        public static int Leading(IReadOnlyList<AslWordVerification> early)
        {
            for (int i = 0; i < early.Count; i++)
                if (early[i].InTopCandidates) return i;
            return -1;
        }
    }
}
