using System.Collections.Generic;

namespace AslRecognition
{
    public sealed class AslHello
    {
        public int Protocol { get; }
        public IReadOnlyList<string> AlphabetLabels { get; }
        /// <summary>Words model labels, in logit order (the last one is the NONE class).</summary>
        public IReadOnlyList<string> WordsLabels { get; }
        /// <summary>Null when talking to a protocol 1 server.</summary>
        public AslWordsCalibration Words { get; }

        public AslHello(int protocol, IReadOnlyList<string> alphabetLabels, IReadOnlyList<string> wordsLabels,
            AslWordsCalibration words)
        {
            Protocol = protocol;
            AlphabetLabels = alphabetLabels;
            WordsLabels = wordsLabels;
            Words = words;
        }
    }
}
