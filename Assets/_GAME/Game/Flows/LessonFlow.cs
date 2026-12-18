using System;
using System.Collections.Generic;
using SignQuest.UI;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>
    /// "Learn a new sign": opens the lesson when a sign is not in the book yet, then continues. First-time reward
    /// +15 EXP +5 coin, and a <c>learn:{glyph}</c> event for quests.
    /// </summary>
    public sealed class LessonFlow : IDisposable
    {
        private readonly GameContext _ctx;
        private readonly LearnSignScreen _screen;
        private readonly PopupSignLink _link;

        public LessonFlow(GameContext ctx, LearnSignScreen screen)
        {
            _ctx = ctx;
            _screen = screen;
            Gate = new LearnSignGate(ctx.Progress, screen);
            Gate.Learned += OnLearned;
            _link = PopupSignLink.ForScreen(screen, ctx.Input, Targets, OnAttempt, OnLive);
        }

        public LearnSignGate Gate { get; }

        public LearnSignScreen Screen => _screen;

        /// <summary>Runs <paramref name="onReady"/> now if <paramref name="glyph"/> is in the book, else after the lesson.</summary>
        public void Require(string glyph, string context, Action onReady, Action onCancel = null)
        {
            Gate.Require(_ctx.Lesson(glyph), context, onReady, onCancel ?? (() => Toast.Show("Đã rời bài học")),
                _ctx.Input.Live.Fps);
        }

        public bool TryForce(bool correct)
        {
            if (!IsTop(_screen) || Gate.Current?.Lesson == null) return false;
            OnAttempt(_ctx.ForcedAttempt(Gate.Current.Lesson.Glyph, correct));
            return true;
        }

        public void Dispose() => _link.Dispose();

        internal static bool IsTop(UIScreen screen) =>
            screen != null && screen.IsOpen && UIScreenStack.Instance != null && UIScreenStack.Instance.Top == screen;

        private void OnLearned(SignLessonInfo lesson)
        {
            _ctx.Reward(15, 5, null);
            _ctx.Events.Raise("learn:" + lesson.Glyph);
        }

        private (SignKind kind, IReadOnlyList<string> targets) Targets()
        {
            var lesson = Gate.Current?.Lesson;
            return lesson == null ? (SignKind.Word, Array.Empty<string>()) : (lesson.Kind, new[] { lesson.Glyph });
        }

        private void OnAttempt(SignAttempt a)
        {
            var model = Gate.Current;
            var lesson = model?.Lesson;
            if (lesson != null) _ctx.Progress.Record(lesson.Glyph, a);
            if (model != null)
            {
                // Before LearnSign: the third right sign closes the popup; the stamp outlives it.
                int right = model.CorrectCount + (a.Result == AttemptResult.Ok ? 1 : 0);
                var fx = SignFxResult.From(a);
                fx.Sub = $"{Mathf.Min(right, model.RequiredCorrect)}/{model.RequiredCorrect}";
                fx.Learned = a.Result == AttemptResult.Ok && right >= model.RequiredCorrect;
                SignFx.Result(fx, _screen);
            }
            SignInputApply.LearnSign(Gate, a);
        }

        private void OnLive(SignLive live)
        {
            var model = Gate.Current;
            if (model == null || model.CameraFps == live.Fps) return;
            model.CameraFps = live.Fps;
            _screen.Refresh();
        }
    }
}
