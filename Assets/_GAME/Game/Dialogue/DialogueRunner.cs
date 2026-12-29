using System.Collections.Generic;
using System.Linq;
using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>
    /// Walks one conversation: builds the dialogue popup's model for the current line (answer cards resolved through
    /// the catalog, unusable cards without a fallback dropped) and follows the picked card to the next line.
    /// </summary>
    public sealed class DialogueRunner
    {
        private readonly DialogueData _data;
        private readonly SignCatalog _catalog;
        private readonly ISignBook _book;
        private readonly bool _firstMeet;
        private readonly List<DialogueChoice> _shown = new List<DialogueChoice>();

        public DialogueRunner(DialogueData data, SignCatalog catalog, ISignBook book, bool firstMeet)
        {
            _data = data;
            _catalog = catalog;
            _book = book;
            _firstMeet = firstMeet;
        }

        public DialogueData Data => _data;

        /// <summary>The hint a "give me a hint" card (STUCK) shows; null for an ordinary answer.</summary>
        public HintInfo HintFor(DialogueChoice choice) =>
            string.IsNullOrEmpty(choice?.HintSign) ? null : SignHints.For(_catalog.Find(choice.HintSign), choice.HintLevel);

        public int LineIndex { get; private set; }

        public DialogueLine Line => LineIndex >= 0 && LineIndex < _data.Lines.Count ? _data.Lines[LineIndex] : null;

        public DialogueModel BuildModel()
        {
            var line = Line;
            int count = _data.Lines.Count;
            var m = new DialogueModel
            {
                NpcName = _data.NpcName,
                Portrait = _data.Portrait,
                Quest = _data.QuestLabel,
                Step = count > 1 ? $"{LineIndex + 1} / {count}" : "",
                Line = line?.Text,
            };
            if (_firstMeet && LineIndex == 0 && !string.IsNullOrEmpty(_data.IntroDescription))
            {
                m.FirstMeet = new NpcIntroInfo
                {
                    Chapter = _data.IntroChapter, Name = _data.NpcName, Description = _data.IntroDescription,
                    Location = _data.IntroLocation, Teaches = string.Join(" · ", Teaches()),
                };
            }
            _shown.Clear();
            foreach (var choice in line?.Choices ?? new List<DialogueChoice>())
            {
                string glyph = ResolvedSign(choice);
                if (glyph == null || _shown.Count >= DialogueModel.MaxChoices) continue;
                _shown.Add(choice);
                m.Choices.Add(new SignChoiceInfo { Glyph = glyph, Meaning = choice.Meaning, Learned = _book.Contains(glyph) });
            }
            return m;
        }

        /// <summary>The card at <paramref name="modelIndex"/> of the last built model; null when out of range.</summary>
        public DialogueChoice ChoiceAt(int modelIndex)
        {
            if (_shown.Count == 0 && Line != null) BuildModel();
            return modelIndex >= 0 && modelIndex < _shown.Count ? _shown[modelIndex] : null;
        }

        public string ResolvedSign(DialogueChoice choice) =>
            choice == null ? null : _catalog.Resolve(choice.Sign, choice.FallbackSign);

        /// <summary>Follows <paramref name="choice"/>; false when the conversation ends.</summary>
        public bool Advance(DialogueChoice choice)
        {
            _shown.Clear();
            if (choice == null || choice.NextLine < 0 || choice.NextLine >= _data.Lines.Count) return false;
            LineIndex = choice.NextLine;
            return true;
        }

        /// <summary>The conversation ran past its last line.</summary>
        public bool Ended { get; private set; }

        /// <summary>
        /// A line whose cards are all unusable (signs turned off, no fallback) cannot be answered: follow its first
        /// card's next line instead. True when it moved to another line; false when the line has cards, or when
        /// there was no next line (then <see cref="Ended"/>).
        /// </summary>
        public bool SkipUnanswerable()
        {
            if (_shown.Count > 0 || Line == null) return false;
            var first = Line.Choices != null && Line.Choices.Count > 0 ? Line.Choices[0] : null;
            if (first != null && first.NextLine >= 0 && first.NextLine < _data.Lines.Count && first.NextLine != LineIndex)
            {
                LineIndex = first.NextLine;
                return true;
            }
            Ended = true;
            return false;
        }

        /// <summary>Every sign the conversation asks for, in order, for the first-meeting card.</summary>
        private IEnumerable<string> Teaches() =>
            _data.Lines.SelectMany(l => l.Choices ?? new List<DialogueChoice>())
                .Select(ResolvedSign)
                .Where(g => g != null)
                .Distinct();
    }
}
