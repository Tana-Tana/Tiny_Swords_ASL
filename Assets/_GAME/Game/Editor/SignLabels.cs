using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace SignQuest.Game.Editor
{
    /// <summary>Reads the recognizer's label files (words labels.json, alphabet.json).</summary>
    public static class SignLabels
    {
        public const string WordsPath = "ASLServer~/models/words_v4/labels.json";
        public const string AlphabetPath = "ASLServer~/labels/alphabet.json";

        private static readonly Regex LabelsArray = new Regex("\"labels\"\\s*:\\s*\\[(?<items>[^\\]]*)\\]");
        private static readonly Regex Item = new Regex("\"(?<s>(?:[^\"\\\\]|\\\\.)*)\"");

        /// <summary>
        /// The <c>labels</c> array of the words model, in order, without NONE. The file also holds dicts
        /// (<c>tier</c>, …) that JsonUtility cannot read, so only that array is scanned.
        /// </summary>
        public static List<string> ParseWords(string labelsJson)
        {
            var result = new List<string>();
            var match = LabelsArray.Match(labelsJson ?? "");
            if (!match.Success) return result;
            foreach (Match m in Item.Matches(match.Groups["items"].Value))
            {
                string label = m.Groups["s"].Value.Trim();
                if (label.Length > 0 && label != "NONE") result.Add(label);
            }
            return result;
        }

        /// <summary>The letters A–Z of the alphabet model (drops del, nothing, space).</summary>
        public static List<string> ParseLetters(string alphabetJson)
        {
            var result = new List<string>();
            foreach (Match m in Item.Matches(alphabetJson ?? ""))
            {
                string label = m.Groups["s"].Value.Trim();
                if (label.Length == 1 && label[0] >= 'A' && label[0] <= 'Z') result.Add(label);
            }
            return result;
        }
    }
}
