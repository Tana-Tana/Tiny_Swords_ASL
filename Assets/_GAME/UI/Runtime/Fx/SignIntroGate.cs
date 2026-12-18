namespace SignQuest.UI
{
    /// <summary>
    /// Holds a popup's sign input while the "next sign" intro plays. Each hold gets a token; only the current
    /// token releases it, so the late callback of an intro that was cancelled (Esc, encounter ended) does nothing.
    /// </summary>
    public sealed class SignIntroGate
    {
        private int _token;

        public bool Active { get; private set; }

        public int Begin()
        {
            _token++;
            Active = true;
            return _token;
        }

        /// <summary>Releases the hold if <paramref name="token"/> is the current one; true if it did.</summary>
        public bool End(int token)
        {
            if (!Active || token != _token) return false;
            Active = false;
            return true;
        }

        public void Cancel()
        {
            _token++;
            Active = false;
        }
    }
}
