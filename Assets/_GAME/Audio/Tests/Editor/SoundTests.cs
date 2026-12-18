using NUnit.Framework;

namespace SignQuest.Audio.Tests
{
    public sealed class SoundTests
    {
        [SetUp]
        public void Reset() => Sound.ResetStatics();

        [TearDown]
        public void After() => Sound.ResetStatics();

        [Test]
        public void Play_WhenNotPlaying_DoesNothing()
        {
            Assert.DoesNotThrow(() => Sound.Play(SoundKeys.GoblinDie));
            Assert.IsFalse(Sound.HasPlayer);
        }

        [Test]
        public void Play_UnknownOrNullKey_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => Sound.Play(null));
            Assert.DoesNotThrow(() => Sound.Play("nope"));
        }

        [Test]
        public void MusicCalls_UpdateStackEvenWithoutPlayer()
        {
            Sound.Music(SoundKeys.MusicExplore);
            Sound.PushMusic(SoundKeys.MusicCombat);
            Assert.AreEqual(SoundKeys.MusicCombat, Sound.Stack.Top);
            Sound.PopMusic(SoundKeys.MusicCombat);
            Assert.AreEqual(SoundKeys.MusicExplore, Sound.Stack.Top);
        }

        [Test]
        public void ResetStatics_ClearsPlayerAndMute()
        {
            Sound.Muted = true;
            Sound.Music(SoundKeys.MusicExplore);
            Sound.ResetStatics();
            Assert.IsFalse(Sound.Muted);
            Assert.IsNull(Sound.Stack.Top);
            Assert.IsFalse(Sound.HasPlayer);
        }

        [Test]
        public void SoundOut_ForwardsToSound()
        {
            ISoundOut o = SoundOut.Instance;
            o.Music(SoundKeys.MusicExplore);
            o.PushMusic(SoundKeys.MusicShrine);
            Assert.AreEqual(SoundKeys.MusicShrine, Sound.Stack.Top);
            o.PopMusic(SoundKeys.MusicShrine);
            Assert.AreEqual(SoundKeys.MusicExplore, Sound.Stack.Top);
            Assert.DoesNotThrow(() => o.Play(SoundKeys.UiClick));
        }
    }
}
