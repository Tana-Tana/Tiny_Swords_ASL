using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>
    /// T0, the camera check: the webcam delivers frames, face and shoulders are in the picture, and an open hand is held
    /// still for a second. Each check stays done once passed. Recognizers that send no pose (letters only) skip the
    /// body check after a few seconds of frames rather than blocking the player.
    /// </summary>
    public sealed class CameraCheck
    {
        public const float HoldSeconds = 1f;
        /// <summary>Frames without any pose data for this long: the body check is skipped.</summary>
        public const float NoPoseGiveUpSeconds = 4f;
        /// <summary>Landmarks this close to the picture's edge count as outside (normalized 0..1).</summary>
        public const float EdgeMargin = 0.02f;

        // MediaPipe Pose landmark indices.
        public const int Nose = 0, LeftShoulder = 11, RightShoulder = 12;

        private float _held;
        private float _framesWithoutPose;

        public bool CameraOn { get; private set; }
        public bool BodyInFrame { get; private set; }
        public bool HandHeld { get; private set; }
        /// <summary>The body check passed only because the recognizer sends no pose.</summary>
        public bool BodySkipped { get; private set; }

        public bool Passed => CameraOn && BodyInFrame && HandHeld;

        /// <summary>Hand-hold progress 0..1, for the progress bar.</summary>
        public float HoldProgress => HandHeld ? 1f : Mathf.Clamp01(_held / HoldSeconds);

        /// <param name="hasFrames">The webcam delivers and the recognizer answers.</param>
        /// <param name="pose">Latest pose landmarks (normalized), null when the recognizer sent none.</param>
        public void Update(float deltaSeconds, bool hasFrames, Vector2[] pose, bool handPresent)
        {
            if (!hasFrames)
            {
                _held = 0f;
                return;
            }
            CameraOn = true;

            if (!BodyInFrame)
            {
                if (pose == null || pose.Length == 0)
                {
                    _framesWithoutPose += deltaSeconds;
                    if (_framesWithoutPose >= NoPoseGiveUpSeconds)
                    {
                        BodyInFrame = true;
                        BodySkipped = true;
                    }
                }
                else
                {
                    _framesWithoutPose = 0f;
                    BodyInFrame = UpperBodyInFrame(pose);
                }
            }

            if (HandHeld) return;
            _held = handPresent ? _held + deltaSeconds : 0f;
            if (_held >= HoldSeconds) HandHeld = true;
        }

        /// <summary>Nose and both shoulders are inside the picture.</summary>
        public static bool UpperBodyInFrame(Vector2[] pose)
        {
            if (pose == null || pose.Length <= RightShoulder) return false;
            return Inside(pose[Nose]) && Inside(pose[LeftShoulder]) && Inside(pose[RightShoulder]);
        }

        private static bool Inside(Vector2 p) =>
            p.x >= EdgeMargin && p.x <= 1f - EdgeMargin && p.y >= EdgeMargin && p.y <= 1f - EdgeMargin;
    }
}
