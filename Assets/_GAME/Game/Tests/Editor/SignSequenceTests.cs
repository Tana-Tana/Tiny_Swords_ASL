using NUnit.Framework;

namespace SignQuest.Game.Tests
{
    public sealed class SignSequenceTests
    {
        private static SignCatalog Catalog() => new SignCatalog(new[]
        {
            SignCatalogTests.Sign("OPEN"), SignCatalogTests.Sign("POLICE"), SignCatalogTests.Sign("PLEASE", enabled: false),
            SignCatalogTests.Sign("F", UI.SignKind.Letter), SignCatalogTests.Sign("HOT", model: false),
        });

        [Test]
        public void Sequence_AllUsable_ReturnsSigns()
        {
            var seq = new SignSequence { Signs = new[] { "F", "OPEN" }, Fallback = new[] { "OPEN" } };
            CollectionAssert.AreEqual(new[] { "F", "OPEN" }, seq.Resolve(Catalog()));
        }

        [Test]
        public void Sequence_OneUnusable_UsesFallback()
        {
            var seq = new SignSequence { Signs = new[] { "POLICE", "PLEASE" }, Fallback = new[] { "OPEN" } };
            CollectionAssert.AreEqual(new[] { "OPEN" }, seq.Resolve(Catalog()));
        }

        [Test]
        public void Sequence_NothingUsable_Empty()
        {
            var seq = new SignSequence { Signs = new[] { "HOT" }, Fallback = new[] { "PLEASE" } };
            CollectionAssert.IsEmpty(seq.Resolve(Catalog()));
            CollectionAssert.IsEmpty(new SignSequence().Resolve(Catalog()));
        }
    }
}
