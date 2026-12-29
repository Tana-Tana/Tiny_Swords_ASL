using NUnit.Framework;

namespace SignQuest.Game.Tests
{
    public sealed class RegionWarningsTests
    {
        [Test]
        public void LevelWarning_OncePerRegionPerSession()
        {
            var w = new RegionWarnings();
            Assert.IsTrue(w.ShouldWarn("ham-d1"));
            Assert.IsFalse(w.ShouldWarn("ham-d1"));
            Assert.IsTrue(w.ShouldWarn("bia-lang"));
        }
    }
}
