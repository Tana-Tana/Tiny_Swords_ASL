using System.Collections.Generic;
using NUnit.Framework;
using SignQuest.UI;

namespace SignQuest.Game.Tests
{
    public sealed class SignCatalogTests
    {
        internal static SignData Sign(string glyph, SignKind kind = SignKind.Word, bool enabled = true, bool model = true) =>
            new SignData
            {
                Glyph = glyph, Kind = kind, Meaning = glyph.ToLowerInvariant(), Handshape = "hình " + glyph,
                Location = "Trước ngực", Movement = "Giữ yên", EnabledInGame = enabled, ModelSupported = model,
            };

        private static SignCatalog Catalog(params SignData[] signs) => new SignCatalog(signs);

        [Test]
        public void Find_IgnoresCaseAndSpaces()
        {
            var catalog = Catalog(Sign("HELLO"));
            Assert.AreEqual("HELLO", catalog.Find(" hello ")?.Glyph);
            Assert.IsNull(catalog.Find("YES"));
            Assert.IsNull(catalog.Find(null));
        }

        [Test]
        public void IsUsable_FalseWhenDisabledOrNotInModel()
        {
            var catalog = Catalog(Sign("HELLO"), Sign("HUNGRY", enabled: false), Sign("ZEBRA", model: false));
            Assert.IsTrue(catalog.IsUsable("HELLO"));
            Assert.IsFalse(catalog.IsUsable("HUNGRY"));
            Assert.IsFalse(catalog.IsUsable("ZEBRA"));
            Assert.IsFalse(catalog.IsUsable("NOPE"));
        }

        [Test]
        public void Resolve_UsesFallbackWhenPrimaryUnusable()
        {
            var catalog = Catalog(Sign("YES"), Sign("HUNGRY", enabled: false), Sign("GOODBYE", enabled: false));
            Assert.AreEqual("YES", catalog.Resolve("HUNGRY", "YES"));
            Assert.AreEqual("YES", catalog.Resolve("yes", "HELLO"));
            Assert.IsNull(catalog.Resolve("HUNGRY", "GOODBYE"));
            Assert.IsNull(catalog.Resolve("HUNGRY", null));
        }

        [Test]
        public void Usable_FiltersByKind()
        {
            var catalog = Catalog(Sign("B", SignKind.Letter), Sign("HELLO"), Sign("C", SignKind.Letter, enabled: false));
            CollectionAssert.AreEqual(new[] { "B" }, Glyphs(catalog.Usable(SignKind.Letter)));
            CollectionAssert.AreEquivalent(new[] { "B", "HELLO" }, Glyphs(catalog.Usable()));
        }

        [Test]
        public void Hints_Level3_NamesFirstConfusable()
        {
            var c = Sign("C", SignKind.Letter);
            c.Confusables.Add(new Confusable { Glyph = "O", Note = "đầu các ngón chạm ngón cái, khép thành vòng tròn." });
            var hint = SignHints.For(c, 3);
            Assert.AreEqual(3, hint.Level);
            StringAssert.StartsWith("Đừng nhầm với O:", hint.Text);
        }

        [Test]
        public void Hints_Level1And2_FromHowToSign()
        {
            var b = Sign("B", SignKind.Letter);
            Assert.AreEqual("hình B", SignHints.For(b, 1).Text);
            Assert.AreEqual("hình B. Trước ngực; giữ yên.", SignHints.For(b, 2).Text);
            StringAssert.Contains("Ký chậm, rõ", SignHints.For(b, 3).Text); // no confusable
        }

        [Test]
        public void Hints_ClampLevel()
        {
            var b = Sign("B", SignKind.Letter);
            Assert.AreEqual(1, SignHints.For(b, 0).Level);
            Assert.AreEqual(3, SignHints.For(b, 7).Level);
        }

        [Test]
        public void Hints_OverrideWins()
        {
            var b = Sign("B", SignKind.Letter);
            b.Hints = new[] { "a", "b", "c" };
            Assert.AreEqual("b", SignHints.For(b, 2).Text);
            b.Hints = new[] { "a", "", "c" };
            Assert.AreEqual("hình B. Trước ngực; giữ yên.", SignHints.For(b, 2).Text); // empty entry falls back
        }

        [Test]
        public void ToLesson_CopiesHowToSignAndFirstConfusable()
        {
            var c = Sign("C", SignKind.Letter);
            c.Confusables.Add(new Confusable { Glyph = "O", Note = "tròn" });
            var lesson = c.ToLesson();
            Assert.AreEqual(SignKind.Letter, lesson.Kind);
            Assert.AreEqual("hình C", lesson.Handshape);
            Assert.AreEqual("O", lesson.ConfusableGlyph);
            Assert.AreEqual("+5 coin · +15 EXP", lesson.FirstReward);
        }

        private static List<string> Glyphs(IEnumerable<SignData> signs)
        {
            var list = new List<string>();
            foreach (var s in signs) list.Add(s.Glyph);
            return list;
        }
    }
}
