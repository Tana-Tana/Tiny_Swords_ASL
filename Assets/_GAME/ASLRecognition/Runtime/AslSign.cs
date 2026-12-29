using System;

namespace AslRecognition
{
    /// <summary>A stable, recognized sign — what gameplay code should react to.</summary>
    public readonly struct AslSign
    {
        public readonly string Label;
        public readonly float Confidence;
        public readonly AslMode Mode;
        public readonly float Time;

        public AslSign(string label, float confidence, AslMode mode, float time)
        {
            Label = label;
            Confidence = confidence;
            Mode = mode;
            Time = time;
        }

        // Invariant formatting: OS locale (e.g. vi-VN) would otherwise print "0,97" instead of "0.97".
        public override string ToString() => FormattableString.Invariant($"{Mode}: {Label} ({Confidence:0.00})");
    }
}
