using AslRecognition;
using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class SignChoiceMatcherTests
    {
        private static AslWordVerification V(bool accepted, float p, bool top = true) =>
            new AslWordVerification(accepted, top, p, 0f);

        [Test]
        public void PickFinal_NoneAccepted_MinusOne()
        {
            Assert.AreEqual(-1, SignChoiceMatcher.PickFinal(new[] { V(false, 0.4f), V(false, 0.2f) }, 0.2f));
        }

        [Test]
        public void PickFinal_OneAccepted_ReturnsIt()
        {
            Assert.AreEqual(1, SignChoiceMatcher.PickFinal(new[] { V(false, 0.9f), V(true, 0.6f) }, 0.2f));
        }

        [Test]
        public void PickFinal_TwoAccepted_MarginDecides()
        {
            Assert.AreEqual(0, SignChoiceMatcher.PickFinal(new[] { V(true, 0.9f), V(true, 0.6f) }, 0.2f));
            Assert.AreEqual(2, SignChoiceMatcher.PickFinal(new[] { V(true, 0.6f), V(false, 0.99f), V(true, 0.9f) }, 0.2f));
            Assert.AreEqual(SignChoiceMatcher.Ambiguous,
                SignChoiceMatcher.PickFinal(new[] { V(true, 0.7f), V(true, 0.6f) }, 0.2f));
        }

        [Test]
        public void PickEarly_FirstAccepted()
        {
            Assert.AreEqual(-1, SignChoiceMatcher.PickEarly(new[] { V(false, 0.7f), V(false, 0.1f) }));
            Assert.AreEqual(1, SignChoiceMatcher.PickEarly(new[] { V(false, 0.1f), V(true, 0.9f) }));
        }

        [Test]
        public void Leading_IsTheTargetOnTop()
        {
            Assert.AreEqual(1, SignChoiceMatcher.Leading(new[] { V(false, 0.1f, top: false), V(false, 0.7f, top: true) }));
            Assert.AreEqual(-1, SignChoiceMatcher.Leading(new[] { V(false, 0.1f, top: false), V(false, 0.2f, top: false) }));
        }
    }
}
