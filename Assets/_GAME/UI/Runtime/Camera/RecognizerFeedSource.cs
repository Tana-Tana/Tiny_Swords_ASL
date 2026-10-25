using System;
using System.Collections.Generic;
using AslRecognition;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>
    /// The real feed: reads the WebCamTexture and landmarks that <see cref="AslRecognizer"/> already owns.
    /// It never opens the camera itself, so the UI cannot compete with recognition for the webcam.
    /// </summary>
    public sealed class RecognizerFeedSource : ICameraFeedSource
    {
        private readonly AslRecognizer _recognizer;
        private IReadOnlyList<Vector2[]> _hands = Array.Empty<Vector2[]>();

        public RecognizerFeedSource(AslRecognizer recognizer)
        {
            _recognizer = recognizer;
            if (_recognizer == null) return;
            _recognizer.OnPrediction += HandlePrediction;
            _recognizer.OnStateChanged += HandleState;
        }

        public Texture Texture => _recognizer != null ? _recognizer.CameraTexture : null;
        public bool HasFrame => Texture != null && Texture.width > 16;

        // Same mapping as AslRecognizerView: mirror horizontally, and flip if the driver delivers upside-down.
        public Rect UvRect => _recognizer != null && _recognizer.CameraVerticallyMirrored
            ? new Rect(1f, 1f, -1f, -1f)
            : new Rect(1f, 0f, -1f, 1f);

        public CameraFeedState State
        {
            get
            {
                if (_recognizer == null) return CameraFeedState.Error;
                switch (_recognizer.State)
                {
                    case AslConnectionState.Connected: return CameraFeedState.Live;
                    case AslConnectionState.Starting:
                    case AslConnectionState.Connecting: return CameraFeedState.Starting;
                    case AslConnectionState.Error: return CameraFeedState.Error;
                    default: return CameraFeedState.Off;
                }
            }
        }

        public string StatusMessage
        {
            get
            {
                switch (State)
                {
                    case CameraFeedState.Live: return "";
                    case CameraFeedState.Starting: return "Đang khởi động nhận diện…";
                    case CameraFeedState.Off: return "Camera đang tắt";
                    default: return _recognizer == null ? "Thiếu bộ nhận diện (AslRecognizer)" : "Nhận diện bị lỗi";
                }
            }
        }

        public bool HandPresent { get; private set; }
        public IReadOnlyList<Vector2[]> Hands => _hands;
        public int LandmarkVersion { get; private set; }

        public void Tick(float unscaledTime) { }

        private void HandlePrediction(AslPrediction prediction)
        {
            _hands = prediction.Hands;
            HandPresent = prediction.HandPresent;
            LandmarkVersion++;
        }

        private void HandleState(AslConnectionState state)
        {
            if (state == AslConnectionState.Connected) return;
            _hands = Array.Empty<Vector2[]>();
            HandPresent = false;
            LandmarkVersion++;
        }

        public void Dispose()
        {
            if (_recognizer == null) return;
            _recognizer.OnPrediction -= HandlePrediction;
            _recognizer.OnStateChanged -= HandleState;
        }
    }
}
