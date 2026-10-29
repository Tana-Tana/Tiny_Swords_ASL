using System.Text;
using AslRecognition;
using TMPro;
using UnityEngine;

namespace SignQuest.UI.TestScenes
{
    /// <summary>UITest_LiveSign (F2): recognizer state, mode, pause, fps, mode-switch delay, owner, targets,
    /// live values and the last attempt with its c / s / v.</summary>
    public sealed class SignInputDebugPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text text;

        private readonly StringBuilder _sb = new StringBuilder();
        private SignInputService _service;
        private SignAttempt _last;
        private float _nextUpdate;

        private void OnEnable()
        {
            _service = SignInputService.Instance as SignInputService;
            if (_service != null) _service.AttemptCompleted += Remember;
        }

        private void OnDisable()
        {
            if (_service != null) _service.AttemptCompleted -= Remember;
        }

        private void Remember(SignAttempt attempt) => _last = attempt;

        private void Update()
        {
            if (Time.unscaledTime < _nextUpdate) return;
            _nextUpdate = Time.unscaledTime + 0.25f;
            if (_service == null)
            {
                OnEnable();
                text.text = "Chưa có SignInputService";
                return;
            }

            var r = _service.Recognizer;
            var live = _service.Live;
            _sb.Clear();
            _sb.Append("<b>SIGN INPUT</b>\n");
            if (r != null)
            {
                _sb.Append($"{r.State} · {r.Mode} · {(r.Paused ? "PAUSED (webcam off)" : "running")} · {r.MeasuredFps:0} fps\n");
                _sb.Append($"status: {r.StatusMessage}\n");
                if (r.CameraError != null) _sb.Append($"camera: {r.CameraError}\n");
                _sb.Append($"mode switch: {(r.ModeSwitchPending ? "pending" : r.LastModeSwitchSeconds < 0f ? "–" : $"{r.LastModeSwitchSeconds * 1000f:0} ms")}\n");
            }
            _sb.Append($"ready: {_service.Ready} · owner: {(_service.Owner == null ? "–" : "popup")} · free: {_service.FreeRecognition}\n");
            _sb.Append($"targets: {string.Join(", ", _service.Targets)}\n");
            _sb.Append($"live: hand {live.HandPresent} · signing {live.Signing} · seen {live.Seen} · hold {live.HoldSeconds:0.00}/{live.HoldRequired:0.0} · lead {live.LeadingChoice}\n");
            _sb.Append(_last == null ? "last: –" : $"last: {_last}");
            text.text = _sb.ToString();
        }
    }
}
