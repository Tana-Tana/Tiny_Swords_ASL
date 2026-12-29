namespace SignQuest.Game
{
    /// <summary>
    /// One scene reload at a time. A reload started while the previous one has not reached <c>Start</c> yet, or while
    /// the map and content scenes are still loading, would load them twice (their additive loads are still pending).
    /// </summary>
    public sealed class RestartGate
    {
        private bool _pending;

        /// <summary>True (and the gate closes) when a reload may start now.</summary>
        public bool TryBegin(bool worldLoaded)
        {
            if (_pending || !worldLoaded) return false;
            _pending = true;
            return true;
        }

        /// <summary>The reloaded scene has started: the next reload may go.</summary>
        public void Started() => _pending = false;
    }
}
