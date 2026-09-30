using System;
using UnityEngine;

namespace AslRecognition
{
    [Serializable]
    public sealed class StabilizerSettings
    {
        [Range(0f, 1f)] public float minConfidence = 0.8f;
        [Min(1)] public int stableFrames = 8;
        public string[] ignoredLabels = Array.Empty<string>();

        public static StabilizerSettings AlphabetDefaults() => new StabilizerSettings
        {
            minConfidence = 0.8f, stableFrames = 8, ignoredLabels = new[] { "nothing" }
        };

        public static StabilizerSettings WordsDefaults() => new StabilizerSettings
        {
            minConfidence = 0.6f, stableFrames = 6, ignoredLabels = Array.Empty<string>()
        };
    }

    /// <summary>
    /// Turns a noisy per-frame prediction stream into discrete sign events.
    /// A label is emitted after <c>stableFrames</c> consecutive valid frames, then locked:
    /// holding the sign does not re-emit. The lock is released by an invalid frame
    /// (hand lowered, low confidence, ignored label) or by another label becoming stable.
    /// </summary>
    public sealed class SignStabilizer
    {
        private readonly StabilizerSettings _settings;
        private string _candidate;
        private int _count;
        private float _confidenceSum;
        private string _locked;

        public SignStabilizer(StabilizerSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public bool Push(string label, float confidence, bool handPresent,
            out string stableLabel, out float averageConfidence)
        {
            stableLabel = null;
            averageConfidence = 0f;

            if (!IsValid(label, confidence, handPresent))
            {
                Reset();
                return false;
            }

            if (label != _candidate)
            {
                _candidate = label;
                _count = 0;
                _confidenceSum = 0f;
            }

            _count++;
            _confidenceSum += confidence;

            if (_count < _settings.stableFrames || label == _locked)
                return false;

            _locked = label;
            stableLabel = label;
            averageConfidence = _confidenceSum / _count;
            return true;
        }

        public void Reset()
        {
            _candidate = null;
            _count = 0;
            _confidenceSum = 0f;
            _locked = null;
        }

        private bool IsValid(string label, float confidence, bool handPresent) =>
            handPresent
            && !string.IsNullOrEmpty(label)
            && confidence >= _settings.minConfidence
            && Array.IndexOf(_settings.ignoredLabels, label) < 0;
    }
}
