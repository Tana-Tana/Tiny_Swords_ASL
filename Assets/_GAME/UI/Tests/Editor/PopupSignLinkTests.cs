using System;
using System.Collections.Generic;
using AslRecognition;
using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    /// <summary>Records what links ask for; raises events like the service.</summary>
    internal sealed class FakeSignInput : ISignInput
    {
        public bool Ready => true;
        public SignLive Live { get; } = new SignLive();
        public bool FreeRecognition { get; set; }
        public object Owner { get; private set; }
        public SignKind Kind { get; private set; }
        public IReadOnlyList<string> Targets { get; private set; }
        public int ExpectCalls { get; private set; }

        public event Action<SignAttempt> AttemptCompleted;
        public event Action LiveChanged;
        public event Action<LastSignInfo> FreeSignRecognized;

        public void Expect(object owner, SignKind kind, IReadOnlyList<string> targets)
        {
            Owner = owner;
            Kind = kind;
            Targets = targets;
            ExpectCalls++;
        }

        public void Release(object owner)
        {
            if (ReferenceEquals(owner, Owner)) Owner = null;
        }

        /// <summary>Like the service: the attempt belongs to whoever owns the input when it is made.</summary>
        public void Raise(SignAttempt attempt)
        {
            attempt.Owner = Owner;
            AttemptCompleted?.Invoke(attempt);
        }
        public void RaiseLive() => LiveChanged?.Invoke();
        public void RaiseFree(LastSignInfo sign) => FreeSignRecognized?.Invoke(sign);
    }

    public sealed class PopupSignLinkTests
    {
        private static SignAttempt Ok(int choice = 0) =>
            new SignAttempt { Result = AttemptResult.Ok, Mode = AslMode.Words, ChoiceIndex = choice, Seen = "YES",
                Score = new SignScoreResult { Score = 80 } };

        [Test]
        public void OnlyTopLinkExpects()
        {
            var input = new FakeSignInput();
            bool aActive = true, bActive = false;
            var aGot = new List<SignAttempt>();
            var bGot = new List<SignAttempt>();
            var a = new PopupSignLink(input, () => aActive, () => (SignKind.Word, new[] { "YES", "NO" }), aGot.Add, null);
            var b = new PopupSignLink(input, () => bActive, () => (SignKind.Letter, new[] { "B" }), bGot.Add, null);

            a.Sync();
            b.Sync();
            Assert.AreSame(a, input.Owner);
            CollectionAssert.AreEqual(new[] { "YES", "NO" }, input.Targets);

            // A lesson opens over the dialogue.
            aActive = false;
            bActive = true;
            a.Sync();
            b.Sync();
            Assert.AreSame(b, input.Owner);
            Assert.AreEqual(SignKind.Letter, input.Kind);

            input.Raise(Ok());
            Assert.AreEqual(0, aGot.Count);
            Assert.AreEqual(1, bGot.Count);

            // The lesson closes: the dialogue gets it back.
            bActive = false;
            aActive = true;
            b.Sync();
            a.Sync();
            Assert.AreSame(a, input.Owner);
            input.Raise(Ok());
            Assert.AreEqual(1, aGot.Count);
        }

        [Test]
        public void OwnerChangeInsideHandler_DoesNotForwardSameAttempt()
        {
            // The lesson's 3rd right attempt closes it inside the handler; the dialogue under it takes over and
            // must not receive that same attempt (it would pick a choice the player never signed).
            var input = new FakeSignInput();
            bool lessonActive = true, dialogueActive = false;
            PopupSignLink lesson = null, dialogue = null;
            var dialogueGot = new List<SignAttempt>();
            lesson = new PopupSignLink(input, () => lessonActive, () => (SignKind.Letter, new[] { "B" }), _ =>
            {
                lessonActive = false;
                dialogueActive = true;
                lesson.Sync();
                dialogue.Sync();
            }, null);
            dialogue = new PopupSignLink(input, () => dialogueActive, () => (SignKind.Word, new[] { "YES" }),
                dialogueGot.Add, null);
            lesson.Sync();
            dialogue.Sync();

            input.Raise(Ok());
            Assert.AreSame(dialogue, input.Owner);
            CollectionAssert.IsEmpty(dialogueGot);
        }

        [Test]
        public void InactiveLinkReleases_OnlyItsOwn()
        {
            var input = new FakeSignInput();
            bool aActive = true;
            var a = new PopupSignLink(input, () => aActive, () => (SignKind.Word, new[] { "YES" }), null, null);
            var b = new PopupSignLink(input, () => true, () => (SignKind.Word, new[] { "NO" }), null, null);
            a.Sync();
            b.Sync();
            aActive = false;
            a.Sync();
            Assert.AreSame(b, input.Owner);
        }

        [Test]
        public void LiveForwardedOnlyToOwner()
        {
            var input = new FakeSignInput();
            int aLive = 0, bLive = 0;
            var a = new PopupSignLink(input, () => true, () => (SignKind.Word, new[] { "YES" }), null, _ => aLive++);
            var b = new PopupSignLink(input, () => false, () => (SignKind.Word, new[] { "NO" }), null, _ => bLive++);
            a.Sync();
            b.Sync();
            input.RaiseLive();
            Assert.AreEqual(1, aLive);
            Assert.AreEqual(0, bLive);
        }

        [Test]
        public void Dispose_ReleasesAndStopsForwarding()
        {
            var input = new FakeSignInput();
            int got = 0;
            var a = new PopupSignLink(input, () => true, () => (SignKind.Word, new[] { "YES" }), _ => got++, null);
            a.Sync();
            a.Dispose();
            Assert.IsNull(input.Owner);
            input.Raise(Ok());
            Assert.AreEqual(0, got);
        }
    }
}
