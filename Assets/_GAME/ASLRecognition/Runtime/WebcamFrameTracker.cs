namespace AslRecognition
{
    /// <summary>
    /// Remembers whether the webcam delivered a frame that was not sent yet, so a camera frame is sent at most
    /// once. Observe every Unity frame: WebCamTexture.didUpdateThisFrame is only true in the Unity frame where
    /// the video buffer changed, and the server may be busy then.
    /// </summary>
    public sealed class WebcamFrameTracker
    {
        private int _updatedAt = -1;   // Unity frame of the latest camera update
        private int _sentAt = -1;      // _updatedAt of the frame sent last

        public bool HasUnsentFrame => _updatedAt > _sentAt;

        public void Observe(int unityFrame, bool cameraUpdated)
        {
            if (cameraUpdated) _updatedAt = unityFrame;
        }

        public void MarkSent() => _sentAt = _updatedAt;
    }
}
