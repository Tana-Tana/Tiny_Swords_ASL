using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SignQuest.UI
{
    /// <summary>
    /// Feed for UI test scenes: a generated silhouette picture and one animated open hand, no webcam and no
    /// model server. <see cref="State"/> and <see cref="HandVisible"/> can be changed to preview every state.
    /// </summary>
    public sealed class FakeFeedSource : ICameraFeedSource
    {
        private const int Width = 320, Height = 240;

        // Open right hand in units of frame height, wrist at the origin, y down (MediaPipe order).
        private static readonly Vector2[] OpenHand =
        {
            new Vector2(0f, 0f),
            new Vector2(-0.10f, -0.04f), new Vector2(-0.17f, -0.10f), new Vector2(-0.22f, -0.16f), new Vector2(-0.26f, -0.21f),
            new Vector2(-0.07f, -0.20f), new Vector2(-0.08f, -0.29f), new Vector2(-0.085f, -0.35f), new Vector2(-0.09f, -0.40f),
            new Vector2(0f, -0.21f), new Vector2(0f, -0.31f), new Vector2(0f, -0.38f), new Vector2(0f, -0.43f),
            new Vector2(0.065f, -0.19f), new Vector2(0.075f, -0.28f), new Vector2(0.08f, -0.34f), new Vector2(0.085f, -0.39f),
            new Vector2(0.12f, -0.15f), new Vector2(0.14f, -0.22f), new Vector2(0.155f, -0.27f), new Vector2(0.165f, -0.31f),
        };

        private readonly Texture2D _texture;
        private readonly Vector2[] _hand = new Vector2[OpenHand.Length];
        private readonly Vector2[][] _handList;
        private bool _handVisible = true;
        private CameraFeedState _state = CameraFeedState.Live;

        public FakeFeedSource()
        {
            _texture = CreateSilhouette();
            _handList = new[] { _hand };
        }

        public Texture Texture => _state == CameraFeedState.Off ? null : _texture;
        public bool HasFrame => Texture != null;
        public Rect UvRect => new Rect(0f, 0f, 1f, 1f);

        public CameraFeedState State
        {
            get => _state;
            set
            {
                _state = value;
                LandmarkVersion++;
            }
        }

        public string StatusMessage
        {
            get
            {
                switch (_state)
                {
                    case CameraFeedState.Live: return "";
                    case CameraFeedState.Starting: return "Đang khởi động nhận diện…";
                    case CameraFeedState.Off: return "Camera đang tắt";
                    default: return "Nhận diện bị lỗi";
                }
            }
        }

        public bool HandVisible
        {
            get => _handVisible;
            set
            {
                _handVisible = value;
                LandmarkVersion++;
            }
        }

        public bool HandPresent => _handVisible && _state == CameraFeedState.Live;
        public IReadOnlyList<Vector2[]> Hands => HandPresent ? _handList : Array.Empty<Vector2[]>();
        public int LandmarkVersion { get; private set; }
        public bool CanRetry => _state == CameraFeedState.Error;

        public void Retry() => State = CameraFeedState.Live;

        public void Tick(float unscaledTime)
        {
            if (!HandPresent) return;
            // Slow sway around the wrist so the overlay visibly redraws.
            float angle = Mathf.Sin(unscaledTime * 1.6f) * 0.18f;
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            var wrist = new Vector2(0.64f + Mathf.Sin(unscaledTime * 0.7f) * 0.03f, 0.80f);
            const float xScale = (float)Height / Width;
            for (int i = 0; i < OpenHand.Length; i++)
            {
                var p = OpenHand[i];
                var rotated = new Vector2(p.x * cos - p.y * sin, p.x * sin + p.y * cos);
                _hand[i] = new Vector2(wrist.x + rotated.x * xScale, wrist.y + rotated.y);
            }
            LandmarkVersion++;
        }

        // Dark frame with a head-and-shoulders shape, like the placeholder in the mockups.
        private static Texture2D CreateSilhouette()
        {
            var background = new Color32(0x11, 0x16, 0x1F, 0xFF);
            var figure = new Color32(0x26, 0x2E, 0x3F, 0xFF);
            var pixels = new Color32[Width * Height];
            for (int row = 0; row < Height; row++)
            {
                float y = Height - 1 - row; // GetPixels order: row 0 is the bottom
                for (int x = 0; x < Width; x++)
                {
                    float hx = (x - 160f) / 40f, hy = (y - 96f) / 48f;
                    bool head = hx * hx + hy * hy <= 1f;
                    float half = Mathf.Lerp(60f, 100f, Mathf.InverseLerp(150f, 238f, y));
                    bool body = y >= 150f && Mathf.Abs(x - 160f) <= half;
                    pixels[row * Width + x] = head || body ? figure : background;
                }
            }
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = "FakeCameraFeed",
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        public void Dispose()
        {
            if (_texture == null) return;
            if (Application.isPlaying) Object.Destroy(_texture);
            else Object.DestroyImmediate(_texture);
        }
    }
}
