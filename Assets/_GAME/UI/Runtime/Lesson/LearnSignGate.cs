using System;

namespace SignQuest.UI
{
    /// <summary>
    /// "Learn it before using it" (UI_LAYOUT_SPEC §3.2–3.4): when a fight, chest or dialogue needs a sign that is not
    /// in the book yet, the lesson opens first. After <see cref="LearnSignModel.RequiredCorrect"/> right attempts
    /// the sign goes into the book, a toast says so, the lesson closes and the caller continues with the same sign.
    /// Leaving the lesson (Esc) cancels. Pure C# over <see cref="ILearnSignView"/>; call it on the main thread.
    /// </summary>
    public sealed class LearnSignGate
    {
        private readonly ISignBook _book;
        private readonly ILearnSignView _view;
        private readonly Action<ToastMessage> _toast;

        private LearnSignModel _model;
        private Action _onReady;
        private Action _onCancel;
        private bool _closingAfterLearning;

        public LearnSignGate(ISignBook book, ILearnSignView view, Action<ToastMessage> toast = null)
        {
            _book = book ?? throw new ArgumentNullException(nameof(book));
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _toast = toast ?? Toast.Show;
            _view.ViewClosed += OnViewClosed;
        }

        /// <summary>The lesson in progress, or null.</summary>
        public LearnSignModel Current => _model;

        /// <summary>Raised when a sign was learned (after it went into the book).</summary>
        public event Action<SignLessonInfo> Learned;

        /// <summary>
        /// Runs <paramref name="onReady"/> right away when the sign is in the book; otherwise opens the lesson and runs
        /// it once the sign is learned, or <paramref name="onCancel"/> if the player leaves.
        /// </summary>
        public void Require(SignLessonInfo lesson, string context, Action onReady, Action onCancel = null,
            int cameraFps = 0)
        {
            if (_book.Contains(lesson.Glyph))
            {
                onReady?.Invoke();
                return;
            }
            _onReady = onReady;
            _onCancel = onCancel;
            _model = new LearnSignModel { Context = context, Lesson = lesson, CameraFps = cameraFps };
            _view.Show(_model);
        }

        /// <summary>One attempt at the lesson's sign: <paramref name="correct"/> counts toward the dots.</summary>
        public void RecordAttempt(bool correct, int score, string feedback)
        {
            if (_model == null) return;
            if (correct) _model.CorrectCount++;
            _model.LastScore = score;
            _model.Feedback = feedback;
            if (!_model.IsLearned)
            {
                _view.Refresh();
                return;
            }

            var lesson = _model.Lesson;
            _book.Add(lesson.Glyph);
            _toast(new ToastMessage { Text = "Đã thêm vào Sổ", Glyph = lesson.Glyph, Meaning = Unquote(lesson.Meaning) });
            Learned?.Invoke(lesson);
            var onReady = _onReady;
            _closingAfterLearning = true;
            _view.Hide();
            _closingAfterLearning = false;
            Clear();
            onReady?.Invoke();
        }

        private void OnViewClosed()
        {
            if (_closingAfterLearning || _model == null) return;
            var onCancel = _onCancel;
            Clear();
            onCancel?.Invoke();
        }

        private void Clear()
        {
            _model = null;
            _onReady = null;
            _onCancel = null;
        }

        // The toast adds its own quotes around the meaning.
        private static string Unquote(string meaning) => meaning?.Trim('“', '”', '"');
    }
}
