using System;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace AslRecognition
{
    /// <summary>Owns the WebCamTexture and encodes upright, un-mirrored JPEG frames for the backend.</summary>
    public sealed class WebcamFeed : IDisposable
    {
        private WebCamTexture _camera;
        private Color32[] _pixels;
        private int _pixelsWidth, _pixelsHeight;
        private readonly WebcamFrameTracker _frames = new WebcamFrameTracker();
        // Diagnostics: encode time is spent on the main thread, between two frames sent to the server.
        private const int StatsEvery = 100;
        private readonly Stopwatch _encodeWatch = new Stopwatch();
        private double _encodeMsSum, _getPixelsMsSum, _bytesSum;
        private int _encodeCount, _cameraUpdates, _lastCountedFrame = -1, _statsStartFrame = -1;
        private float _statsStartTime;

        public Texture Texture => _camera;
        // WebCamTexture reports 16x16 until the first real frame arrives.
        public bool HasFrame => _camera != null && _camera.isPlaying && _camera.width > 16;
        public bool VerticallyMirrored => _camera != null && _camera.videoVerticallyMirrored;
        /// <summary>The camera delivered a frame that <see cref="EncodeJpeg"/> has not sent yet. Needs <see cref="Poll"/>.</summary>
        public bool HasNewFrame => HasFrame && _frames.HasUnsentFrame;

        /// <summary>Call once per Unity frame (Update), before <see cref="HasNewFrame"/>.</summary>
        public void Poll()
        {
            if (_camera == null) return;
            bool updated = _camera.didUpdateThisFrame;
            _frames.Observe(Time.frameCount, updated);
            if (updated && Time.frameCount != _lastCountedFrame)
            {
                _cameraUpdates++;
                _lastCountedFrame = Time.frameCount;
            }
        }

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

            if (_pixels == null || _pixelsWidth != w || _pixelsHeight != h)
            {
                Debug.Log($"[ASL] Webcam '{_camera.deviceName}' delivers {w}x{h} " +
                          $"(requested {_camera.requestedWidth}x{_camera.requestedHeight} @ {_camera.requestedFPS:0} fps)");
                _pixels = new Color32[w * h];
                _pixelsWidth = w;
                _pixelsHeight = h;
            }

            _camera.GetPixels32(_pixels);
            double getPixelsMs = _encodeWatch.Elapsed.TotalMilliseconds;
            _frames.MarkSent();
            var jpeg = EncodeFrame(_pixels, w, h, _camera.videoVerticallyMirrored, quality);
            TrackEncodeTime(getPixelsMs, jpeg.Length);
            return jpeg;
        }

        /// <summary>
        /// JPEG of <paramref name="pixels"/> in GetPixels32 order (row 0 = bottom), flipped first if the video is
        /// vertically mirrored (the array is flipped in place). Encodes on the CPU, without uploading a texture.
        /// </summary>
        public static byte[] EncodeFrame(Color32[] pixels, int width, int height, bool verticallyMirrored, int quality)
        {
            if (verticallyMirrored) FlipRows(pixels, width, height);
            return ImageConversion.EncodeArrayToJPG(pixels, GraphicsFormat.R8G8B8A8_SRGB, (uint)width, (uint)height,
                                                   0, quality);
        }

        private void TrackEncodeTime(double getPixelsMs, int bytes)
        {
            if (_statsStartFrame < 0)
            {
                _statsStartFrame = Time.frameCount;
                _statsStartTime = Time.realtimeSinceStartup;
                _cameraUpdates = 0;
            }
            _encodeMsSum += _encodeWatch.Elapsed.TotalMilliseconds;
            _getPixelsMsSum += getPixelsMs;
            _bytesSum += bytes;
            if (++_encodeCount < StatsEvery) return;
            float seconds = Mathf.Max(Time.realtimeSinceStartup - _statsStartTime, 1e-3f);
            // "camera new frames/s" is what the webcam really delivers (requestedFps is only a request).
            Debug.Log(FormattableString.Invariant(
                          $"[ASL] Webcam JPEG encode: {_encodeMsSum / _encodeCount:0.0} ms average over {_encodeCount} frames ") +
                      FormattableString.Invariant(
                          $"(GetPixels32 {_getPixelsMsSum / _encodeCount:0.0} ms), {_bytesSum / _encodeCount / 1024:0.0} KB; ") +
                      FormattableString.Invariant(
                          $"camera {_cameraUpdates / seconds:0.0} new frames/s, sent {_encodeCount / seconds:0.0}/s, ") +
                      FormattableString.Invariant($"Unity {(Time.frameCount - _statsStartFrame) / seconds:0} fps"));
            _encodeMsSum = _getPixelsMsSum = _bytesSum = 0;
            _encodeCount = 0;
            _statsStartFrame = -1;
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
            _pixels = null;
        }
    }
}
