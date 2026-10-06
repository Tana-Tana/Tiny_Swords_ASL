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
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AslRecognizer : MonoBehaviour
    {
        [SerializeField] private AslSettings settings;
        [SerializeField] private AslMode initialMode = AslMode.Alphabet;
        [SerializeField] private bool autoStart = true;

        public UnityEvent<string> onSignRecognizedLabel = new UnityEvent<string>();

        public event Action<AslSign> OnSignRecognized;
        public event Action<AslPrediction> OnPrediction;
        public event Action<AslConnectionState> OnStateChanged;
        public event Action<AslMode> OnModeChanged;

        public AslMode Mode { get; private set; }
        public AslConnectionState State { get; private set; } = AslConnectionState.Stopped;
        public string StatusMessage { get; private set; } = "Stopped";
        public AslPrediction LatestPrediction { get; private set; }
        public AslHello Hello { get; private set; }
        public Texture CameraTexture => _webcam?.Texture;
        public bool CameraVerticallyMirrored => _webcam != null && _webcam.VerticallyMirrored;
        public float MeasuredFps { get; private set; }

        // If HasFrame stays false for this long while Connected, report it instead of silently stalling.
        private const float NoFrameTimeoutSec = 5f;
        // Once the server printed its ready line it is already listening; connecting should be immediate.
        private const float ConnectAfterReadyTimeoutSec = 10f;

        private AslServerLauncher _launcher;
        private WebSocketAslBackend _backend;
        private WebcamFeed _webcam;
        private SignStabilizer _alphabetStabilizer;
        private SignStabilizer _wordsStabilizer;
        private CancellationTokenSource _startCts;
        private float _nextSendTime;
        private int _fpsCount;
        private float _fpsWindowStart;
        private float _lastFrameTime;

        private void Awake()
        {
            Mode = initialMode;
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
            _wordsStabilizer?.Reset();
            LatestPrediction = null;
            _backend?.SetMode(mode);
            OnModeChanged?.Invoke(mode);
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
            _wordsStabilizer = new SignStabilizer(settings.words);

            _webcam = new WebcamFeed();
            if (!_webcam.TryStart(settings.cameraDeviceName, settings.requestedWidth, settings.requestedHeight,
                    settings.requestedFps, out var cameraError))
            {
                Fail(cameraError);
                return;
            }

            _startCts = new CancellationTokenSource();
            _ = StartServerAsync(_startCts.Token);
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
                    // Importing mediapipe/keras/torch takes ~10s warm and can exceed 60s on a cold start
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

                    var backend = new WebSocketAslBackend();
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
                string step = stage == ServerStartupStage.LoadingModels ? "Loading models" : "Starting model server";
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

            if (_webcam.HasFrame)
            {
                _lastFrameTime = Time.unscaledTime;
            }
            else if (Time.unscaledTime - _lastFrameTime > NoFrameTimeoutSec)
            {
                Fail("Webcam is not delivering frames (in use by another app, or blocked in Windows camera privacy settings?)");
                return;
            }

            if (!_backend.IsAwaitingResult && Time.unscaledTime >= _nextSendTime && _webcam.HasFrame)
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

            LatestPrediction = prediction;
            TrackFps();
            OnPrediction?.Invoke(prediction);

            var stabilizer = Mode == AslMode.Alphabet ? _alphabetStabilizer : _wordsStabilizer;
            if (!stabilizer.Push(prediction.Label, prediction.Confidence, prediction.HandPresent,
                    out var label, out var confidence))
                return;

            var sign = new AslSign(label, confidence, Mode, Time.time);
            OnSignRecognized?.Invoke(sign);
            onSignRecognizedLabel.Invoke(label);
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
            _webcam?.Dispose();
            _webcam = null;
            _alphabetStabilizer?.Reset();
            _wordsStabilizer?.Reset();
            LatestPrediction = null;
            MeasuredFps = 0f;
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
