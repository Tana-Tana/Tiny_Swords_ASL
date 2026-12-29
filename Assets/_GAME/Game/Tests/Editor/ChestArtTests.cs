using NUnit.Framework;

namespace SignQuest.Game.Tests
{
    public sealed class ChestArtTests
    {
        [Test]
        public void Index_RowIsFrame_ColumnIsStyle()
        {
            Assert.AreEqual(0, ChestArt.Index(0, 0));
            Assert.AreEqual(2, ChestArt.Index(2, 0));
            Assert.AreEqual(27, ChestArt.Index(0, 3));
            Assert.AreEqual(35, ChestArt.Index(8, 3));
        }

        [Test]
        public void DefaultStyle_ByLock()
        {
            Assert.AreEqual(0, ChestArt.DefaultStyle(ChestLock.Fixed));
            Assert.AreEqual(1, ChestArt.DefaultStyle(ChestLock.Letter));
            Assert.AreEqual(2, ChestArt.DefaultStyle(ChestLock.Review));
        }

        [Test]
        public void Frame_OpenedIsLast()
        {
            Assert.AreEqual(0, ChestArt.Frame(false));
            Assert.AreEqual(3, ChestArt.Frame(true));
        }
    }
}
