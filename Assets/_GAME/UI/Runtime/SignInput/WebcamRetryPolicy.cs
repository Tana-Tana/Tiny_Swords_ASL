namespace SignQuest.UI
{
    /// <summary>
    /// When to reopen the webcam by itself after the recognizer dropped it. A long frame (a scene reload stalls the
    /// main thread for seconds) trips the recognizer's 5 s "no frames" watchdog although the camera is fine, and only
    /// R used to bring it back. A camera really held by another app still fails after <c>maxAttempts</c>; then the
    /// player's R remains.
    /// </summary>
    public sealed class WebcamRetryPolicy
    {
        private readonly float _delay;
        private readonly int _maxAttempts;
        private float _since = -1f;
        private int _attempts;

        public WebcamRetryPolicy(float delaySeconds = 1.5f, int maxAttempts = 3)
        {
            _delay = delaySeconds;
            _maxAttempts = maxAttempts;
        }

        /// <summary>
        /// Call every frame: <paramref name="cameraError"/> = the recognizer reports a webcam problem,
        /// <paramref name="wanted"/> = recognition should run now. True means reopen the webcam now.
        /// </summary>
        public bool ShouldRetry(bool cameraError, bool wanted, float now)
        {
            if (!cameraError)
            {
                _since = -1f;
                _attempts = 0;
                return false;
            }
            if (!wanted) return false;
            if (_since < 0f)
            {
                _since = now;
                return false;
            }
            if (now - _since < _delay || _attempts >= _maxAttempts) return false;
            _attempts++;
            _since = now;
            return true;
        }
    }
}
