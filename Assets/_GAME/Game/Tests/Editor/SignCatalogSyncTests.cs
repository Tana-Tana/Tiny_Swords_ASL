using System.Collections.Generic;
using NUnit.Framework;
using SignQuest.Game.Editor;
using SignQuest.UI;

namespace SignQuest.Game.Tests
{
    public sealed class SignCatalogSyncTests
    {
        private const string Alphabet =
            "[\n\"A\",\n\"B\",\n\"C\",\n\"D\",\n\"E\",\n\"F\",\n\"G\",\n\"H\",\n\"I\",\n\"J\",\n\"K\",\n\"L\",\n\"M\",\n\"N\",\n" +
            "\"O\",\n\"P\",\n\"Q\",\n\"R\",\n\"S\",\n\"T\",\n\"U\",\n\"V\",\n\"W\",\n\"X\",\n\"Y\",\n\"Z\",\n\"del\",\n\"nothing\",\n\"space\"\n]";

        [Test]
        public void ParseWords_DropsNoneKeepsOrderIgnoresTierDict()
        {
            const string json = "{\"labels\": [\"HELLO\", \"THANK-YOU\", \"NONE\"], \"tier\": {\"HELLO\": \"story\", \"ZZZ\": \"x\"}, \"version\": 3}";
            CollectionAssert.AreEqual(new[] { "HELLO", "THANK-YOU" }, SignLabels.ParseWords(json));
        }

        [Test]
        public void ParseWords_MissingLabels_Empty()
        {
            CollectionAssert.IsEmpty(SignLabels.ParseWords("{\"tier\": {}}"));
            CollectionAssert.IsEmpty(SignLabels.ParseWords(""));
        }

        [Test]
        public void ParseLetters_Gives26Letters()
        {
            var letters = SignLabels.ParseLetters(Alphabet);
            Assert.AreEqual(26, letters.Count);
            Assert.AreEqual("A", letters[0]);
            Assert.AreEqual("Z", letters[25]);
        }

        [Test]
        public void Plan_NewLabelIsCreated()
        {
            var plan = SignCatalogSync.Plan(new List<SignData>(), new[] { "HELLO" }, new HashSet<string> { "HELLO" });
            CollectionAssert.AreEqual(new[] { "HELLO" }, plan.Create);
            CollectionAssert.AreEqual(new[] { "HELLO" }, plan.MarkSupported);
        }

        [Test]
        public void Plan_DroppedLabelIsMarkedUnsupported()
        {
            var existing = new List<SignData> { SignCatalogTests.Sign("ZEBRA") };
            var plan = SignCatalogSync.Plan(existing, new[] { "HELLO" }, new HashSet<string>());
            CollectionAssert.AreEqual(new[] { "ZEBRA" }, plan.MarkUnsupported);
            CollectionAssert.IsEmpty(plan.Create.FindAll(g => g == "ZEBRA"));
        }

        [Test]
        public void Plan_ReportsMissingVideoAndText()
        {
            var bare = new SignData { Glyph = "WATER", Kind = SignKind.Word };
            var plan = SignCatalogSync.Plan(new List<SignData> { bare, SignCatalogTests.Sign("HELLO") },
                new[] { "WATER", "HELLO" }, new HashSet<string> { "WATER" });
            CollectionAssert.AreEqual(new[] { "HELLO" }, plan.MissingVideo);
            CollectionAssert.AreEqual(new[] { "WATER" }, plan.MissingText);
        }

        [Test]
        public void Seed_HasCoreSetWithText()
        {
            string[] core = { "HELLO", "YES", "NO", "OPEN", "THANK-YOU", "STUCK", "A", "B", "C", "E", "F", "H", "I", "L", "N", "O", "P", "T" };
            foreach (var glyph in core)
            {
                Assert.IsTrue(SignSeed.All.TryGetValue(glyph, out var seed), glyph);
                Assert.AreEqual(SignTier.Core, seed.Tier, glyph);
                Assert.IsFalse(string.IsNullOrEmpty(seed.Meaning), glyph);
                Assert.IsFalse(string.IsNullOrEmpty(seed.Handshape), glyph);
            }
            Assert.AreEqual("C", SignSeed.All["O"].Confusables[0].Glyph);
        }

        [Test]
        public void Plan_NoModelLabels_Throws()
        {
            Assert.Throws<System.IO.InvalidDataException>(() =>
                SignCatalogSync.Plan(new List<SignData> { SignCatalogTests.Sign("HELLO") }, new string[0], new HashSet<string>()));
        }
    }
}
