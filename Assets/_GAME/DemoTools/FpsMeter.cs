namespace SignQuest.Game.DemoTools
{
    /// <summary>Frame rate over fixed windows of unscaled time: the average and the slowest frame of the last window.</summary>
    public sealed class FpsMeter
    {
        // Float sums of frame times land a hair under the window; this keeps a 20 × 0.05 s window at 20 frames.
        private const float Epsilon = 1e-4f;

        private readonly float _window;
        private float _elapsed;
        private float _slowest;
        private int _frames;

        public FpsMeter(float windowSeconds = 10f)
        {
            _window = windowSeconds > 0f ? windowSeconds : 10f;
        }

        /// <summary>Frames per second over the last full window.</summary>
        public float Average { get; private set; }

        /// <summary>1 / the slowest frame of the last full window.</summary>
        public float Min { get; private set; }

        /// <summary>Adds one frame; true when it completed a window (then a new window starts).</summary>
        public bool Add(float unscaledDeltaTime)
        {
            if (unscaledDeltaTime <= 0f) return false;
            _elapsed += unscaledDeltaTime;
            _frames++;
            if (unscaledDeltaTime > _slowest) _slowest = unscaledDeltaTime;
            if (_elapsed < _window - Epsilon) return false;
            Average = _frames / _elapsed;
            Min = 1f / _slowest;
            _elapsed = 0f;
            _slowest = 0f;
            _frames = 0;
            return true;
        }
    }
}
