using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SignQuest.UI.Tests
{
    public sealed class SignBookModelTests
    {
        private static SignBookEntry Sign(SignKind kind, string glyph, string meaning, int accuracy, int order,
            string why = null, SignMedal medal = SignMedal.Bronze) => new SignBookEntry
        {
            Kind = kind, Glyph = glyph, Meaning = meaning, Accuracy = accuracy, LearnedOrder = order, ReviewTag = why,
            Medal = medal,
        };

        private static SignBookEntry Locked(SignKind kind, string glyph) => new SignBookEntry
        {
            Kind = kind, Glyph = glyph, Learned = false, Medal = SignMedal.None, SeenAt = "D1",
        };

        private static SignBookModel Book() => new SignBookModel
        {
            Entries = new List<SignBookEntry>
            {
                Sign(SignKind.Word, "HELLO", "xin chào", 92, 5, medal: SignMedal.Gold),
                Sign(SignKind.Word, "HUNGRY", "đói", 60, 4, "HAY SAI"),
                Locked(SignKind.Word, "GOBLIN"),
                Sign(SignKind.Word, "MILK", "sữa", -1, 6, medal: SignMedal.New),
                Sign(SignKind.Letter, "T", "chữ cái", 58, 1, "NHẦM S"),
                Sign(SignKind.Letter, "A", "chữ cái", 90, 2, medal: SignMedal.Silver),
                Locked(SignKind.Letter, "D"),
            },
        };

        private static string[] Glyphs(SignBookModel book) => book.Visible().Select(e => e.Glyph).ToArray();

        [Test]
        public void TabCountsShowLearnedOverTotalAndReviewCount()
        {
            var book = Book();
            Assert.AreEqual("2 / 26", book.TabCount(SignBookTab.Letters));
            Assert.AreEqual("3 / 100", book.TabCount(SignBookTab.Words));
            Assert.AreEqual("2", book.TabCount(SignBookTab.Review));
        }

        [Test]
        public void WordsTabShowsLastLearnedFirstAndUnlearnedLast()
        {
            var book = Book();
            book.SelectTab(SignBookTab.Words);
            Assert.AreEqual(SignBookSort.Recent, book.Sort);
            CollectionAssert.AreEqual(new[] { "MILK", "HELLO", "HUNGRY", "GOBLIN" }, Glyphs(book));
        }

        [Test]
        public void LettersTabIsAlphabetical()
        {
            var book = Book();
            book.SelectTab(SignBookTab.Letters);
            CollectionAssert.AreEqual(new[] { "A", "T", "D" }, Glyphs(book));
        }

        [Test]
        public void ReviewTabListsWeakestFirst()
        {
            var book = Book();
            book.SelectTab(SignBookTab.Review);
            CollectionAssert.AreEqual(new[] { "T", "HUNGRY" }, Glyphs(book));
        }

        [Test]
        public void WeakestSortPutsSignsWithoutAccuracyAfterTheOthers()
        {
            var book = Book();
            book.SelectTab(SignBookTab.Words);
            book.Sort = SignBookSort.Weakest;
            CollectionAssert.AreEqual(new[] { "HUNGRY", "HELLO", "MILK", "GOBLIN" }, Glyphs(book));
        }

        [Test]
        public void SearchIgnoresAccentsAndCoversBothKinds()
        {
            var book = Book();
            book.SelectTab(SignBookTab.Letters);
            book.Query = "doi";
            CollectionAssert.AreEqual(new[] { "HUNGRY" }, Glyphs(book));
            book.Query = "chữ";
            CollectionAssert.AreEquivalent(new[] { "T", "A" }, Glyphs(book));
            book.Query = "hel";
            CollectionAssert.AreEqual(new[] { "HELLO" }, Glyphs(book));
            Assert.AreEqual("Tìm “hel”", book.Title);
        }

        [Test]
        public void SearchDoesNotRevealUnlearnedSigns()
        {
            var book = Book();
            book.Query = "gob";
            Assert.IsEmpty(book.Visible());
        }

        [Test]
        public void NormalizeDropsVietnameseAccents() =>
            Assert.AreEqual("doi bung, qua tao", SignBookModel.Normalize("Đói bụng, Quả Táo"));

        [Test]
        public void SortCyclesThroughTheThreeOrders()
        {
            Assert.AreEqual(SignBookSort.Recent, SignBookModel.NextSort(SignBookSort.Alphabet));
            Assert.AreEqual(SignBookSort.Weakest, SignBookModel.NextSort(SignBookSort.Recent));
            Assert.AreEqual(SignBookSort.Alphabet, SignBookModel.NextSort(SignBookSort.Weakest));
        }

        [Test]
        public void MedalCountsOnlyLearnedSigns()
        {
            var book = Book();
            Assert.AreEqual(2, book.MedalCount(SignMedal.Bronze));
            Assert.AreEqual(1, book.MedalCount(SignMedal.Gold));
            Assert.AreEqual(0, book.MedalCount(SignMedal.Diamond));
        }

        [TestCase("T", 0)]
        [TestCase("HELLO", 1)]
        [TestCase("MOTHER", 1)]
        [TestCase("THANK-YOU", 2)]
        public void GlyphSizeStepsByLength(string glyph, int index) =>
            Assert.AreEqual(index, SignBookModel.GlyphSizeIndex(glyph));

        [Test]
        public void AccuracyLabelHasPercentOrDash()
        {
            Assert.AreEqual("92%", SignBookModel.AccuracyLabel(92));
            Assert.AreEqual("—", SignBookModel.AccuracyLabel(-1));
        }

        [Test]
        public void MedalLabels()
        {
            Assert.AreEqual("ĐỒNG", SignMedals.Label(SignMedal.Bronze));
            Assert.AreEqual("MỚI", SignMedals.Label(SignMedal.New));
            Assert.AreEqual("CHƯA HỌC", SignMedals.Label(SignMedal.None));
        }
    }

    public sealed class ViewPoolTests
    {
        private GameObject _container;

        [SetUp]
        public void SetUp() => _container = new GameObject("Container");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_container);

        [Test]
        public void GrowsOnceAndOnlyHidesExtraItems()
        {
            var template = new GameObject("Card").transform;
            template.SetParent(_container.transform);
            int created = 0;
            var pool = new ViewPool<Transform>(new[] { template }, _ => created++);

            pool.Show(5, (item, i) => { });
            Assert.AreEqual(5, pool.Count);
            Assert.AreEqual(5, created);

            pool.Show(2, (item, i) => { });
            Assert.AreEqual(5, _container.transform.childCount, "nothing destroyed");
            Assert.IsTrue(pool[1].gameObject.activeSelf);
            Assert.IsFalse(pool[2].gameObject.activeSelf);

            var rendered = new List<int>();
            pool.Show(4, (item, i) => rendered.Add(i));
            Assert.AreEqual(5, pool.Count, "no new instance when switching back");
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, rendered);
            Assert.IsTrue(pool[3].gameObject.activeSelf);
        }
    }
}
