using System;
using System.Collections.Generic;
using System.Linq;

namespace AslRecognition
{
    public readonly struct AslWordVerification
    {
        public readonly bool Accepted;
        /// <summary>Verify: target among the top 3 labels (else Probability is 0). VerifyEarly: target is the best label.</summary>
        public readonly bool InTopCandidates;
        /// <summary>Verify: softmax of the target against its confusers and NONE only. VerifyEarly: over all labels.</summary>
        public readonly float Probability;
        public readonly float Threshold;

        public AslWordVerification(bool accepted, bool inTopCandidates, float probability, float threshold)
        {
            Accepted = accepted;
            InTopCandidates = inTopCandidates;
            Probability = probability;
            Threshold = threshold;
        }

        public override string ToString() => FormattableString.Invariant(
            $"{(Accepted ? "accepted" : "rejected")} (p {Probability:0.00} / threshold {Threshold:0.00}, top3 {InTopCandidates})");
    }

    /// <summary>
    /// "Did the player sign <c>target</c>?" — the rule of D:\Do_An words_v4/infer/UDP_CONTRACT.md (spec §12.2):
    /// 1. the target must be among the 3 highest logits over all labels;
    /// 2. p = softmax over [target, confusers[target]..., NONE] (logits are already temperature-scaled);
    /// 3. accepted if p ≥ thresholds[target].
    /// </summary>
    public static class AslWordVerifier
    {
        public const int TopCandidates = 3;
        /// <summary>Used if the calibration has no threshold for the target (it covers every word).</summary>
        public const float DefaultThreshold = 0.5f;

        /// <summary>Default minimum probability for <see cref="VerifyEarly"/>.</summary>
        public const float EarlyMinProbability = 0.8f;

        public static AslWordVerification Verify(string target, IReadOnlyList<float> logits,
            IReadOnlyList<string> labels, AslWordsCalibration calibration)
        {
            int targetIndex = CheckTarget(target, logits, labels, calibration);
            float threshold = calibration.Thresholds.TryGetValue(target, out var t) ? t : DefaultThreshold;

            // Ties count in the target's favour: only strictly higher logits push it out of the top 3.
            int higher = logits.Count(z => z > logits[targetIndex]);
            if (higher >= TopCandidates)
                return new AslWordVerification(false, false, 0f, threshold);

            var candidates = new List<int> { targetIndex };
            if (calibration.Confusers.TryGetValue(target, out var confusers))
            {
                foreach (var label in confusers)
                {
                    int i = IndexOf(labels, label);
                    if (i >= 0 && !candidates.Contains(i)) candidates.Add(i);
                }
            }
            int none = IndexOf(labels, calibration.NoneLabel);
            if (none >= 0 && !candidates.Contains(none)) candidates.Add(none);

            double max = candidates.Max(i => logits[i]);
            double sum = candidates.Sum(i => Math.Exp(logits[i] - max));
            float p = (float)(Math.Exp(logits[targetIndex] - max) / sum);
            return new AslWordVerification(p >= threshold, true, p, threshold);
        }

        /// <summary>
        /// Stricter rule for an early score of a sign still being recorded (<see cref="AslWordSegment.IsPartial"/>):
        /// the target must be the best label overall, with softmax probability ≥ <paramref name="minProbability"/>.
        /// The calibrated thresholds are for complete signs (most are 0, "in the top 3" is enough); applied to
        /// several partial scores per sign they would accept far too easily.
        /// </summary>
        public static AslWordVerification VerifyEarly(string target, IReadOnlyList<float> logits,
            IReadOnlyList<string> labels, AslWordsCalibration calibration, float minProbability = EarlyMinProbability)
        {
            int targetIndex = CheckTarget(target, logits, labels, calibration);
            bool best = logits.All(z => z <= logits[targetIndex]);
            double max = logits.Max();
            double sum = logits.Sum(z => Math.Exp(z - max));
            float p = (float)(Math.Exp(logits[targetIndex] - max) / sum);
            return new AslWordVerification(best && p >= minProbability, best, p, minProbability);
        }

        private static int CheckTarget(string target, IReadOnlyList<float> logits, IReadOnlyList<string> labels,
            AslWordsCalibration calibration)
        {
            if (logits == null || labels == null || logits.Count != labels.Count)
                throw new ArgumentException("logits must have one value per label");
            int targetIndex = target == null ? -1 : IndexOf(labels, target);
            if (targetIndex < 0 || target == calibration.NoneLabel)
                throw new ArgumentException($"'{target}' is not a word of the words model", nameof(target));
            return targetIndex;
        }

        private static int IndexOf(IReadOnlyList<string> labels, string label)
        {
            for (int i = 0; i < labels.Count; i++)
                if (labels[i] == label) return i;
            return -1;
        }
    }
}
