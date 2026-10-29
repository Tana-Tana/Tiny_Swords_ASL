using AslRecognition;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>The camera box's status line for the player, in Vietnamese; empty while recognizing normally.</summary>
    public static class SignInputStatus
    {
        public const string RetryHint = " · R để thử lại";
        public const string WebcamProblem =
            "Không mở được webcam (ứng dụng khác đang dùng, hoặc bị chặn trong Quyền riêng tư › Camera)" + RetryHint;

        /// <param name="statusMessage"><see cref="AslRecognizer.StatusMessage"/> (English, from the recognizer).</param>
        /// <param name="startingSeconds">Unscaled seconds since recognition started starting.</param>
        /// <param name="noTarget">The expected sign is not one the model knows.</param>
        public static string Text(AslConnectionState state, string statusMessage, float startingSeconds, bool paused,
            string cameraError, bool preparing, bool noTarget = false)
        {
            switch (state)
            {
                case AslConnectionState.Starting:
                case AslConnectionState.Connecting:
                    return $"Đang khởi động nhận diện… {Mathf.FloorToInt(Mathf.Max(0f, startingSeconds))} s";
                case AslConnectionState.Error:
                    return Error(statusMessage);
                case AslConnectionState.Stopped:
                    return "Camera đang tắt";
            }
            if (paused) return "Camera đang tắt";
            if (!string.IsNullOrEmpty(cameraError)) return WebcamProblem;
            if (noTarget) return "Ký hiệu này chưa nhận diện được";
            return preparing ? "Đang chuẩn bị…" : "";
        }

        private static string Error(string message)
        {
            message = message ?? "";
            if (message.Contains("Webcam") || message.Contains("webcam")) return WebcamProblem;
            if (message.Contains("exited")) return "Máy nhận diện đã tắt" + RetryHint;
            if (message.Contains("stopped responding") || message.Contains("Lost connection"))
                return "Máy nhận diện không phản hồi" + RetryHint;
            if (message.Contains("did not finish starting") || message.Contains("Could not connect"))
                return "Máy nhận diện khởi động quá lâu" + RetryHint;
            return "Nhận diện bị lỗi" + RetryHint;
        }
    }

    /// <summary>
    /// Restart the recognizer by itself once after it fails; again only after it then stayed connected for
    /// a while, so a server that keeps crashing does not restart forever (plan decision C5).
    /// </summary>
    public sealed class RecognizerRetryPolicy
    {
        private readonly float _resetAfterConnectedSeconds;
        private bool _used;
        private float _connectedSince = -1f;

        public RecognizerRetryPolicy(float resetAfterConnectedSeconds)
        {
            _resetAfterConnectedSeconds = resetAfterConnectedSeconds;
        }

        public void OnConnected(float now) => _connectedSince = now;

        /// <summary>Call when the recognizer failed: true means restart it now.</summary>
        public bool ShouldAutoRetry(float now)
        {
            bool stayedConnected = _connectedSince >= 0f && now - _connectedSince >= _resetAfterConnectedSeconds;
            _connectedSince = -1f;
            if (_used && !stayedConnected) return false;
            _used = true;
            return true;
        }
    }
}
