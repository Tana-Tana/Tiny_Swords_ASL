using System.Collections.Generic;
using NUnit.Framework;
using SignQuest.UI;

namespace SignQuest.Game.Tests
{
    public sealed class DialogueTargetsTests
    {
        private static SignKind KindOf(string g) => g.Length == 1 ? SignKind.Letter : SignKind.Word;

        private static List<SignChoiceInfo> Cards(params (string glyph, bool learned)[] cards)
        {
            var list = new List<SignChoiceInfo>();
            foreach (var (glyph, learned) in cards) list.Add(new SignChoiceInfo { Glyph = glyph, Learned = learned });
            return list;
        }

        [Test]
        public void MixedLine_ListensToAnswerKindOnly()
        {
            var cards = Cards(("STUCK", true), ("A", true), ("T", true));
            var (kind, targets, map) = DialogueTargets.Listen(cards, new[] { true, false, false }, KindOf);
            Assert.AreEqual(SignKind.Letter, kind);
            CollectionAssert.AreEqual(new[] { "A" }, targets);
            CollectionAssert.AreEqual(new[] { 1 }, map);
        }

        [Test]
        public void WordsLine_ListensToAllLearned()
        {
            var cards = Cards(("HELLO", true), ("NO", false), ("YES", true));
            var (kind, targets, map) = DialogueTargets.Listen(cards, new[] { false, false, false }, KindOf);
            Assert.AreEqual(SignKind.Word, kind);
            CollectionAssert.AreEqual(new[] { "HELLO", "YES" }, targets);
            CollectionAssert.AreEqual(new[] { 0, 2 }, map);
        }

        [Test]
        public void OnlyHintLearned_ListensToNothingOnALetterLine()
        {
            var cards = Cards(("STUCK", true), ("A", false), ("T", false));
            var (kind, targets, _) = DialogueTargets.Listen(cards, new[] { true, false, false }, KindOf);
            Assert.AreEqual(SignKind.Letter, kind);
            CollectionAssert.IsEmpty(targets);
        }

        [Test]
        public void CardForSeen_PicksOtherLearnedCardOfSameKind()
        {
            var cards = Cards(("STUCK", true), ("A", true), ("T", true), ("E", false));
            Assert.AreEqual(2, DialogueTargets.CardForSeen(cards, "t", SignKind.Letter, KindOf));
            Assert.AreEqual(-1, DialogueTargets.CardForSeen(cards, "E", SignKind.Letter, KindOf));
            Assert.AreEqual(-1, DialogueTargets.CardForSeen(cards, "S", SignKind.Letter, KindOf));
            Assert.AreEqual(-1, DialogueTargets.CardForSeen(cards, "STUCK", SignKind.Letter, KindOf));
        }
    }
}
