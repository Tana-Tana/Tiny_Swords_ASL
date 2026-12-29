using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SignQuest.Game.Tests
{
    public sealed class CameraCheckTests
    {
        private static Vector2[] Pose(Vector2 nose, Vector2 left, Vector2 right)
        {
            var pose = new Vector2[33];
            for (int i = 0; i < pose.Length; i++) pose[i] = new Vector2(0.5f, 0.5f);
            pose[CameraCheck.Nose] = nose;
            pose[CameraCheck.LeftShoulder] = left;
            pose[CameraCheck.RightShoulder] = right;
            return pose;
        }

        private static readonly Vector2[] Good = Pose(new Vector2(0.5f, 0.3f), new Vector2(0.35f, 0.6f), new Vector2(0.65f, 0.6f));

        [Test]
        public void NoFrames_NothingPasses()
        {
            var c = new CameraCheck();
            c.Update(5f, false, Good, true);
            Assert.IsFalse(c.CameraOn);
            Assert.IsFalse(c.Passed);
        }

        [Test]
        public void BodyInFrame_AndHandHeldOneSecond_Passes()
        {
            var c = new CameraCheck();
            c.Update(0.5f, true, Good, true);
            Assert.IsTrue(c.CameraOn);
            Assert.IsTrue(c.BodyInFrame);
            Assert.IsFalse(c.HandHeld);
            Assert.AreEqual(0.5f, c.HoldProgress, 1e-4f);
            c.Update(0.5f, true, Good, true);
            Assert.IsTrue(c.Passed);
        }

        [Test]
        public void HandDropped_HoldStartsOver()
        {
            var c = new CameraCheck();
            c.Update(0.8f, true, Good, true);
            c.Update(0.1f, true, Good, false);
            c.Update(0.8f, true, Good, true);
            Assert.IsFalse(c.HandHeld);
        }

        [Test]
        public void ShoulderOutOfPicture_BodyNotInFrame()
        {
            var cut = Pose(new Vector2(0.5f, 0.3f), new Vector2(0.35f, 0.6f), new Vector2(1.05f, 0.6f));
            Assert.IsFalse(CameraCheck.UpperBodyInFrame(cut));
            Assert.IsTrue(CameraCheck.UpperBodyInFrame(Good));
            Assert.IsFalse(CameraCheck.UpperBodyInFrame(new Vector2[5]));
        }

        [Test]
        public void ChecksStayDoneOncePassed()
        {
            var c = new CameraCheck();
            c.Update(1f, true, Good, true);
            c.Update(1f, true, null, false);
            Assert.IsTrue(c.Passed);
        }

        [Test]
        public void NoPoseFromTheRecognizer_BodyCheckSkippedAfterAWhile()
        {
            var c = new CameraCheck();
            c.Update(CameraCheck.NoPoseGiveUpSeconds - 0.5f, true, null, false);
            Assert.IsFalse(c.BodyInFrame);
            c.Update(1f, true, null, false);
            Assert.IsTrue(c.BodyInFrame);
            Assert.IsTrue(c.BodySkipped);
        }
    }

    public sealed class TutorialScriptTests
    {
        [Test]
        public void Ids_AreUnique()
        {
            Assert.AreEqual(TutorialScript.AllIds.Length, TutorialScript.AllIds.Distinct().Count());
            CollectionAssert.AreEqual(TutorialScript.AllIds, Game.TutorialIds);
        }

        [Test]
        public void EveryPart_HasSteps()
        {
            var screens = new TutorialScreens();
            foreach (var id in TutorialScript.AllIds)
            {
                var steps = TutorialScript.Steps(id, screens);
                Assert.IsNotNull(steps, id);
                Assert.IsNotEmpty(steps, id);
                Assert.IsTrue(steps.All(s => !string.IsNullOrEmpty(s.Title) && !string.IsNullOrEmpty(s.Text)), id);
            }
        }

        [Test]
        public void StepParts_AreKnownIds_InChapter0()
        {
            foreach (var pair in TutorialScript.StepParts)
            {
                CollectionAssert.Contains(TutorialScript.AllIds, pair.Value);
                Assert.Less(string.CompareOrdinal(pair.Key.quest, TutorialScript.FirstFreeQuest), 0, pair.Key.quest);
            }
            Assert.AreEqual(TutorialScript.Intro, TutorialScript.ForStep("M01", 1));
            Assert.IsNull(TutorialScript.ForStep("M01", 0)); // the camera check, not a coach mark
            Assert.IsNull(TutorialScript.ForStep(null, 0));
        }
    }
}
