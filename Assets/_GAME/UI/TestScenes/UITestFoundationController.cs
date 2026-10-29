using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SignQuest.UI.TestScenes
{
    /// <summary>
    /// UITest_Foundation: camera views at the three sizes on the fake feed, two stackable popups and the
    /// world-input lock, with keys and buttons to switch every state. No webcam or model server needed.
    /// </summary>
    public sealed class UITestFoundationController : MonoBehaviour
    {
        [SerializeField] private DemoPopupScreen popupA;
        [SerializeField] private DemoPopupScreen popupB;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button openAButton;
        [SerializeField] private Button openBButton;
        [SerializeField] private Button cameraStateButton;
        [SerializeField] private Button handButton;

        private void Start()
        {
            openAButton.onClick.AddListener(OpenA);
            openBButton.onClick.AddListener(OpenB);
            cameraStateButton.onClick.AddListener(NextCameraState);
            handButton.onClick.AddListener(ToggleHand);
        }

        public void OpenA() => popupA.Show(new DemoPopupModel
        {
            Title = "POPUP A",
            Body = "Popup đang mở: nhân vật không đi được. Esc đóng popup trên cùng.",
        });

        public void OpenB() => popupB.Show(new DemoPopupModel
        {
            Title = "POPUP B",
            Body = "Popup thứ hai chồng lên A. Esc đóng B trước, rồi tới A.",
        });

        public void NextCameraState()
        {
            var fake = CameraFeedService.Instance != null ? CameraFeedService.Instance.Fake : null;
            if (fake != null) fake.State = (CameraFeedState)(((int)fake.State + 1) % 4);
        }

        public void ToggleHand()
        {
            var fake = CameraFeedService.Instance != null ? CameraFeedService.Instance.Fake : null;
            if (fake != null) fake.HandVisible = !fake.HandVisible;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) OpenA();
                if (keyboard.digit2Key.wasPressedThisFrame) OpenB();
                if (keyboard.cKey.wasPressedThisFrame) NextCameraState();
                if (keyboard.hKey.wasPressedThisFrame) ToggleHand();
            }

            var stack = UIScreenStack.Instance;
            var fakeFeed = CameraFeedService.Instance != null ? CameraFeedService.Instance.Fake : null;
            statusText.text =
                $"Input thế giới: {(GameplayInput.Blocked ? "BỊ KHOÁ" : "mở")}   ·   " +
                $"Popup đang mở: {(stack != null ? stack.Count : 0)}   ·   " +
                $"Camera: {(fakeFeed != null ? fakeFeed.State.ToString() : "-")}, tay {(fakeFeed != null && fakeFeed.HandVisible ? "hiện" : "ẩn")}";
        }
    }
}
