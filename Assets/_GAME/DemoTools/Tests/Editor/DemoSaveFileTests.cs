using NUnit.Framework;

namespace SignQuest.Game.DemoTools.Tests
{
    public sealed class DemoSaveFileTests
    {
        [Test]
        public void Configured_IsKept()
        {
            Assert.AreEqual("rehearsal.json", DemoSaveFile.Resolve("rehearsal.json", out bool replaced));
            Assert.IsFalse(replaced);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        [TestCase("save.json")]
        [TestCase("SAVE.JSON")]
        public void BlankOrTheRealSave_UsesTheDemoFile(string configured)
        {
            // Preset state must never be written over the player's real save.
            Assert.AreEqual(DemoSaveFile.Default, DemoSaveFile.Resolve(configured, out bool replaced));
            Assert.AreNotEqual(Game.DefaultSaveFile, DemoSaveFile.Default);
            Assert.IsTrue(replaced);
        }
    }
}
