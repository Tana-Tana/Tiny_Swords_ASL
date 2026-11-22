using NUnit.Framework;

namespace SignQuest.Game.DemoTools.Tests
{
    public sealed class DemoQueueOverrideTests
    {
        private static DemoQueueOverride Override() => new DemoQueueOverride(new[]
        {
            new ForcedSign { SpotId = "defeat:goblin-1", Glyph = "B" },
            new ForcedSign { SpotId = "defeat:goblin-2", Glyph = "" },
        });

        [Test]
        public void SameSpot_SameGlyphEveryTime()
        {
            var o = Override();
            Assert.IsTrue(o.TryNext(PickContext.Encounter, "defeat:goblin-1", out var first));
            Assert.IsTrue(o.TryNext(PickContext.Encounter, "defeat:goblin-1", out var second));
            Assert.AreEqual("B", first);
            Assert.AreEqual("B", second);
        }

        [Test]
        public void OtherSpot_NoForce()
        {
            Assert.IsFalse(Override().TryNext(PickContext.Encounter, "defeat:goblin-3", out _));
            Assert.IsFalse(Override().TryNext(PickContext.Chest, null, out _));
        }

        [Test]
        public void SpotIdIgnoresCase()
        {
            Assert.IsTrue(Override().TryNext(PickContext.Encounter, "DEFEAT:Goblin-1", out var glyph));
            Assert.AreEqual("B", glyph);
        }

        [Test]
        public void EmptyGlyph_NoForce()
        {
            Assert.IsFalse(Override().TryNext(PickContext.Encounter, "defeat:goblin-2", out _));
        }
    }
}
