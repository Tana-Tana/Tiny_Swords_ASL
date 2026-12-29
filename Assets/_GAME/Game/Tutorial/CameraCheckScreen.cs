using System;
using SignQuest.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SignQuest.Game
{
    /// <summary>
    /// T0: the camera check before the first word of the game. The camera picture, three checks that light up (camera,
    /// face and shoulders, open hand held still) and a tip for the first one still missing. Esc does not close it; Enter
    /// or the button starts once everything passed. Without a camera, K after a while goes on with the keyboard.
    /// </summary>
    public sealed class CameraCheckScreen : UIScreen<CameraCheck>
    {
        private static readonly Color Pending = new Color(0.55f, 0.52f, 0.47f);
        private static readonly Color Done = new Color(0.36f, 0.66f, 0.3f);

        [SerializeField] private Image[] dots = new Image[3];
        [SerializeField] private TMP_Text[] labels = new TMP_Text[3];
        [SerializeField] private Image holdFill;
        [SerializeField] private TMP_Text tip;
        [SerializeField] private Button start;
        [SerializeField] private TMP_Text startLabel;
        [SerializeField] private TMP_Text fallback;

        private static readonly string[] Checks =
        {
            "Camera đã bật",
            "Thấy mặt và hai vai trong khung",
            "Xoè một bàn tay, giữ yên 1 giây",
        };

        /// <summary>Start pressed after every check passed.</summary>
        public event Action StartRequested;
        /// <summary>K while the keyboard fallback is offered.</summary>
        public event Action KeyboardRequested;

        private bool _fallbackShown;

        /// <summary>Offers "no camera? K to go on with the keyboard".</summary>
        public bool FallbackShown
        {
            get => _fallbackShown;
            set
            {
                _fallbackShown = value;
                if (fallback != null) fallback.gameObject.SetActive(value);
            }
        }

        public override void OnEscape()
        {
        }

        private void Awake() => start.onClick.AddListener(RequestStart);

        protected override void OnOpened() => FallbackShown = false;

        protected override void Render(CameraCheck check)
        {
            bool[] passed = { check.CameraOn, check.BodyInFrame, check.HandHeld };
            for (int i = 0; i < Checks.Length; i++)
            {
                if (dots[i] != null) dots[i].color = passed[i] ? Done : Pending;
                if (labels[i] != null)
                    labels[i].text = i == 1 && check.BodySkipped ? Checks[i] + " (bỏ qua: máy không gửi dáng người)" : Checks[i];
            }
            if (holdFill != null) holdFill.fillAmount = check.HoldProgress;
            tip.text = !check.CameraOn ? "Đang mở webcam… Nếu lâu quá, bấm R để thử lại."
                : !check.BodyInFrame ? "Ngồi lùi lại một chút, khoảng 1 m, để thấy cả đầu và hai vai."
                : !check.HandHeld ? "Đưa một bàn tay lên trước ngực, xoè ra và giữ yên. Đủ sáng thì nhận nhanh hơn."
                : "Tốt lắm! Camera đã sẵn sàng.";
            start.interactable = check.Passed;
            startLabel.text = check.Passed ? "Bắt đầu" : "Đang kiểm tra…";
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !IsOpen) return;
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
                RequestStart();
            if (_fallbackShown && keyboard.kKey.wasPressedThisFrame) KeyboardRequested?.Invoke();
        }

        private void RequestStart()
        {
            if (IsOpen && Model != null && Model.Passed) StartRequested?.Invoke();
        }
    }
}
