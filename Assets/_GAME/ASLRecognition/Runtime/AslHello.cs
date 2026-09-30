using System.Collections.Generic;

namespace AslRecognition
{
    public sealed class AslHello
    {
        public int Protocol { get; }
        public IReadOnlyList<string> AlphabetLabels { get; }
        public IReadOnlyList<string> WordsLabels { get; }
        public int SequenceLength { get; }

        public AslHello(int protocol, IReadOnlyList<string> alphabetLabels, IReadOnlyList<string> wordsLabels,
            int sequenceLength)
        {
            Protocol = protocol;
            AlphabetLabels = alphabetLabels;
            WordsLabels = wordsLabels;
            SequenceLength = sequenceLength;
        }
    }
}
