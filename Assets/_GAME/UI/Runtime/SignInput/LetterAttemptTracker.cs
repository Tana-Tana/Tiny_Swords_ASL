using System;
using AslRecognition;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>
    /// Turns the Alphabet prediction stream into attempts at one target letter (plan decision Q1):
    /// holding the target for <see cref="SignInputTuning.LetterHoldSeconds"/> is right, holding another letter for
    /// <see cref="SignInputTuning.LetterWrongHoldSeconds"/> is wrong, a hand in view for
    /// <see cref="SignInputTuning.LetterUncertainSeconds"/> without holding anything is uncertain. After a right or
    /// wrong attempt the letter is locked until the hand is lowered or changes shape. Times are unscaled seconds.
    /// </summary>
    public sealed class LetterAttemptTracker
    {
        private readonly SignInputTuning _tuning;
        private string _target = "";

        private bool _hasHand;
        private float _attemptStart;
        private string _locked;
        private int _lockMisses;

        private string _candidate;
        private float _candidateSince;
        private int _mismatches;
        private string _mismatchLabel;
        private float _mismatchSince;

        private float _confidenceSum;
        private int _confidenceCount;
        private float _jitterSum;
        private int _jitterCount;
        private Vector2[] _previousHand;

        public LetterAttemptTracker(SignInputTuning tuning)
        {
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            Live = new SignLive { HoldRequired = tuning.LetterHoldSeconds };
        }

        public SignLive Live { get; }

        public void SetTarget(string letter)
        {
            _target = letter?.Trim() ?? "";
            Reset();
        }

        public void Reset()
        {
            _hasHand = false;
            _locked = null;
            _lockMisses = 0;
            ResetCandidate();
            Live.HandPresent = false;
            Live.Seen = "";
            Live.HoldSeconds = 0f;
        }

        /// <summary>Feeds one result; returns the attempt it finished, or null.</summary>
        public SignAttempt Push(AslPrediction p, float now)
        {
            if (p == null || p.Mode != AslMode.Alphabet) return null;

            if (!p.HandPresent)
            {
                Reset();
                return null;
            }
            Live.HandPresent = true;
            if (!_hasHand)
            {
                _hasHand = true;
                _attemptStart = now;
            }

            string label = IsValid(p) ? p.Label : null;
            if (_locked != null)
            {
                // One noisy frame (low confidence, a stray label) does not count as changing shape.
                if (Same(label, _locked) || ++_lockMisses <= _tuning.LetterGraceFrames)
                {
                    if (Same(label, _locked)) _lockMisses = 0;
                    UpdateLive(now);
                    return null;
                }
                // Changed shape: a new attempt starts with this frame.
                _locked = null;
                _lockMisses = 0;
                _attemptStart = now;
                ResetCandidate();
            }

            Track(label, p, now);
            UpdateLive(now);

            if (_candidate != null && _mismatches == 0)
            {
                float held = now - _candidateSince;
                bool target = Same(_candidate, _target);
                if (target && held >= _tuning.LetterHoldSeconds) return Finish(true, now);
                if (!target && held >= _tuning.LetterWrongHoldSeconds) return Finish(false, now);
            }

            // Never cut a hold of the target short.
            bool holdingTarget = _candidate != null && Same(_candidate, _target);
            if (!holdingTarget && now - _attemptStart >= _tuning.LetterUncertainSeconds)
            {
                _attemptStart = now;
                ResetCandidate();
                UpdateLive(now);
                return new SignAttempt
                {
                    Result = AttemptResult.Uncertain, Mode = AslMode.Alphabet, Target = _target, Seen = "?",
                    Score = SignScorer.Score(false, 0f, 0f, 0f, 0f, _tuning),
                };
            }
            return null;
        }

        private void Track(string label, AslPrediction p, float now)
        {
            if (_candidate == null)
            {
                if (label != null) StartCandidate(label, now, p);
                return;
            }
            if (Same(label, _candidate))
            {
                _mismatches = 0;
                AddSample(p);
                return;
            }

            // Another label (or an invalid frame): tolerated for LetterGraceFrames frames.
            if (_mismatches == 0 || !Same(label, _mismatchLabel)) _mismatchSince = now;
            _mismatches++;
            _mismatchLabel = label;
            if (_mismatches <= _tuning.LetterGraceFrames) return;

            if (label != null) StartCandidate(label, _mismatchSince, p);
            else ResetCandidate();
        }

        private SignAttempt Finish(bool correct, float now)
        {
            float c = SignScorer.LetterConfidence(_confidenceCount > 0 ? _confidenceSum / _confidenceCount : 0f, _tuning);
            float s = SignScorer.Stability(_jitterCount > 0 ? _jitterSum / _jitterCount : 0f, _tuning);
            float v = SignScorer.LetterSpeed(now - _attemptStart, _tuning);
            var attempt = new SignAttempt
            {
                Result = correct ? AttemptResult.Ok : AttemptResult.Wrong,
                Mode = AslMode.Alphabet,
                Target = _target,
                ChoiceIndex = correct ? 0 : -1,
                Seen = _candidate,
                Score = SignScorer.Score(correct, c, s, v, 0f, _tuning),
            };
            _locked = _candidate;
            _lockMisses = 0;
            ResetCandidate();
            Live.Seen = _locked;
            Live.HoldSeconds = 0f;
            return attempt;
        }

        private void StartCandidate(string label, float since, AslPrediction p)
        {
            ResetCandidate();
            _candidate = label;
            _candidateSince = since;
            AddSample(p);
        }

        private void AddSample(AslPrediction p)
        {
            _confidenceSum += p.Confidence;
            _confidenceCount++;
            var hand = p.Hands.Count > 0 ? p.Hands[0] : null;
            if (_previousHand != null && hand != null)
            {
                _jitterSum += SignScorer.HandJitter(_previousHand, hand);
                _jitterCount++;
            }
            if (hand != null) _previousHand = hand;
        }

        private void ResetCandidate()
        {
            _candidate = null;
            _mismatches = 0;
            _mismatchLabel = null;
            _confidenceSum = 0f;
            _confidenceCount = 0;
            _jitterSum = 0f;
            _jitterCount = 0;
            _previousHand = null;
        }

        private void UpdateLive(float now)
        {
            Live.Seen = _candidate ?? _locked ?? "";
            Live.HoldSeconds = _candidate != null && Same(_candidate, _target) ? now - _candidateSince : 0f;
        }

        private bool IsValid(AslPrediction p) =>
            !string.IsNullOrEmpty(p.Label)
            && p.Confidence >= _tuning.LetterMinConfidence
            && Array.FindIndex(_tuning.IgnoredLetters, l => Same(l, p.Label)) < 0;

        private static bool Same(string a, string b) =>
            a != null && b != null && string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
