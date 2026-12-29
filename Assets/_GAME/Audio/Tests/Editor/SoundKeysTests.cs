using System.Linq;
using NUnit.Framework;

namespace SignQuest.Audio.Tests
{
    public sealed class SoundKeysTests
    {
        [Test]
        public void All_Has60UniqueKeys()
        {
            Assert.AreEqual(60, SoundKeys.All.Count);
            Assert.AreEqual(60, SoundKeys.All.Select(k => k.Key).Distinct().Count());
        }

        [Test]
        public void EveryKey_HasGroupAndDescription()
        {
            foreach (var k in SoundKeys.All)
            {
                Assert.IsNotEmpty(k.Group, k.Key);
                Assert.IsNotEmpty(k.Description, k.Key);
            }
        }

        [Test]
        public void MusicKeys_AreMusicKind()
        {
            Assert.That(SoundKeys.All.Where(k => k.Key.StartsWith("music.")),
                Has.All.Matches<SoundKeyInfo>(k => k.Kind == SoundKind.Music));
            Assert.AreEqual(5, SoundKeys.All.Count(k => k.Kind == SoundKind.Music));
        }

        [Test]
        public void SkillHelpers_MatchListedKeys()
        {
            foreach (var id in SoundKeys.SkillIds)
            {
                Assert.NotNull(SoundKeys.Find(SoundKeys.SkillCast(id)), id);
                Assert.NotNull(SoundKeys.Find(SoundKeys.SkillImpact(id)), id);
            }
        }

        [Test]
        public void Priority_Count() => Assert.AreEqual(24, SoundKeys.All.Count(k => k.Priority));

        [Test]
        public void Find_Unknown_ReturnsNull() => Assert.IsNull(SoundKeys.Find("nope"));

        [Test]
        public void Consts_MatchCatalog()
        {
            Assert.AreEqual("goblin.die", SoundKeys.GoblinDie);
            Assert.NotNull(SoundKeys.Find(SoundKeys.UiDialogue));
            Assert.AreEqual("Giao diện", SoundKeys.Find(SoundKeys.UiClick).Group);
        }
    }
}
