using System.Linq;
using NUnit.Framework;
using SignQuest.UI;

namespace SignQuest.Game.Tests
{
    public sealed class AcademyFlowTests
    {
        private static readonly string[] Set = { "B", "C", "L", "I" };

        private static SignCatalog Catalog(bool lEnabled = true) => new SignCatalog(new[]
        {
            SignCatalogTests.Sign("B", SignKind.Letter), SignCatalogTests.Sign("C", SignKind.Letter),
            SignCatalogTests.Sign("L", SignKind.Letter, enabled: lEnabled), SignCatalogTests.Sign("I", SignKind.Letter),
        });

        private static AcademyModel Build(SignCatalog c, PlayerProgress p) =>
            AcademyFlow.BuildModel(Set, c, p, new SignQueue(p, c), "HỌC VIỆN", "Pháp sư Lam");

        [Test]
        public void BuildModel_SplitsNewAndReview()
        {
            var c = Catalog();
            var p = new PlayerProgress(c);
            p.Add("B");
            var m = Build(c, p);
            CollectionAssert.AreEqual(new[] { "C", "L", "I" }, m.New.Select(e => e.Glyph));
            CollectionAssert.AreEqual(new[] { "B" }, m.Review.Select(e => e.Glyph));
            Assert.AreEqual("C", m.NextGlyph);
            Assert.AreEqual("HỌC TIẾP", m.New[0].ReviewTag);
            Assert.AreEqual("", m.New[1].ReviewTag);
            Assert.IsTrue(m.Review[0].Learned);
            Assert.AreEqual("HỌC VIỆN", m.Title);
            Assert.AreEqual("Pháp sư Lam", m.Teacher);
        }

        [Test]
        public void BuildModel_LearnedElsewhere_InReview()
        {
            var c = Catalog();
            var p = new PlayerProgress(c);
            p.Add("L"); // taught by a goblin before the academy
            var m = Build(c, p);
            CollectionAssert.AreEqual(new[] { "B", "C", "I" }, m.New.Select(e => e.Glyph));
            CollectionAssert.AreEqual(new[] { "L" }, m.Review.Select(e => e.Glyph));
            Assert.AreEqual("B", m.NextGlyph);
        }

        [Test]
        public void BuildModel_SkipsUnusable()
        {
            var c = Catalog(lEnabled: false);
            var m = Build(c, new PlayerProgress(c));
            CollectionAssert.AreEqual(new[] { "B", "C", "I" }, m.New.Select(e => e.Glyph));
        }

        [Test]
        public void IsComplete_AllUsableLearned()
        {
            var c = Catalog();
            var p = new PlayerProgress(c);
            foreach (var g in new[] { "B", "C", "L" }) p.Add(g);
            Assert.IsFalse(AcademyFlow.IsComplete(Set, c, p));
            p.Add("I");
            Assert.IsTrue(AcademyFlow.IsComplete(Set, c, p));
        }

        [Test]
        public void IsComplete_IgnoresUnusable()
        {
            var c = Catalog(lEnabled: false);
            var p = new PlayerProgress(c);
            foreach (var g in new[] { "B", "C", "I" }) p.Add(g);
            Assert.IsTrue(AcademyFlow.IsComplete(Set, c, p));
        }
    }
}
