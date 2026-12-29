using System.Collections.Generic;
using NUnit.Framework;

namespace AslRecognition.Tests
{
    public class AslWordSignFilterTests
    {
        private const string None = "NONE";

        private static AslWordSegment Seg(int id, bool partial, string label, float p) =>
            new AslWordSegment(new[] { 0f }, new[] { new AslWordCandidate(label, p) }, 20, partial, id);

        private static List<string> Feed(AslWordSignFilter f, params AslWordSegment[] segments)
        {
            var logged = new List<string>();
            foreach (var s in segments)
                if (f.Push(s, None, out var label, out _)) logged.Add(label);
            return logged;
        }

        private static AslWordSignFilter Filter() => new AslWordSignFilter(0.5f, 0.9f);

        [Test]
        public void Final_LogsBestLabelAboveMinimum()
        {
            CollectionAssert.AreEqual(new[] { "HELLO" }, Feed(Filter(), Seg(1, false, "HELLO", 0.6f)));
        }

        [Test]
        public void Final_IgnoresNoneAndLowConfidence()
        {
            CollectionAssert.IsEmpty(Feed(Filter(), Seg(1, false, None, 0.99f), Seg(2, false, "HELLO", 0.4f)));
        }

        [Test]
        public void Early_NeedsTwoAgreeingConfidentPartials()
        {
            var f = Filter();
            CollectionAssert.IsEmpty(Feed(f, Seg(1, true, "NO", 0.95f)));
            CollectionAssert.AreEqual(new[] { "NO" }, Feed(f, Seg(1, true, "NO", 0.92f)));
        }

        [Test]
        public void Early_LogsOncePerSegment_FinalSkipped()
        {
            CollectionAssert.AreEqual(new[] { "NO" }, Feed(Filter(),
                Seg(1, true, "NO", 0.95f), Seg(1, true, "NO", 0.95f), Seg(1, true, "NO", 0.95f),
                Seg(1, false, "NO", 0.99f)));
        }

        [Test]
        public void Early_DisagreeingOrWeakPartialsDoNotLog_FinalStillDoes()
        {
            CollectionAssert.AreEqual(new[] { "YES" }, Feed(Filter(),
                Seg(1, true, "NO", 0.95f), Seg(1, true, "YES", 0.95f), Seg(1, true, "YES", 0.85f),
                Seg(1, false, "YES", 0.7f)));
        }

        [Test]
        public void Early_PartialsOfDifferentSegmentsDoNotCombine()
        {
            CollectionAssert.IsEmpty(Feed(Filter(), Seg(1, true, "NO", 0.95f), Seg(2, true, "NO", 0.95f)));
        }

        [Test]
        public void Early_NonePartialsNeverLog()
        {
            CollectionAssert.IsEmpty(Feed(Filter(), Seg(1, true, None, 0.99f), Seg(1, true, None, 0.99f)));
        }

        [Test]
        public void Reset_ForgetsLoggedSegment()
        {
            var f = Filter();
            Feed(f, Seg(1, false, "HELLO", 0.9f));
            f.Reset();
            CollectionAssert.AreEqual(new[] { "HELLO" }, Feed(f, Seg(1, false, "HELLO", 0.9f)));
        }
    }
}
