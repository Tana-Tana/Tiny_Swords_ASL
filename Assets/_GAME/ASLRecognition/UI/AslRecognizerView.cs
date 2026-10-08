using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AslRecognition
{
    /// <summary>Binds the prefab UI to an <see cref="AslRecognizer"/>. Pure presentation.</summary>
    public sealed class AslRecognizerView : MonoBehaviour
    {
        private static readonly Color ConnectedColor = new Color(0.2f, 0.85f, 0.35f);
        private static readonly Color BusyColor = new Color(1f, 0.75f, 0.1f);
        private static readonly Color ErrorColor = new Color(0.95f, 0.25f, 0.25f);
        private static readonly Color StoppedColor = new Color(0.55f, 0.55f, 0.55f);
        private static readonly Color SelectedTabColor = new Color(0.25f, 0.5f, 0.95f);
        private static readonly Color IdleTabColor = new Color(0.25f, 0.25f, 0.28f);

        [SerializeField] private AslRecognizer recognizer;
        [SerializeField] private GameObject panel;
        [SerializeField] private RawImage cameraView;
        [SerializeField] private AspectRatioFitter cameraAspect;
        [SerializeField] private LandmarkOverlay overlay;
        [SerializeField] private Image statusDot;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text predictionText;
        [SerializeField] private Button alphabetButton;
        [SerializeField] private Button wordsButton;
        [SerializeField] private RectTransform historyContent;
        [SerializeField] private TMP_Text historyItemTemplate;
        [SerializeField] private Button retryButton;
        [SerializeField, Min(1)] private int maxHistory = 20;

        private const string WordsHint = "Raise your hands, sign one word, then lower them";

        private readonly Queue<TMP_Text> _historyItems = new Queue<TMP_Text>();
        private string _lastWordText;
        private string _earlyWordText;

        public void SetPanelVisible(bool visible) => panel.SetActive(visible);

        private void OnEnable()
        {
            recognizer.OnPrediction += HandlePrediction;
            recognizer.OnSignRecognized += HandleSign;
            recognizer.OnStateChanged += HandleState;
            recognizer.OnModeChanged += HandleMode;
            alphabetButton.onClick.AddListener(SelectAlphabet);
            wordsButton.onClick.AddListener(SelectWords);
            retryButton.onClick.AddListener(recognizer.Restart);
            historyItemTemplate.gameObject.SetActive(false);
            HandleState(recognizer.State);
            HandleMode(recognizer.Mode);
        }

        private void OnDisable()
        {
            recognizer.OnPrediction -= HandlePrediction;
            recognizer.OnSignRecognized -= HandleSign;
            recognizer.OnStateChanged -= HandleState;
            recognizer.OnModeChanged -= HandleMode;
            alphabetButton.onClick.RemoveListener(SelectAlphabet);
            wordsButton.onClick.RemoveListener(SelectWords);
            retryButton.onClick.RemoveListener(recognizer.Restart);
        }

        private void SelectAlphabet() => recognizer.SetMode(AslMode.Alphabet);
        private void SelectWords() => recognizer.SetMode(AslMode.Words);

        private void LateUpdate()
        {
            var texture = recognizer.CameraTexture;
            if (cameraView.texture != texture) cameraView.texture = texture;
            cameraView.enabled = texture != null;
            if (texture != null && texture.width > 16)
            {
                cameraAspect.aspectRatio = (float)texture.width / texture.height;
                // Mirror horizontally (selfie view); also flip vertically if the driver delivers upside-down.
                cameraView.uvRect = recognizer.CameraVerticallyMirrored
                    ? new Rect(1f, 1f, -1f, -1f)
                    : new Rect(1f, 0f, -1f, 1f);
            }

            if (recognizer.State == AslConnectionState.Connected)
            {
                float latency = recognizer.LatestPrediction?.LatencyMs ?? 0f;
                // Invariant formatting: OS locale (e.g. vi-VN) must not change these strings.
                statusText.text = FormattableString.Invariant($"Connected  {recognizer.MeasuredFps:0} fps  {latency:0} ms");
            }
            else if (recognizer.State == AslConnectionState.Starting || recognizer.State == AslConnectionState.Connecting)
            {
                // The startup message changes (stage, elapsed seconds) without a state change event.
                statusText.text = recognizer.StatusMessage;
            }
        }

        private void HandlePrediction(AslPrediction p)
        {
            overlay.Show(p);
            if (p.Mode == AslMode.Words)
                predictionText.text = DescribeWords(p);
            else if (!p.HandPresent)
                predictionText.text = "No hand";
            else
                predictionText.text = FormattableString.Invariant($"{p.Label}  {p.Confidence:P0}");
        }

        private string DescribeWords(AslPrediction p)
        {
            if (p.Word != null && p.Word.IsPartial)
                _earlyWordText = p.Word.Best.ToString();
            else if (p.Word != null)
                _lastWordText = string.Join("   ", p.Word.Top.Select(c => FormattableString.Invariant($"{c.Label} {c.Probability:P0}")));
            if (!p.SegmentActive)
                _earlyWordText = null;
            if (p.SegmentActive)
                return FormattableString.Invariant(
                    $"Signing... {p.BufferFill}/{recognizer.Hello?.Words?.MaxSegmentFrames ?? 64}   {_earlyWordText}");
            return _lastWordText ?? WordsHint;
        }

        private void HandleSign(AslSign sign)
        {
            var item = Instantiate(historyItemTemplate, historyContent);
            item.gameObject.SetActive(true);
            item.text = FormattableString.Invariant($"{sign.Label}   {sign.Confidence:P0}   {DateTime.Now:HH:mm:ss}");
            item.transform.SetAsFirstSibling();
            _historyItems.Enqueue(item);
            while (_historyItems.Count > maxHistory)
                Destroy(_historyItems.Dequeue().gameObject);
        }

        private void HandleState(AslConnectionState state)
        {
            statusText.text = recognizer.StatusMessage;
            retryButton.gameObject.SetActive(state == AslConnectionState.Error);
            switch (state)
            {
                case AslConnectionState.Connected: statusDot.color = ConnectedColor; break;
                case AslConnectionState.Starting:
                case AslConnectionState.Connecting: statusDot.color = BusyColor; break;
                case AslConnectionState.Error: statusDot.color = ErrorColor; break;
                default: statusDot.color = StoppedColor; break;
            }

            if (state != AslConnectionState.Connected)
            {
                overlay.Show(null);
                predictionText.text = "...";
            }
        }

        private void HandleMode(AslMode mode)
        {
            ((Image)alphabetButton.targetGraphic).color = mode == AslMode.Alphabet ? SelectedTabColor : IdleTabColor;
            ((Image)wordsButton.targetGraphic).color = mode == AslMode.Words ? SelectedTabColor : IdleTabColor;
            overlay.Show(null);
            _lastWordText = _earlyWordText = null;
            predictionText.text = mode == AslMode.Words ? WordsHint : "...";
        }
    }
}
