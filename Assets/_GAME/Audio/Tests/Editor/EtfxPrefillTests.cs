using System.IO;
using NUnit.Framework;
using SignQuest.Audio.Editor;

namespace SignQuest.Audio.Tests
{
    public sealed class EtfxPrefillTests
    {
        [Test]
        public void Map_Has20Entries() => Assert.AreEqual(20, EtfxPrefill.Map.Count);

        [Test]
        public void Map_KeysAreKnownSfx()
        {
            foreach (var k in EtfxPrefill.Map.Keys)
            {
                var info = SoundKeys.Find(k);
                Assert.NotNull(info, k);
                Assert.AreEqual(SoundKind.Sfx, info.Kind, k);
            }
        }

        [Test]
        public void Map_FilesExistOnDisk()
        {
            // Unity and the outside-Unity runner both run from the project root.
            foreach (var f in EtfxPrefill.Map.Values)
                Assert.IsTrue(File.Exists(EtfxPrefill.PathOf(f)), f);
        }
    }
}
