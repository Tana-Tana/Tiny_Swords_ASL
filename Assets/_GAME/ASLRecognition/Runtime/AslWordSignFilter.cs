namespace AslRecognition
{
    /// <summary>
    /// Free Words recognition: turns the stream of word scores (early and final) into at most one logged sign
    /// per recording. Early: two consecutive early scores of the same recording agree on a label (not NONE)
    /// with probability ≥ <c>earlyMinConfidence</c>. Otherwise the final score is logged if its best label
    /// is not NONE and reaches <c>minConfidence</c>.
    /// </summary>
    public sealed class AslWordSignFilter
    {
        private readonly float _minConfidence;
        private readonly float _earlyMinConfidence;
        private int _loggedSegment = -1;
        private int _candidateSegment = -1;
        private string _candidateLabel;

        public AslWordSignFilter(float minConfidence, float earlyMinConfidence)
        {
            _minConfidence = minConfidence;
            _earlyMinConfidence = earlyMinConfidence;
        }

        public void Reset()
        {
            _loggedSegment = _candidateSegment = -1;
            _candidateLabel = null;
        }

        public bool Push(AslWordSegment segment, string noneLabel, out string label, out float confidence)
        {
            var best = segment.Best;
            label = best.Label;
            confidence = best.Probability;
            if (segment.SegmentId == _loggedSegment) return false;

            bool valid = best.Label != noneLabel;
            bool emit;
            if (segment.IsPartial)
            {
                bool confident = valid && best.Probability >= _earlyMinConfidence;
                emit = confident && _candidateSegment == segment.SegmentId && _candidateLabel == best.Label;
                _candidateSegment = segment.SegmentId;
                _candidateLabel = confident ? best.Label : null;
            }
            else
            {
                emit = valid && best.Probability >= _minConfidence;
            }

            if (emit) _loggedSegment = segment.SegmentId;
            return emit;
        }
    }
}
