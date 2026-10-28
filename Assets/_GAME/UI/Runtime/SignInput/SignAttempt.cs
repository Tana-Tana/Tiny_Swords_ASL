using AslRecognition;

namespace SignQuest.UI
{
    /// <summary>One finished attempt at the expected sign(s): what the popups record and score.</summary>
    public sealed class SignAttempt
    {
        /// <summary>Ok, Wrong or Uncertain.</summary>
        public AttemptResult Result;
        public AslMode Mode;
        /// <summary>The target that matched (Ok), otherwise the most likely target.</summary>
        public string Target;
        /// <summary>Index of the matched target in the expected list; -1 unless Ok.</summary>
        public int ChoiceIndex = -1;
        /// <summary>Label the model saw; "?" when it was not sure.</summary>
        public string Seen;
        public SignScoreResult Score;
        /// <summary>Who expected the sign when the attempt was made (<see cref="ISignInput.Owner"/>); only that
        /// owner gets it, even if another popup takes over while the event is being delivered.</summary>
        public object Owner;

        public override string ToString() =>
            $"{Result} {Target} seen {Seen} score {Score?.Score} " +
            $"(c {UIFormat.Fraction(Score?.Confidence ?? 0f)} s {UIFormat.Fraction(Score?.Stability ?? 0f)} v {UIFormat.Fraction(Score?.Speed ?? 0f)})";
    }

    /// <summary>What the recognizer sees right now, for the live parts of the popups (hold bar, "Nhận được").</summary>
    public sealed class SignLive
    {
        public bool HandPresent;
        /// <summary>Words: a sign is being recorded (hands raised).</summary>
        public bool Signing;
        /// <summary>Current best label; empty when nothing is seen.</summary>
        public string Seen = "";
        /// <summary>Letters: how long the target letter has been held.</summary>
        public float HoldSeconds;
        public float HoldRequired;
        /// <summary>Choice the model leans to while signing (index in the expected list); -1 for none.</summary>
        public int LeadingChoice = -1;
        /// <summary>Waiting for the first result after a mode switch or the webcam reopening.</summary>
        public bool Preparing;
        public int Fps;
    }
}
