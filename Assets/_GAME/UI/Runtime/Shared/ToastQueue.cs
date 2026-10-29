using System.Collections.Generic;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>One toast, e.g. "Đã thêm vào Sổ" + HUNGRY + “đói”. Empty parts are hidden.</summary>
    public sealed class ToastMessage
    {
        public const float DefaultSeconds = 2.5f;

        public string Text;
        /// <summary>Sign name, drawn in the pixel font.</summary>
        public string Glyph;
        /// <summary>Vietnamese meaning, shown in quotes.</summary>
        public string Meaning;
        /// <summary>Time on screen in unscaled seconds, fades included.</summary>
        public float Seconds = DefaultSeconds;
    }

    /// <summary>
    /// Toasts shown one after another, each for its <see cref="ToastMessage.Seconds"/>. Pure C# so the timing can
    /// be tested; <see cref="Toast"/> feeds it unscaled time.
    /// </summary>
    public sealed class ToastQueue
    {
        public const float FadeSeconds = 0.2f;

        private readonly Queue<ToastMessage> _pending = new Queue<ToastMessage>();
        private float _shownAt;

        public ToastMessage Current { get; private set; }
        public int PendingCount => _pending.Count;

        public void Enqueue(ToastMessage message)
        {
            if (message != null) _pending.Enqueue(message);
        }

        public void Clear()
        {
            _pending.Clear();
            Current = null;
        }

        /// <summary>Advances to <paramref name="now"/>. Returns true when <see cref="Current"/> changed.</summary>
        public bool Tick(float now)
        {
            var before = Current;
            if (Current != null && now - _shownAt >= Current.Seconds) Current = null;
            if (Current == null && _pending.Count > 0)
            {
                Current = _pending.Dequeue();
                _shownAt = now;
            }
            return Current != before;
        }

        /// <summary>Opacity of <see cref="Current"/>: fades in, holds, fades out before its time is up.</summary>
        public float Alpha(float now)
        {
            if (Current == null) return 0f;
            float elapsed = now - _shownAt;
            float fade = Mathf.Min(FadeSeconds, Current.Seconds * 0.5f);
            if (fade <= 0f) return 1f;
            float fadeIn = elapsed / fade;
            float fadeOut = (Current.Seconds - elapsed) / fade;
            return Mathf.Clamp01(Mathf.Min(fadeIn, fadeOut));
        }
    }
}
