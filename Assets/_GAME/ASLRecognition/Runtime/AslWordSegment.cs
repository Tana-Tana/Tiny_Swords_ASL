using System;
using System.Collections.Generic;

namespace AslRecognition
{
    public readonly struct AslWordCandidate
    {
        public readonly string Label;
        public readonly float Probability;

        public AslWordCandidate(string label, float probability)
        {
            Label = label;
            Probability = probability;
        }

        public override string ToString() => FormattableString.Invariant($"{Label} {Probability:0.00}");
    }

    /// <summary>
    /// One signed segment in Words mode (hands raised → sign → hands lowered or held still), as scored by
    /// the server. Pass it to <see cref="AslRecognizer.VerifyWord"/> to check it against a target word.
    /// While a sign is still being recorded the server also sends early scores of the frames so far
    /// (<see cref="IsPartial"/>); all scores of one recording share a <see cref="SegmentId"/>.
    /// </summary>
    public sealed class AslWordSegment
    {
        /// <summary>Temperature-scaled logits, in <see cref="AslHello.WordsLabels"/> order.</summary>
        public IReadOnlyList<float> Logits { get; }
        /// <summary>Best candidates over all labels, most likely first (the "NONE" label included).</summary>
        public IReadOnlyList<AslWordCandidate> Top { get; }
        public int FrameCount { get; }
        /// <summary>True for an early score while the sign is still being recorded; false for the final one.</summary>
        public bool IsPartial { get; }
        /// <summary>Same for every score (early and final) of one recording; increases per recording.</summary>
        public int SegmentId { get; }
        public AslWordCandidate Best => Top[0];

        public AslWordSegment(IReadOnlyList<float> logits, IReadOnlyList<AslWordCandidate> top, int frameCount,
            bool isPartial = false, int segmentId = 0)
        {
            Logits = logits ?? throw new ArgumentNullException(nameof(logits));
            Top = top != null && top.Count > 0 ? top : throw new ArgumentException("needs at least one candidate", nameof(top));
            FrameCount = frameCount;
            IsPartial = isPartial;
            SegmentId = segmentId;
        }
    }
}
