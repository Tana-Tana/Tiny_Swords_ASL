using System;
using SignQuest.UI;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>
    /// Runs the T0 camera check: the recognizer listens for words (the mode that sends the pose) with no target, the
    /// screen fills in as the checks pass, and the start raises <see cref="EventId"/> (M01's first step).
    /// </summary>
    public sealed class CameraCheckFlow
    {
        /// <summary>Raised when the check is done; also the save flag "done:camera:ok".</summary>
        public const string EventId = "camera:ok";
        /// <summary>After this long the screen offers to go on without a camera (keyboard, F5/F6).</summary>
        public const float FallbackAfterSeconds = 12f;

        private readonly GameContext _ctx;
        private readonly CameraCheckScreen _screen;
        private CameraCheck _check;
        private float _elapsed;
        private Action _onDone;

        public CameraCheckFlow(GameContext ctx, CameraCheckScreen screen)
        {
            _ctx = ctx;
            _screen = screen;
            screen.StartRequested += () => Finish(false);
            screen.KeyboardRequested += () => Finish(true);
        }

        public bool IsRunning => _check != null;

        public void Run(Action onDone)
        {
            if (_screen == null)
            {
                Pass();
                onDone?.Invoke();
                return;
            }
            _check = new CameraCheck();
            _elapsed = 0f;
            _onDone = onDone;
            _ctx.Source = "camera-check";
            _ctx.Input.Expect(this, SignKind.Word, Array.Empty<string>());
            _screen.Show(_check);
        }

        public void Tick(float unscaledDeltaTime)
        {
            if (_check == null) return;
            _elapsed += unscaledDeltaTime;
            var live = _ctx.Input.Live;
            var recognizer = (_ctx.Input as SignInputService)?.Recognizer;
            bool frames = _ctx.Input.Ready && !live.Preparing;
            _check.Update(unscaledDeltaTime, frames, recognizer != null ? recognizer.LatestPrediction?.Pose : null, live.HandPresent);
            if (!_screen.FallbackShown && _elapsed >= FallbackAfterSeconds && !_check.Passed) _screen.FallbackShown = true;
            _screen.Refresh();
        }

        /// <summary>F5 on stage: the check passes at once.</summary>
        public bool TryForce(bool correct)
        {
            if (_check == null || !correct) return false;
            Finish(true);
            return true;
        }

        private void Finish(bool withoutCamera)
        {
            if (_check == null) return;
            _check = null;
            _ctx.Input.Release(this);
            if (withoutCamera) Debug.Log("[Game] Camera check skipped: playing with the keyboard (F5 / F6)");
            if (_screen.IsOpen) _screen.Hide();
            Pass();
            var done = _onDone;
            _onDone = null;
            done?.Invoke();
        }

        private void Pass()
        {
            _ctx.Progress.Flags.Add(Interactable.DoneFlag(EventId));
            _ctx.Events.Raise(EventId);
            _ctx.RefreshHud();
        }
    }
}
