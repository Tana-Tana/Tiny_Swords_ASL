using System;
using System.Collections.Generic;

namespace SignQuest.UI
{
    /// <summary>
    /// The one way gameplay and popups get signs (UI_LAYOUT_SPEC §4): an owner says what it expects, the service
    /// picks the recognizer mode, turns the webcam on, and reports finished attempts. Main thread only.
    /// </summary>
    public interface ISignInput
    {
        /// <summary>Connected to the model server, webcam delivering, no mode switch pending.</summary>
        bool Ready { get; }
        SignLive Live { get; }
        /// <summary>The HUD camera is showing: recognize words freely when nobody expects a sign.</summary>
        bool FreeRecognition { get; set; }
        /// <summary>Who currently expects a sign; null when nobody does.</summary>
        object Owner { get; }

        /// <summary>
        /// <paramref name="owner"/> now expects one of <paramref name="targets"/> (letters: one target). Replaces any
        /// other owner; repeating the same owner, kind and targets changes nothing.
        /// </summary>
        void Expect(object owner, SignKind kind, IReadOnlyList<string> targets);

        /// <summary>Stops expecting, if <paramref name="owner"/> is the current owner.</summary>
        void Release(object owner);

        /// <summary>A finished attempt for the current owner.</summary>
        event Action<SignAttempt> AttemptCompleted;
        event Action LiveChanged;
        /// <summary>Free recognition: a word signed while nobody expects one.</summary>
        event Action<LastSignInfo> FreeSignRecognized;
    }
}
