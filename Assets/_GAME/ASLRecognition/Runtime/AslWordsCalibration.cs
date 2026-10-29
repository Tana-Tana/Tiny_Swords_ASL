using System.Collections.Generic;

namespace AslRecognition
{
    /// <summary>
    /// Words model metadata sent in the server hello: models/words_v4/labels.json + calibration.json
    /// of the training repo. Used by <see cref="AslWordVerifier"/>.
    /// </summary>
    public sealed class AslWordsCalibration
    {
        /// <summary>The "not one of the words" class.</summary>
        public string NoneLabel { get; }
        public int LabelsVersion { get; }
        public int MaxSegmentFrames { get; }
        /// <summary>Per-word acceptance threshold (chosen for ≤ 2% false accepts on validation).</summary>
        public IReadOnlyDictionary<string, float> Thresholds { get; }
        /// <summary>Per-word list of words it is most often confused with.</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> Confusers { get; }

        public AslWordsCalibration(string noneLabel, int labelsVersion, int maxSegmentFrames,
            IReadOnlyDictionary<string, float> thresholds, IReadOnlyDictionary<string, IReadOnlyList<string>> confusers)
        {
            NoneLabel = noneLabel;
            LabelsVersion = labelsVersion;
            MaxSegmentFrames = maxSegmentFrames;
            Thresholds = thresholds;
            Confusers = confusers;
        }
    }
}
