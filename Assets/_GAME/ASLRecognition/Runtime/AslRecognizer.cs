using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;

namespace AslRecognition
{
    /// <summary>
    /// Facade for gameplay code: owns webcam, server process and backend, and raises
    /// <see cref="OnSignRecognized"/> for each stable sign. All events fire on the main thread.
    /// Words mode: each signed segment raises <see cref="OnWordSegment"/>; gameplay checks it against the
    /// expected word with <see cref="VerifyWord"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AslRecognizer : MonoBehaviour
    {
        [SerializeField] private AslSettings settings;
        [SerializeField] private AslMode initialMode = AslMode.Alphabet;
        [SerializeField] private bool autoStart = true;
        [Tooltip("Start without the webcam: the server starts, the camera opens on SetPaused(false).")]
        [SerializeField] private bool startPaused;

        public UnityEvent<string> onSignRecognizedLabel = new UnityEvent<string>();

        /// <summary>Alphabet: each stable letter. Words: free recognition, at most once per recording
        /// (see <see cref="AslWordSignFilter"/>) — can be wrong; gameplay should prefer <see cref="VerifyWord"/>.</summary>
        public event Action<AslSign> OnSignRecognized;
        /// <summary>Words: a score of the sign being recorded — early ones while signing (IsPartial), then the
        /// final one when the hands are lowered. Ignore further scores of a SegmentId once it was accepted.</summary>
        public event Action<AslWordSegment> OnWordSegment;
        public event Action<AslPrediction> OnPrediction;
        public event Action<AslConnectionState> OnStateChanged;
        public event Action<AslMode> OnModeChanged;
        public event Action<bool> OnPausedChanged;

        public AslMode Mode { get; private set; }
        public AslConnectionState State { get; private set; } = AslConnectionState.Stopped;
        public string StatusMessage { get; private set; } = "Stopped";
        public AslPrediction LatestPrediction { get; private set; }
        public AslHello Hello { get; private set; }
        public Texture CameraTexture => _webcam?.Texture;
        public bool CameraVerticallyMirrored => _webcam != null && _webcam.VerticallyMirrored;
        public float MeasuredFps { get; private set; }
        /// <summary>No frames are sent and the webcam is off; the server and the connection stay up.</summary>
        public bool Paused { get; private set; }
        /// <summary>Why the webcam could not be opened or stopped delivering frames; null while it works.
        /// The server keeps running; <see cref="SetPaused"/>(false) tries the webcam again.</summary>
        public string CameraError { get; private set; }
        /// <summary>From <see cref="SetMode"/> (or reopening the webcam) while connected until the first result
        /// of the current mode arrives.</summary>
        public bool ModeSwitchPending { get; private set; }
        /// <summary>Duration of the last <see cref="ModeSwitchPending"/> period; -1 before the first.</summary>
        public float LastModeSwitchSeconds { get; private set; } = -1f;

        // If HasFrame stays false for this long while Connected, report it instead of silently stalling.
        private const float NoFrameTimeoutSec = 5f;
        // Once the server printed its ready line it is already listening; connecting should be immediate.
        private const float ConnectAfterReadyTimeoutSec = 10f;

        private AslServerLauncher _launcher;
        private WebSocketAslBackend _backend;
        private WebcamFeed _webcam;
        private SignStabilizer _alphabetStabilizer;
        private AslWordSignFilter _wordFilter;
        private CancellationTokenSource _startCts;
        private float _nextSendTime;
        private int _fpsCount;
        private float _fpsWindowStart;
        private float _lastFrameTime;
        private float _modeSwitchStarted;
        private bool _frameRateCapped;
        private int _savedVSyncCount;
        private int _savedTargetFrameRate;

        private void Awake()
        {
            Mode = initialMode;
            Paused = startPaused;
        }

        private void OnEnable()
        {
            if (autoStart) StartRecognition();
        }

        private void OnDisable()
        {
            StopRecognition();
        }

        public void SetMode(AslMode mode)
        {
            if (mode == Mode) return;
            Mode = mode;
            _alphabetStabilizer?.Reset();
            _wordFilter?.Reset();
            LatestPrediction = null;
            _backend?.SetMode(mode);
            BeginModeSwitch();
            OnModeChanged?.Invoke(mode);
        }

        /// <summary>
        /// Paused: the webcam is released and no frames are sent, so the server idles; it stays connected, so
        /// resuming only waits for the webcam. Works in any <see cref="State"/>.
        /// </summary>
        public void SetPaused(bool paused)
        {
            if (paused)
            {
                if (Paused) return;
                Paused = true;
                CloseWebcam();
                CameraError = null;
                ModeSwitchPending = false;
                MeasuredFps = 0f;
                OnPausedChanged?.Invoke(true);
                return;
            }

            bool changed = Paused;
            Paused = false;
            // Stopped / Error: StartRecognition or Restart opens the webcam.
            if (_webcam == null && IsRunning) ReopenWebcam();
            if (changed) OnPausedChanged?.Invoke(false);
        }

        private bool IsRunning => State == AslConnectionState.Starting || State == AslConnectionState.Connecting ||
                                  State == AslConnectionState.Connected;

        private void ReopenWebcam()
        {
            if (!TryOpenWebcam(out var error))
            {
                CameraError = error;
                Debug.LogWarning("[ASL] " + error);
                return;
            }
            CameraError = null;
            _alphabetStabilizer?.Reset();
            _wordFilter?.Reset();
            LatestPrediction = null;
            _lastFrameTime = Time.unscaledTime;
            // Resending the mode resets the server's segmenter, so no recording spans the pause.
            _backend?.SetMode(Mode);
            BeginModeSwitch();
        }

        private void BeginModeSwitch()
        {
            ModeSwitchPending = State == AslConnectionState.Connected && !Paused;
            _modeSwitchStarted = Time.realtimeSinceStartup;
        }

        private bool TryOpenWebcam(out string error)
        {
            _webcam = new WebcamFeed();
            if (_webcam.TryStart(settings.cameraDeviceName, settings.requestedWidth, settings.requestedHeight,
                    settings.requestedFps, out error))
                return true;
            CloseWebcam();
            return false;
        }

        private void CloseWebcam()
        {
            _webcam?.Dispose();
            _webcam = null;
        }

        public void StartRecognition()
        {
            if (State == AslConnectionState.Starting || State == AslConnectionState.Connecting ||
                State == AslConnectionState.Connected)
                return;
            if (settings == null)
            {
                Fail("AslSettings is not assigned");
                return;
            }

            _alphabetStabilizer = new SignStabilizer(settings.alphabet);
            _wordFilter = new AslWordSignFilter(settings.wordsMinConfidence, settings.wordsEarlyMinConfidence);

            if (!Paused && !TryOpenWebcam(out var cameraError))
            {
                Fail(cameraError);
                return;
            }

            CapFrameRate();
            _startCts = new CancellationTokenSource();
            _ = StartServerAsync(_startCts.Token);
        }

        private void CapFrameRate()
        {
            // The Editor Game view does not follow QualitySettings.vSyncCount.
            int vSync = Application.isEditor ? 0 : QualitySettings.vSyncCount;
            var cap = UnityFrameRateCap.Decide(settings.maxUnityFps, vSync,
                Screen.currentResolution.refreshRateRatio.value);
            if (!cap.Apply) return;
            _savedVSyncCount = QualitySettings.vSyncCount;
            _savedTargetFrameRate = Application.targetFrameRate;
            QualitySettings.vSyncCount = cap.VSyncCount;
            Application.targetFrameRate = cap.TargetFrameRate;
            _frameRateCapped = true;
            Debug.Log($"[ASL] Unity frame rate capped at {cap.TargetFrameRate} fps while recognizing");
        }

        private void RestoreFrameRate()
        {
            if (!_frameRateCapped) return;
            QualitySettings.vSyncCount = _savedVSyncCount;
            Application.targetFrameRate = _savedTargetFrameRate;
            _frameRateCapped = false;
        }

        public void StopRecognition()
        {
            TearDown();
            SetState(AslConnectionState.Stopped, "Stopped");
        }

        public void Restart()
        {
            StopRecognition();
            StartRecognition();
        }

        // Runs on the main thread: awaits resume on Unity's synchronization context.
        private async Task StartServerAsync(CancellationToken ct)
        {
            try
            {
                SetState(AslConnectionState.Starting, "Starting model server...");
                _launcher = new AslServerLauncher();
                _launcher.Start(settings);

                float connectTimeout = settings.startupTimeoutSec;
                if (_launcher.ReportsStartupStage)
                {
                    // Importing mediapipe/onnxruntime takes seconds warm and can exceed 60s on a cold start
                    // (antivirus, busy CPU), so wait for the server's ready line instead of a fixed
                    // connect window. Only a dead process or the overall timeout ends the wait.
                    if (!await WaitForServerReadyAsync(ct)) return;
                    connectTimeout = ConnectAfterReadyTimeoutSec;
                }

                SetState(AslConnectionState.Connecting, "Connecting...");
                var uri = new Uri($"ws://127.0.0.1:{_launcher.Port}/");
                float deadline = Time.realtimeSinceStartup + connectTimeout;
                int attempt = 0;
                string lastConnectError = null;

                while (true)
                {
                    ct.ThrowIfCancellationRequested();
                    if (_launcher.HasExited)
                    {
                        Fail("Model server exited during startup (see Console)");
                        return;
                    }

                    var backend = new WebSocketAslBackend(settings.maxFramesInFlight);
                    if (await backend.TryConnectAsync(uri, ct))
                    {
                        if (ct.IsCancellationRequested)
                        {
                            backend.Dispose();
                            return;
                        }
                        _backend = backend;
                        break;
                    }
                    attempt++;
                    lastConnectError = backend.LastError;
                    backend.Dispose();
                    // Refused connections are expected while models load; log sparingly so real causes are visible.
                    if (attempt == 1 || attempt % 10 == 0)
                        Debug.Log($"[ASL] Connect attempt {attempt} to {uri} failed: {lastConnectError}");

                    if (Time.realtimeSinceStartup > deadline)
                    {
                        Fail($"Could not connect to model server within {connectTimeout:0}s " +
                             $"(last error: {lastConnectError})");
                        return;
                    }
                    await Task.Delay(500, ct);
                }

                _backend.SetMode(Mode);
                _fpsCount = 0;
                _fpsWindowStart = Time.unscaledTime;
                _lastFrameTime = Time.unscaledTime;
                SetState(AslConnectionState.Connected, "Connected");
            }
            catch (OperationCanceledException)
            {
                // StopRecognition() was called during startup.
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Fail(e.Message);
            }
        }

        // Returns false after calling Fail(). Throws OperationCanceledException if stopped meanwhile.
        private async Task<bool> WaitForServerReadyAsync(CancellationToken ct)
        {
            float started = Time.realtimeSinceStartup;
            float deadline = started + settings.startupTimeoutSec;
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                var stage = _launcher.Stage;
                if (stage == ServerStartupStage.Ready) return true;
                if (_launcher.HasExited)
                {
                    Fail("Model server exited during startup (see Console)");
                    return false;
                }
                if (Time.realtimeSinceStartup > deadline)
                {
                    Fail($"Model server did not finish starting within {settings.startupTimeoutSec:0}s " +
                         $"(last stage: {stage}, see [ASLServer] lines in Console)");
                    return false;
                }

                int elapsed = (int)(Time.realtimeSinceStartup - started);
                string step = stage == ServerStartupStage.WarmingUp ? "Warming up detectors"
                    : stage == ServerStartupStage.LoadingModels ? "Loading models"
                    : "Starting model server";
                SetState(AslConnectionState.Starting, $"{step}... {elapsed}s");
                await Task.Delay(250, ct);
            }
        }

        private void Update()
        {
            if (State != AslConnectionState.Connected) return;

            if (!_backend.IsConnected || _launcher.HasExited)
            {
                Fail(_backend.LastError ?? "Lost connection to model server");
                return;
            }
            if (_backend.SecondsAwaitingResult > settings.responseTimeoutSec)
            {
                Fail("Model server stopped responding");
                return;
            }

            while (_backend.TryDequeue(out var message))
                Handle(message);

            if (Paused || _webcam == null) return;
            _webcam.Poll();
            if (_webcam.HasFrame)
            {
                _lastFrameTime = Time.unscaledTime;
            }
            else if (Time.unscaledTime - _lastFrameTime > NoFrameTimeoutSec)
            {
                // A webcam problem, not a server one: keep the server, SetPaused(false) retries the webcam.
                CameraError = "Webcam is not delivering frames (in use by another app, or blocked in Windows camera privacy settings?)";
                Debug.LogWarning("[ASL] " + CameraError);
                CloseWebcam();
                return;
            }

            // Only new camera frames: resending one would count twice in the server's frame-based segmenter.
            if (_backend.CanSendFrame && Time.unscaledTime >= _nextSendTime && _webcam.HasNewFrame)
            {
                _backend.SendFrame(_webcam.EncodeJpeg(settings.jpegQuality));
                _nextSendTime = Time.unscaledTime + 1f / settings.targetSendFps;
            }
        }

        private void Handle(AslServerMessage message)
        {
            switch (message.Type)
            {
                case AslMessageType.Hello:
                    Hello = message.Hello;
                    if (Hello.Protocol != AslProtocol.Version)
                        Debug.LogWarning($"[ASL] Server protocol {Hello.Protocol}, client expects {AslProtocol.Version}");
                    break;
                case AslMessageType.Error:
                    Debug.LogWarning("[ASL] Server error: " + message.Error);
                    break;
                case AslMessageType.Result:
                    HandlePrediction(message.Prediction);
                    break;
            }
        }

        private void HandlePrediction(AslPrediction prediction)
        {
            if (prediction.Mode != Mode) return; // stale result from before SetMode

            if (ModeSwitchPending)
            {
                ModeSwitchPending = false;
                LastModeSwitchSeconds = Time.realtimeSinceStartup - _modeSwitchStarted;
                Debug.Log($"[ASL] Mode switch to {Mode}: {LastModeSwitchSeconds * 1000f:0} ms");
            }

            LatestPrediction = prediction;
            TrackFps();
            OnPrediction?.Invoke(prediction);

            if (Mode == AslMode.Words)
            {
                // The server's segmenter already turns the stream into discrete signs.
                var word = prediction.Word;
                if (word == null) return;
                OnWordSegment?.Invoke(word);
                if (_wordFilter.Push(word, Hello?.Words?.NoneLabel, out var wordLabel, out var wordConfidence))
                    RaiseSign(wordLabel, wordConfidence);
                return;
            }

            if (_alphabetStabilizer.Push(prediction.Label, prediction.Confidence, prediction.HandPresent,
                    out var label, out var confidence))
                RaiseSign(label, confidence);
        }

        private void RaiseSign(string label, float confidence)
        {
            OnSignRecognized?.Invoke(new AslSign(label, confidence, Mode, Time.time));
            onSignRecognizedLabel.Invoke(label);
        }

        /// <summary>
        /// Checks a Words score against the word the player was asked to sign. Final scores: top-3 + per-word
        /// calibrated threshold (≤ 2% false accepts on validation data). Early scores (IsPartial): the target must
        /// be the best label with probability ≥ <see cref="AslSettings.wordsEarlyAcceptProbability"/>.
        /// </summary>
        /// <exception cref="InvalidOperationException">Not connected to a protocol 2 server yet.</exception>
        /// <exception cref="ArgumentException"><paramref name="target"/> is not one of <see cref="AslHello.WordsLabels"/>.</exception>
        public AslWordVerification VerifyWord(string target, AslWordSegment segment)
        {
            if (segment == null) throw new ArgumentNullException(nameof(segment));
            if (Hello?.Words == null)
                throw new InvalidOperationException("Words calibration not received from the model server yet");
            return segment.IsPartial
                ? AslWordVerifier.VerifyEarly(target, segment.Logits, Hello.WordsLabels, Hello.Words,
                    settings.wordsEarlyAcceptProbability)
                : AslWordVerifier.Verify(target, segment.Logits, Hello.WordsLabels, Hello.Words);
        }

        private void TrackFps()
        {
            _fpsCount++;
            float elapsed = Time.unscaledTime - _fpsWindowStart;
            if (elapsed < 1f) return;
            MeasuredFps = _fpsCount / elapsed;
            _fpsCount = 0;
            _fpsWindowStart = Time.unscaledTime;
        }

        private void Fail(string message)
        {
            TearDown();
            Debug.LogError("[ASL] " + message);
            SetState(AslConnectionState.Error, message);
        }

        private void TearDown()
        {
            _startCts?.Cancel();
            _startCts?.Dispose();
            _startCts = null;
            _backend?.Dispose();
            _backend = null;
            _launcher?.Dispose();
            _launcher = null;
            CloseWebcam();
            CameraError = null;
            ModeSwitchPending = false;
            _alphabetStabilizer?.Reset();
            _wordFilter?.Reset();
            LatestPrediction = null;
            MeasuredFps = 0f;
            RestoreFrameRate();
        }

        private void SetState(AslConnectionState state, string message)
        {
            StatusMessage = message;
            if (State == state) return;
            State = state;
            OnStateChanged?.Invoke(state);
        }
    }
}
