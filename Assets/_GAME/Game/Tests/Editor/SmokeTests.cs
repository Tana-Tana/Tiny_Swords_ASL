using NUnit.Framework;

namespace SignQuest.Game.Tests
{
    public sealed class SmokeTests
    {
        [Test]
        public void Assembly_Loads() => Assert.AreEqual("SignQuest.Game", typeof(SignQuest.Game.GameAssembly).Assembly.GetName().Name);
    }
}
