using System;
using System.Linq;
using UnityEngine;

namespace AslRecognition
{
    /// <summary>Logs every stable sign to the Console, e.g. "[ASL] Alphabet: A (0.97)", and optionally the
    /// top candidates of every Words segment, e.g. "[ASL] Words segment (41 frames): HELLO 0.94, ...".</summary>
    public sealed class AslSignConsoleLogger : MonoBehaviour
    {
        [SerializeField] private AslRecognizer recognizer;
        [Tooltip("Also log each Words segment's top candidates (useful to record playtest results).")]
        [SerializeField] private bool logWordSegments = true;
        [Tooltip("Also log the early scores sent while a sign is still being recorded.")]
        [SerializeField] private bool logEarlyScores = true;

        private void OnEnable()
        {
            if (recognizer == null) return;
            recognizer.OnSignRecognized += Log;
            recognizer.OnWordSegment += LogSegment;
        }

        private void OnDisable()
        {
            if (recognizer == null) return;
            recognizer.OnSignRecognized -= Log;
            recognizer.OnWordSegment -= LogSegment;
        }

        private static void Log(AslSign sign) => Debug.Log("[ASL] " + sign);

        private void LogSegment(AslWordSegment segment)
        {
            if (!logWordSegments || (segment.IsPartial && !logEarlyScores)) return;
            string kind = segment.IsPartial ? "early score" : "segment";
            Debug.Log(FormattableString.Invariant(
                $"[ASL] Words {kind} #{segment.SegmentId} ({segment.FrameCount} frames): {string.Join(", ", segment.Top.Select(c => c.ToString()))}"));
        }
    }
}
