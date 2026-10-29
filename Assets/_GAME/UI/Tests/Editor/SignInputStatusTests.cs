using AslRecognition;
using NUnit.Framework;

namespace SignQuest.UI.Tests
{
    public sealed class SignInputStatusTests
    {
        private const string Webcam =
            "Không mở được webcam (ứng dụng khác đang dùng, hoặc bị chặn trong Quyền riêng tư › Camera) · R để thử lại";

        [TestCase(AslConnectionState.Starting, 23.7f, "Đang khởi động nhận diện… 23 s")]
        [TestCase(AslConnectionState.Connecting, 2f, "Đang khởi động nhận diện… 2 s")]
        [TestCase(AslConnectionState.Stopped, 0f, "Camera đang tắt")]
        public void ByState(AslConnectionState state, float seconds, string expected)
        {
            Assert.AreEqual(expected, SignInputStatus.Text(state, "", seconds, false, null, false));
        }

        [Test]
        public void Live_IsEmpty()
        {
            Assert.AreEqual("", SignInputStatus.Text(AslConnectionState.Connected, "Connected", 0f, false, null, false));
        }

        [Test]
        public void Paused_CameraOff()
        {
            Assert.AreEqual("Camera đang tắt", SignInputStatus.Text(AslConnectionState.Connected, "", 0f, true, null, false));
        }

        [Test]
        public void CameraError_WhileConnected()
        {
            Assert.AreEqual(Webcam,
                SignInputStatus.Text(AslConnectionState.Connected, "", 0f, false, "No webcam found", false));
        }

        [Test]
        public void Preparing_AfterModeSwitch()
        {
            Assert.AreEqual("Đang chuẩn bị…", SignInputStatus.Text(AslConnectionState.Connected, "", 0f, false, null, true));
        }

        [TestCase("Webcam is not delivering frames (in use by another app, or blocked in Windows camera privacy settings?)", Webcam)]
        [TestCase("Webcam 'Logi' not found", Webcam)]
        [TestCase("No webcam found", Webcam)]
        [TestCase("Model server exited during startup (see Console)", "Máy nhận diện đã tắt · R để thử lại")]
        [TestCase("Model server stopped responding", "Máy nhận diện không phản hồi · R để thử lại")]
        [TestCase("Lost connection to model server", "Máy nhận diện không phản hồi · R để thử lại")]
        [TestCase("Model server did not finish starting within 180s (last stage: LoadingModels)", "Máy nhận diện khởi động quá lâu · R để thử lại")]
        [TestCase("Could not connect to model server within 10s (last error: refused)", "Máy nhận diện khởi động quá lâu · R để thử lại")]
        [TestCase("AslSettings is not assigned", "Nhận diện bị lỗi · R để thử lại")]
        [TestCase(null, "Nhận diện bị lỗi · R để thử lại")]
        public void Errors(string message, string expected)
        {
            Assert.AreEqual(expected, SignInputStatus.Text(AslConnectionState.Error, message, 0f, false, null, false));
        }

        [Test]
        public void NoRecognizableTarget()
        {
            Assert.AreEqual("Ký hiệu này chưa nhận diện được",
                SignInputStatus.Text(AslConnectionState.Connected, "", 0f, false, null, false, noTarget: true));
        }
    }

    public sealed class RecognizerRetryPolicyTests
    {
        [Test]
        public void FirstErrorRetries_SecondDoesNot()
        {
            var policy = new RecognizerRetryPolicy(60f);
            Assert.IsTrue(policy.ShouldAutoRetry(0f));
            policy.OnConnected(5f);
            Assert.IsFalse(policy.ShouldAutoRetry(10f));
            Assert.IsFalse(policy.ShouldAutoRetry(100f));
        }

        [Test]
        public void ConnectedLongEnough_AllowsRetryAgain()
        {
            var policy = new RecognizerRetryPolicy(60f);
            policy.ShouldAutoRetry(0f);
            policy.OnConnected(5f);
            Assert.IsTrue(policy.ShouldAutoRetry(70f));
        }

        [Test]
        public void ConnectedBriefly_StillNoRetry()
        {
            var policy = new RecognizerRetryPolicy(60f);
            policy.ShouldAutoRetry(0f);
            policy.OnConnected(5f);
            Assert.IsFalse(policy.ShouldAutoRetry(20f));
        }
    }
}
