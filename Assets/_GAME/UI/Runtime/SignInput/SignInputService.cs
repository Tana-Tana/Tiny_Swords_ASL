using System;
using System.Collections.Generic;
using AslRecognition;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.UI
{
    /// <summary>
    /// <see cref="ISignInput"/> over <see cref="AslRecognizer"/>, on the SignInput prefab next to the recognizer and
    /// the <see cref="CameraFeedService"/>. Runs the recognizer only while someone expects a sign or the HUD camera
    /// shows (paused = webcam off), sets its mode from the expected sign's kind, turns results into attempts with
    /// <see cref="LetterAttemptTracker"/> / <see cref="WordAttemptTracker"/>, restarts it once by itself after a
    /// failure and on R. Lives for the whole session (DontDestroyOnLoad).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SignInputService : MonoBehaviour, ISignInput
    {
        private const string NoneLabel = "NONE";

        public static ISignInput Instance { get; private set; }

        [SerializeField] private SignInputTuning tuning = new SignInputTuning();
        [Tooltip("Found on this object or its children when empty.")]
        [SerializeField] private CameraFeedService feed;

        private AslRecognizer _recognizer;
        private LetterAttemptTracker _letters;
        private WordAttemptTracker _words;
        private RecognizerRetryPolicy _retry;
        private bool _autoRetryPending;
        private bool _verifyWarned;

        private object _owner;
        private SignKind _kind;
        private readonly List<string> _requested = new List<string>();
        private IReadOnlyList<string> _targets = Array.Empty<string>();
        /// <summary>For each target, its index in what the owner asked for (unknown signs are dropped).</summary>
        private readonly List<int> _targetIndices = new List<int>();
        private bool _filteredWithLabels;
        private bool _freeRecognition;
        private readonly SignLive _live = new SignLive();
        private readonly WebcamRetryPolicy _webcamRetry = new WebcamRetryPolicy();

        public SignInputTuning Tuning => tuning;
        public AslRecognizer Recognizer => _recognizer;
        public IReadOnlyList<string> Targets => _targets;

        public bool Ready => _recognizer != null && _recognizer.State == AslConnectionState.Connected &&
                             _recognizer.Hello != null && !_recognizer.Paused && _recognizer.CameraError == null &&
                             !_recognizer.ModeSwitchPending && feed != null && feed.Source != null && feed.Source.HasFrame;

        public SignLive Live => _live;
        public object Owner => _owner;

        public bool FreeRecognition
        {
            get => _freeRecognition;
            set => _freeRecognition = value;
        }

        public event Action<SignAttempt> AttemptCompleted;
        public event Action LiveChanged;
        public event Action<LastSignInfo> FreeSignRecognized;

        private void Awake()
        {
            if (Instance != null && !ReferenceEquals(Instance, this))
            {
                Debug.LogError($"[SignInput] Second SignInputService on '{name}', destroyed. Keep exactly one.", this);
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (transform.parent == null) DontDestroyOnLoad(gameObject);

            if (feed == null) feed = GetComponentInChildren<CameraFeedService>(true);
            _recognizer = feed != null && feed.Recognizer != null ? feed.Recognizer : GetComponentInChildren<AslRecognizer>(true);
            if (_recognizer == null) Debug.LogError("[SignInput] No AslRecognizer next to the SignInputService", this);

            _letters = new LetterAttemptTracker(tuning);
            _words = new WordAttemptTracker(tuning, Verify, NoneLabel);
            _retry = new RecognizerRetryPolicy(tuning.AutoRetryAfterConnectedSeconds);
        }

        private void OnEnable()
        {
            if (_recognizer == null) return;
            _recognizer.OnPrediction += HandlePrediction;
            _recognizer.OnSignRecognized += HandleSign;
            _recognizer.OnStateChanged += HandleState;
        }

        private void OnDisable()
        {
            if (_recognizer == null) return;
            _recognizer.OnPrediction -= HandlePrediction;
            _recognizer.OnSignRecognized -= HandleSign;
            _recognizer.OnStateChanged -= HandleState;
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(Instance, this)) Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode() => Instance = null;

        public void Expect(object owner, SignKind kind, IReadOnlyList<string> targets)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (ReferenceEquals(owner, _owner) && kind == _kind && SameTargets(targets)) return;
            _owner = owner;
            _kind = kind;
            _requested.Clear();
            if (targets != null) _requested.AddRange(targets);
            ApplyTargets();
        }

        public void Release(object owner)
        {
            if (owner == null || !ReferenceEquals(owner, _owner)) return;
            _owner = null;
            _requested.Clear();
            _targets = Array.Empty<string>();
            _targetIndices.Clear();
            _letters.SetTarget("");
            _words.SetTargets(_targets);
            SetNoTarget(false);
            RefreshLive();
        }

        /// <summary>The camera box's "Thử lại" / R: restart after a failure or reopen the webcam.</summary>
        public void Retry()
        {
            var source = feed != null ? feed.Source : null;
            if (source != null && source.CanRetry) source.Retry();
        }

        private void Update()
        {
            if (_recognizer == null) return;

            bool run = SignInputDemand.ShouldRun(_owner != null, _freeRecognition);
            if (_recognizer.Paused == run) _recognizer.SetPaused(!run);
            // The webcam was dropped (often a false alarm after a long frame, e.g. a scene reload): reopen it by itself.
            if (_webcamRetry.ShouldRetry(_recognizer.CameraError != null, run && !_recognizer.Paused, Time.unscaledTime))
            {
                Debug.Log("[SignInput] Reopening the webcam after: " + _recognizer.CameraError);
                _recognizer.SetPaused(false);
            }

            var mode = SignInputDemand.ModeFor(_owner != null, _kind);
            if (_recognizer.Mode != mode)
            {
                _recognizer.SetMode(mode);
                _letters.Reset();
                _words.Reset();
            }

            // Targets set before the server hello are checked again against its labels.
            if (_owner != null && !_filteredWithLabels && _recognizer.Hello != null) ApplyTargets();

            if (_autoRetryPending)
            {
                _autoRetryPending = false;
                Debug.Log("[SignInput] Auto retry after: " + _recognizer.StatusMessage);
                _recognizer.Restart();
            }

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame) Retry();
        }

        private void ApplyTargets()
        {
            var hello = _recognizer != null ? _recognizer.Hello : null;
            var labels = hello == null ? null : _kind == SignKind.Letter ? hello.AlphabetLabels : hello.WordsLabels;
            var rejected = new List<string>();
            var kept = SignTargets.Filter(_kind, _requested, labels, rejected, _targetIndices);
            _filteredWithLabels = labels != null;
            if (rejected.Count > 0)
                Debug.LogError($"[SignInput] Not recognizable ({_kind}): {string.Join(", ", rejected)}", this);
            if (_kind == SignKind.Letter && kept.Count > 1)
            {
                Debug.LogError($"[SignInput] Letters take one target, using {kept[0]} of {string.Join(", ", kept)}", this);
                kept = new[] { kept[0] };
                _targetIndices.RemoveRange(1, _targetIndices.Count - 1);
            }

            _targets = kept;
            _letters.SetTarget(_kind == SignKind.Letter && kept.Count > 0 ? kept[0] : "");
            _words.SetTargets(_kind == SignKind.Word ? kept : Array.Empty<string>());
            SetNoTarget(kept.Count == 0);
            RefreshLive();
        }

        private void HandlePrediction(AslPrediction prediction)
        {
            float now = Time.unscaledTime;
            SignAttempt attempt = null;
            bool expecting = _owner != null && _targets.Count > 0;
            if (prediction.Mode == AslMode.Alphabet)
            {
                var letter = _letters.Push(prediction, now);
                if (expecting && _kind == SignKind.Letter) attempt = letter;
            }
            else
            {
                var word = _words.Push(prediction, now);
                if (expecting && _kind == SignKind.Word) attempt = word;
            }

            RefreshLive();
            if (attempt == null) return;
            attempt.Owner = _owner;
            if (attempt.ChoiceIndex >= 0) attempt.ChoiceIndex = SignTargets.ToRequestedIndex(attempt.ChoiceIndex, _targetIndices);
            Debug.Log("[SignInput] " + attempt);
            AttemptCompleted?.Invoke(attempt);
        }

        private void HandleSign(AslSign sign)
        {
            if (_owner != null || !_freeRecognition || sign.Mode != AslMode.Words) return;
            FreeSignRecognized?.Invoke(new LastSignInfo { Glyph = sign.Label, Score = SignScorer.FreeScore(sign.Confidence, tuning) });
        }

        private void HandleState(AslConnectionState state)
        {
            float now = Time.unscaledTime;
            if (state == AslConnectionState.Connected) _retry.OnConnected(now);
            else if (state == AslConnectionState.Error && _retry.ShouldAutoRetry(now)) _autoRetryPending = true;
            if (state != AslConnectionState.Connected)
            {
                _letters.Reset();
                _words.Reset();
            }
            RefreshLive();
        }

        private AslWordVerification Verify(string target, AslWordSegment segment)
        {
            if (_recognizer == null || _recognizer.Hello?.Words == null) return default;
            try
            {
                return _recognizer.VerifyWord(target, segment);
            }
            catch (ArgumentException e)
            {
                if (!_verifyWarned) Debug.LogError("[SignInput] " + e.Message, this);
                _verifyWarned = true;
                return default;
            }
        }

        private void RefreshLive()
        {
            var source = _recognizer != null && _recognizer.Mode == AslMode.Alphabet ? _letters.Live : _words.Live;
            _live.HandPresent = source.HandPresent;
            _live.Signing = source.Signing;
            _live.Seen = source.Seen;
            _live.HoldSeconds = source.HoldSeconds;
            _live.HoldRequired = source.HoldRequired;
            _live.LeadingChoice = source.LeadingChoice;
            _live.Preparing = _recognizer != null && _recognizer.ModeSwitchPending;
            _live.Fps = _recognizer != null ? Mathf.RoundToInt(_recognizer.MeasuredFps) : 0;
            LiveChanged?.Invoke();
        }

        private void SetNoTarget(bool noTarget)
        {
            if (feed != null && feed.Source is RecognizerFeedSource source) source.NoTarget = noTarget;
        }

        private bool SameTargets(IReadOnlyList<string> targets)
        {
            int count = targets?.Count ?? 0;
            if (count != _requested.Count) return false;
            for (int i = 0; i < count; i++)
                if (!string.Equals(targets[i]?.Trim(), _requested[i]?.Trim(), StringComparison.OrdinalIgnoreCase))
                    return false;
            return true;
        }
    }
}
