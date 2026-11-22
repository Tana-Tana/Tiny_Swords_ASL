using System.Collections.Generic;
using NUnit.Framework;
using SignQuest.UI;

namespace SignQuest.Game.Tests
{
    public sealed class DialogueRunnerTests
    {
        private static SignCatalog Catalog() => new SignCatalog(new[]
        {
            SignCatalogTests.Sign("HELLO"), SignCatalogTests.Sign("YES"), SignCatalogTests.Sign("NO"),
            SignCatalogTests.Sign("HUNGRY", enabled: false), SignCatalogTests.Sign("WE", enabled: false),
        });

        private static DialogueChoice Choice(string sign, string meaning, int next = -1, string fallback = null) =>
            new DialogueChoice { Sign = sign, FallbackSign = fallback, Meaning = meaning, NextLine = next };

        private static DialogueData BaVu() => new DialogueData
        {
            NpcName = "Bà Vú", IntroChapter = "CHƯƠNG 0", IntroDescription = "Người nuôi Pim từ nhỏ.",
            IntroLocation = "Nhà Bà Vú", QuestLabel = "M01 · Buổi sáng ở làng",
            Lines = new List<DialogueLine>
            {
                new DialogueLine { Text = "“Chào bà một tiếng nào.”", Choices = new List<DialogueChoice> { Choice("HELLO", "“Cháu chào bà ạ”", 1) } },
                new DialogueLine
                {
                    Text = "“Cháu có đói không?”",
                    Choices = new List<DialogueChoice>
                    {
                        Choice("HUNGRY", "“Có ạ, cháu đói”", fallback: "YES"),
                        Choice("WE", "“Chúng ta”"),            // off, no fallback: dropped
                        Choice("NO", "“Cháu không đói”"),
                    },
                },
            },
        };

        [Test]
        public void Model_FirstLine_HasIntroStepAndLearnedFlag()
        {
            var book = new InMemorySignBook("HELLO");
            var m = new DialogueRunner(BaVu(), Catalog(), book, firstMeet: true).BuildModel();
            Assert.AreEqual("Bà Vú", m.NpcName);
            Assert.AreEqual("M01 · Buổi sáng ở làng", m.Quest);
            Assert.AreEqual("1 / 2", m.Step);
            Assert.AreEqual("“Chào bà một tiếng nào.”", m.Line);
            Assert.IsNotNull(m.FirstMeet);
            Assert.AreEqual("HELLO · YES · NO", m.FirstMeet.Teaches);
            Assert.AreEqual("HELLO", m.Choices[0].Glyph);
            Assert.IsTrue(m.Choices[0].Learned);
        }

        [Test]
        public void FirstMeet_OnlyOnFirstLine()
        {
            var runner = new DialogueRunner(BaVu(), Catalog(), new InMemorySignBook(), firstMeet: true);
            Assert.IsTrue(runner.Advance(runner.ChoiceAt(0)));
            Assert.IsNull(runner.BuildModel().FirstMeet);
            Assert.IsNull(new DialogueRunner(BaVu(), Catalog(), new InMemorySignBook(), firstMeet: false).BuildModel().FirstMeet);
        }

        [Test]
        public void FirstMeet_SkippedWhenNpcHasNoIntro()
        {
            var data = BaVu();
            data.IntroDescription = "";
            Assert.IsNull(new DialogueRunner(data, Catalog(), new InMemorySignBook(), firstMeet: true).BuildModel().FirstMeet);
        }

        [Test]
        public void Model_UsesFallbackGlyph_DropsUnusableChoiceWithoutFallback()
        {
            var runner = new DialogueRunner(BaVu(), Catalog(), new InMemorySignBook(), firstMeet: false);
            runner.Advance(runner.ChoiceAt(0));
            var m = runner.BuildModel();
            Assert.AreEqual(2, m.Choices.Count);
            Assert.AreEqual("YES", m.Choices[0].Glyph);
            Assert.AreEqual("“Có ạ, cháu đói”", m.Choices[0].Meaning);
            Assert.AreEqual("NO", m.Choices[1].Glyph);
            Assert.IsFalse(m.Choices[1].Learned);
        }

        [Test]
        public void ChoiceAt_MapsAfterDrop()
        {
            var runner = new DialogueRunner(BaVu(), Catalog(), new InMemorySignBook(), firstMeet: false);
            runner.Advance(runner.ChoiceAt(0));
            runner.BuildModel();
            Assert.AreEqual("NO", runner.ChoiceAt(1).Sign);
            Assert.AreEqual("YES", runner.ResolvedSign(runner.ChoiceAt(0)));
            Assert.IsNull(runner.ChoiceAt(2));
        }

        [Test]
        public void Advance_EndsOnMinusOne()
        {
            var runner = new DialogueRunner(BaVu(), Catalog(), new InMemorySignBook(), firstMeet: false);
            Assert.IsTrue(runner.Advance(runner.ChoiceAt(0)));
            Assert.AreEqual(1, runner.LineIndex);
            Assert.IsFalse(runner.Advance(runner.ChoiceAt(1)));
        }

        [Test]
        public void LineWithNoUsableCard_IsSkippedAlongItsFirstCard()
        {
            var data = BaVu();
            data.Lines[0].Choices[0].Sign = "WE"; // off, no fallback: line 0 has no card left
            var runner = new DialogueRunner(data, Catalog(), new InMemorySignBook(), firstMeet: false);
            runner.BuildModel();
            Assert.IsTrue(runner.SkipUnanswerable());
            Assert.AreEqual(1, runner.LineIndex);
            Assert.IsFalse(runner.SkipUnanswerable()); // line 1 has cards: nothing to skip
            Assert.AreEqual(1, runner.LineIndex);
        }

        [Test]
        public void LastLineWithNoUsableCard_Ends()
        {
            var data = BaVu();
            data.Lines[0].Choices[0].Sign = "WE";
            data.Lines[0].Choices[0].NextLine = -1;
            var runner = new DialogueRunner(data, Catalog(), new InMemorySignBook(), firstMeet: false);
            runner.BuildModel();
            Assert.IsFalse(runner.SkipUnanswerable());
            Assert.IsTrue(runner.Ended);
        }

        [Test]
        public void SingleLine_HasNoStepLabel()
        {
            var data = new DialogueData
            {
                NpcName = "Bà Vú",
                Lines = new List<DialogueLine> { new DialogueLine { Text = "“Đi cẩn thận nhé!”", Choices = new List<DialogueChoice> { Choice("HELLO", "“Vâng”") } } },
            };
            Assert.AreEqual("", new DialogueRunner(data, Catalog(), new InMemorySignBook(), false).BuildModel().Step);
        }

        [Test]
        public void HintFor_HintCard_GivesLevel3OfAnswer()
        {
            var a = SignCatalogTests.Sign("A", SignKind.Letter);
            a.Confusables.Add(new Confusable { Glyph = "T", Note = "T kẹp ngón cái giữa ngón trỏ và ngón giữa." });
            var catalog = new SignCatalog(new[] { a, SignCatalogTests.Sign("T", SignKind.Letter), SignCatalogTests.Sign("STUCK") });
            var runner = new DialogueRunner(BaVu(), catalog, new PlayerProgress(catalog), false);
            var hint = runner.HintFor(new DialogueChoice { Sign = "STUCK", HintSign = "A", HintLevel = 3 });
            Assert.AreEqual(3, hint.Level);
            StringAssert.StartsWith("Đừng nhầm với T:", hint.Text);
        }

        [Test]
        public void HintFor_NormalCard_Null()
        {
            var runner = new DialogueRunner(BaVu(), Catalog(), new PlayerProgress(Catalog()), false);
            Assert.IsNull(runner.HintFor(Choice("HELLO", "“Chào”")));
        }
    }
}
