using NUnit.Framework;

namespace SignQuest.Game.Tests
{
    public sealed class RestartGateTests
    {
        [Test]
        public void SecondRestartBeforeTheSceneStarts_IsRefused()
        {
            var gate = new RestartGate();
            Assert.IsTrue(gate.TryBegin(worldLoaded: true));
            Assert.IsFalse(gate.TryBegin(worldLoaded: true));
        }

        [Test]
        public void RestartWhileTheMapStillLoads_IsRefused()
        {
            Assert.IsFalse(new RestartGate().TryBegin(worldLoaded: false));
        }

        [Test]
        public void AfterTheNewSceneStarted_RestartIsAllowedAgain()
        {
            var gate = new RestartGate();
            gate.TryBegin(worldLoaded: true);
            gate.Started();
            Assert.IsTrue(gate.TryBegin(worldLoaded: true));
        }
    }
}
