using System;
using System.Collections.Generic;
using AslRecognition;

namespace SignQuest.UI
{
    /// <summary>
    /// Turns the Words result stream into attempts at one or more expected words (plan decisions Q1, Q4): one
    /// recording (<see cref="AslWordSegment.SegmentId"/>) is one attempt. It is right as soon as an early score
    /// accepts an expected word, otherwise its final score decides: an accepted word is right, a rejected one is
    /// wrong, or uncertain when the model's best label is NONE. NONE on top is never right. After
    /// <see cref="Reset"/> a recording counts only if it starts afterwards (idle, then raised hands).
    /// Targets must be spelled as the model's labels (see <see cref="SignTargets"/>).
    /// </summary>
    public sealed class WordAttemptTracker
    {
        private readonly SignInputTuning _tuning;
        private readonly Func<string, AslWordSegment, AslWordVerification> _verify;
        private readonly string _noneLabel;
        private readonly List<string> _targets = new List<string>();
        private readonly List<AslWordVerification> _verifications = new List<AslWordVerification>();

        private bool _idleSeen;
        private bool _armed;
        private bool _wasActive;
        private int _lockedSegment = int.MinValue;
        private int _frames;
        private int _handFrames;

        /// <param name="verify">Checks a segment against one word: <see cref="AslRecognizer.VerifyWord"/>.</param>
        public WordAttemptTracker(SignInputTuning tuning, Func<string, AslWordSegment, AslWordVerification> verify,
            string noneLabel)
        {
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _verify = verify ?? throw new ArgumentNullException(nameof(verify));
            _noneLabel = noneLabel;
        }

        public SignLive Live { get; } = new SignLive();

        public IReadOnlyList<string> Targets => _targets;

        public void SetTargets(IReadOnlyList<string> words)
        {
            _targets.Clear();
            if (words != null) _targets.AddRange(words);
            Reset();
        }

        public void Reset()
        {
            _idleSeen = _armed = _wasActive = false;
            // Segment ids start over when the server restarts; only recordings after this point count anyway.
            _lockedSegment = int.MinValue;
            _frames = _handFrames = 0;
            Live.HandPresent = Live.Signing = false;
            Live.Seen = "";
            Live.LeadingChoice = -1;
        }

        /// <summary>Feeds one result; returns the attempt it finished, or null.</summary>
        public SignAttempt Push(AslPrediction p, float now)
        {
            if (p == null || p.Mode != AslMode.Words) return null;
            Live.HandPresent = p.HandPresent;
            Live.Signing = p.SegmentActive;

            if (!_armed)
            {
                if (!p.SegmentActive) _idleSeen = true;
                else if (_idleSeen) _armed = true;
                if (!_armed) return null;
            }

            if (p.SegmentActive)
            {
                if (!_wasActive) _frames = _handFrames = 0; // a new recording
                _frames++;
                if (p.HandPresent) _handFrames++;
            }
            _wasActive = p.SegmentActive;

            var segment = p.Word;
            if (segment == null || _targets.Count == 0 || segment.SegmentId == _lockedSegment) return null;

            _verifications.Clear();
            foreach (var target in _targets) _verifications.Add(_verify(target, segment));
            bool bestIsNone = segment.Best.Label == _noneLabel;
            Live.Seen = bestIsNone ? "" : segment.Best.Label;

            if (segment.IsPartial)
            {
                Live.LeadingChoice = SignChoiceMatcher.Leading(_verifications);
                int early = SignChoiceMatcher.PickEarly(_verifications);
                return early >= 0 ? Finish(segment, AttemptResult.Ok, early) : null;
            }

            int pick = SignChoiceMatcher.PickFinal(_verifications, _tuning.ChoiceMargin);
            var result = pick >= 0 && !bestIsNone ? AttemptResult.Ok
                : pick == SignChoiceMatcher.Ambiguous || bestIsNone ? AttemptResult.Uncertain
                : AttemptResult.Wrong;
            return Finish(segment, result, result == AttemptResult.Ok ? pick : -1);
        }

        private SignAttempt Finish(AslWordSegment segment, AttemptResult result, int choice)
        {
            _lockedSegment = segment.SegmentId;
            Live.LeadingChoice = -1;

            int likely = choice >= 0 ? choice : MostProbable();
            float s = _frames > 0 ? (float)_handFrames / _frames : 1f;
            float v = SignScorer.WordSpeed(segment.FrameCount, _tuning);
            bool correct = result == AttemptResult.Ok;
            float c = correct ? SignScorer.WordConfidence(_verifications[choice]) : 0f;
            var attempt = new SignAttempt
            {
                Result = result,
                Mode = AslMode.Words,
                Target = _targets[likely],
                ChoiceIndex = choice,
                Seen = segment.Best.Label == _noneLabel ? "?" : segment.Best.Label,
                Score = SignScorer.Score(correct, c, s, v, _verifications[likely].Probability, _tuning),
            };
            _frames = _handFrames = 0;
            return attempt;
        }

        private int MostProbable()
        {
            int best = 0;
            for (int i = 1; i < _verifications.Count; i++)
                if (_verifications[i].Probability > _verifications[best].Probability) best = i;
            return best;
        }
    }
}
