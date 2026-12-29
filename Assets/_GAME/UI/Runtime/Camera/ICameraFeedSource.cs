using System;
using System.Collections.Generic;
using UnityEngine;

namespace SignQuest.UI
{
    public enum CameraFeedState
    {
        /// <summary>Recognition stopped: no camera.</summary>
        Off,
        /// <summary>Camera or model server starting.</summary>
        Starting,
        /// <summary>Recognizing.</summary>
        Live,
        Error,
    }

    /// <summary>Where <see cref="CameraFeedService"/> gets the picture and the hand landmarks from.</summary>
    public interface ICameraFeedSource : IDisposable
    {
        Texture Texture { get; }
        /// <summary>The texture holds a real frame (WebCamTexture reports 16x16 before the first one).</summary>
        bool HasFrame { get; }
        /// <summary>uvRect that shows <see cref="Texture"/> the way the player sees it (selfie mirror, upright).</summary>
        Rect UvRect { get; }
        CameraFeedState State { get; }
        /// <summary>Short Vietnamese status for the player, empty while Live.</summary>
        string StatusMessage { get; }
        bool HandPresent { get; }
        /// <summary>Hands as 21 points each, normalized 0..1 on the displayed (mirrored) frame, origin top-left.</summary>
        IReadOnlyList<Vector2[]> Hands { get; }
        /// <summary>Changes whenever <see cref="Hands"/> changes, so views redraw only then.</summary>
        int LandmarkVersion { get; }
        /// <summary>Something failed that <see cref="Retry"/> may fix (recognizer error, webcam busy).</summary>
        bool CanRetry { get; }

        void Retry();

        void Tick(float unscaledTime);
    }
}
