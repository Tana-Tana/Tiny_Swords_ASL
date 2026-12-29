namespace AslRecognition
{
    /// <summary>
    /// Decides how to cap Unity's frame rate while recognition runs. The model server shares the CPU with the
    /// game: an uncapped Editor Game view or a 120/144 Hz display renders far more frames than a 2D game needs,
    /// and MediaPipe gets slower. vSync is kept when it already holds the game at or below the cap (no tearing).
    /// </summary>
    public static class UnityFrameRateCap
    {
        public readonly struct Decision
        {
            public readonly bool Apply;
            public readonly int VSyncCount;
            public readonly int TargetFrameRate;

            public Decision(bool apply, int vSyncCount, int targetFrameRate)
            {
                Apply = apply;
                VSyncCount = vSyncCount;
                TargetFrameRate = targetFrameRate;
            }
        }

        /// <param name="cap">Max fps; 0 or less leaves the frame rate alone.</param>
        /// <param name="vSyncCount">QualitySettings.vSyncCount. The Editor Game view ignores it, so pass 0 there.</param>
        /// <param name="refreshHz">Display refresh rate; 0 or less if unknown.</param>
        public static Decision Decide(int cap, int vSyncCount, double refreshHz)
        {
            if (cap <= 0) return default;
            if (vSyncCount > 0 && refreshHz > 0 && refreshHz / vSyncCount <= cap + 0.5) return default;
            return new Decision(true, 0, cap);
        }
    }
}
