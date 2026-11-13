using NUnit.Framework;
using SignQuest.UI;

namespace SignQuest.Game.Tests
{
    public sealed class GameContextTests
    {
        [Test]
        public void ForcedWrong_UsesFirstConfusable()
        {
            var c = SignCatalogTests.Sign("C", SignKind.Letter);
            c.Confusables.Add(new Confusable { Glyph = "O", Note = "tròn" });
            var ctx = new GameContext { Catalog = new SignCatalog(new[] { c }) };
            Assert.AreEqual("O", ctx.ForcedAttempt("C", false).Seen);
        }

        [Test]
        public void ForcedWrong_NoConfusable_SeenIsUnsure_SoNoFakeConfusion()
        {
            var ctx = new GameContext { Catalog = new SignCatalog(new[] { SignCatalogTests.Sign("B", SignKind.Letter) }) };
            var a = ctx.ForcedAttempt("B", false);
            Assert.AreEqual("?", a.Seen);
            var p = new PlayerProgress(ctx.Catalog);
            p.Record("B", a);
            Assert.AreEqual(0, p.Get("B").Confusions.Count);
        }
    }
}
