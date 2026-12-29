using System;
using System.Collections.Generic;
using UnityEngine;

namespace AslRecognition
{
    /// <summary>Raw per-frame result from the backend. Landmark coordinates are
    /// normalized 0..1 on the mirrored frame, origin top-left.</summary>
    public sealed class AslPrediction
    {
        public AslMode Mode { get; }
        /// <summary>Alphabet: label of this frame. Words: best label of <see cref="Word"/>, null on other frames.</summary>
        public string Label { get; }
        public float Confidence { get; }
        public bool HandPresent { get; }
        /// <summary>Words: frames recorded so far in the current segment (0 while idle).</summary>
        public int BufferFill { get; }
        public IReadOnlyList<Vector2[]> Hands { get; }
        public Vector2[] Pose { get; }
        public float LatencyMs { get; }
        /// <summary>Words: true while a sign is being recorded (hands raised).</summary>
        public bool SegmentActive { get; }
        /// <summary>Words: set on the frame where a segment ended and was scored, otherwise null.</summary>
        public AslWordSegment Word { get; }

        public AslPrediction(AslMode mode, string label, float confidence, bool handPresent, int bufferFill,
            IReadOnlyList<Vector2[]> hands, Vector2[] pose, float latencyMs,
            bool segmentActive = false, AslWordSegment word = null)
        {
            Mode = mode;
            Label = label;
            Confidence = confidence;
            HandPresent = handPresent;
            BufferFill = bufferFill;
            Hands = hands ?? Array.Empty<Vector2[]>();
            Pose = pose;
            LatencyMs = latencyMs;
            SegmentActive = segmentActive;
            Word = word;
        }
    }
}
