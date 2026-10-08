using System;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace AslRecognition
{
    /// <summary>Owns the WebCamTexture and encodes upright, un-mirrored JPEG frames for the backend.</summary>
    public sealed class WebcamFeed : IDisposable
    {
        private WebCamTexture _camera;
        private Texture2D _encodeTexture;
        private Color32[] _pixels;
        // Diagnostics: encode time is spent on the main thread, between two frames sent to the server.
        private const int StatsEvery = 100;
        private readonly Stopwatch _encodeWatch = new Stopwatch();
        private double _encodeMsSum;
        private int _encodeCount;

        public Texture Texture => _camera;
        // WebCamTexture reports 16x16 until the first real frame arrives.
        public bool HasFrame => _camera != null && _camera.isPlaying && _camera.width > 16;
        public bool VerticallyMirrored => _camera != null && _camera.videoVerticallyMirrored;

        public bool TryStart(string deviceName, int width, int height, int fps, out string error)
        {
            var devices = WebCamTexture.devices;
            if (devices.Length == 0)
            {
                error = "No webcam found";
                return false;
            }

            string name = string.IsNullOrEmpty(deviceName) ? devices[0].name : deviceName;
            if (devices.All(d => d.name != name))
            {
                error = $"Webcam '{name}' not found";
                return false;
            }

            _camera = new WebCamTexture(name, width, height, fps);
            _camera.Play();
            error = null;
            return true;
        }

        public byte[] EncodeJpeg(int quality)
        {
            if (!HasFrame) return null;
            int w = _camera.width, h = _camera.height;
            _encodeWatch.Restart();

            if (_encodeTexture == null || _encodeTexture.width != w || _encodeTexture.height != h)
            {
                Debug.Log($"[ASL] Webcam '{_camera.deviceName}' delivers {w}x{h} " +
                          $"(requested {_camera.requestedWidth}x{_camera.requestedHeight} @ {_camera.requestedFPS:0} fps)");
                if (_encodeTexture != null) Object.Destroy(_encodeTexture);
                _encodeTexture = new Texture2D(w, h, TextureFormat.RGB24, false);
                _pixels = new Color32[w * h];
            }

            _camera.GetPixels32(_pixels);
            if (_camera.videoVerticallyMirrored) FlipRows(_pixels, w, h);
            _encodeTexture.SetPixels32(_pixels);
            _encodeTexture.Apply(false);
            var jpeg = _encodeTexture.EncodeToJPG(quality);
            TrackEncodeTime();
            return jpeg;
        }

        private void TrackEncodeTime()
        {
            _encodeMsSum += _encodeWatch.Elapsed.TotalMilliseconds;
            if (++_encodeCount < StatsEvery) return;
            Debug.Log(FormattableString.Invariant(
                $"[ASL] Webcam JPEG encode: {_encodeMsSum / _encodeCount:0.0} ms average over {_encodeCount} frames"));
            _encodeMsSum = 0;
            _encodeCount = 0;
        }

        private static void FlipRows(Color32[] pixels, int width, int height)
        {
            var row = new Color32[width];
            for (int top = 0, bottom = height - 1; top < bottom; top++, bottom--)
            {
                Array.Copy(pixels, top * width, row, 0, width);
                Array.Copy(pixels, bottom * width, pixels, top * width, width);
                Array.Copy(row, 0, pixels, bottom * width, width);
            }
        }

        public void Dispose()
        {
            if (_camera != null)
            {
                _camera.Stop();
                Object.Destroy(_camera);
                _camera = null;
            }
            if (_encodeTexture != null)
            {
                Object.Destroy(_encodeTexture);
                _encodeTexture = null;
            }
            _pixels = null;
        }
    }
}
