using System;
using System.Collections.Generic;

namespace SignQuest.UI
{
    /// <summary>
    /// Connects one popup to <see cref="ISignInput"/>: while the popup is active (open and on top of the stack) it
    /// expects the popup's signs and forwards attempts and live updates to it; otherwise it lets go, so a lesson
    /// opened over a dialogue takes the signs and the dialogue gets them back when the lesson closes. The popup's
    /// presenter owns it and calls <see cref="Sync"/> after changing what it expects (e.g. the next practice turn).
    /// </summary>
    public sealed class PopupSignLink : IDisposable
    {
        private readonly ISignInput _input;
        private readonly Func<bool> _isActive;
        private readonly Func<(SignKind kind, IReadOnlyList<string> targets)> _targets;
        private readonly Action<SignAttempt> _onAttempt;
        private readonly Action<SignLive> _onLive;
        private Action _unhook;

        public PopupSignLink(ISignInput input, Func<bool> isActive,
            Func<(SignKind kind, IReadOnlyList<string> targets)> targets, Action<SignAttempt> onAttempt,
            Action<SignLive> onLive)
        {
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _isActive = isActive ?? throw new ArgumentNullException(nameof(isActive));
            _targets = targets ?? throw new ArgumentNullException(nameof(targets));
            _onAttempt = onAttempt;
            _onLive = onLive;
            _input.AttemptCompleted += HandleAttempt;
            _input.LiveChanged += HandleLive;
        }

        /// <summary>
        /// A link that is active while <paramref name="screen"/> is open and the top of the
        /// <see cref="UIScreenStack"/>, and syncs itself when the stack or the screen changes.
        /// </summary>
        public static PopupSignLink ForScreen(UIScreen screen, ISignInput input,
            Func<(SignKind kind, IReadOnlyList<string> targets)> targets, Action<SignAttempt> onAttempt,
            Action<SignLive> onLive)
        {
            if (screen == null) throw new ArgumentNullException(nameof(screen));
            var stack = UIScreenStack.Instance;
            var link = new PopupSignLink(input,
                () => screen != null && screen.IsOpen && stack != null && stack.Top == screen,
                targets, onAttempt, onLive);
            Action sync = link.Sync;
            Action<UIScreen> syncScreen = _ => link.Sync();
            if (stack != null) stack.Changed += sync;
            screen.Opened += syncScreen;
            screen.Closed += syncScreen;
            link._unhook = () =>
            {
                if (stack != null) stack.Changed -= sync;
                if (screen != null)
                {
                    screen.Opened -= syncScreen;
                    screen.Closed -= syncScreen;
                }
            };
            link.Sync();
            return link;
        }

        public bool IsOwner => ReferenceEquals(_input.Owner, this);

        public void Sync()
        {
            if (_isActive())
            {
                var (kind, targets) = _targets();
                _input.Expect(this, kind, targets);
            }
            else
            {
                _input.Release(this);
            }
        }

        public void Dispose()
        {
            _unhook?.Invoke();
            _unhook = null;
            _input.AttemptCompleted -= HandleAttempt;
            _input.LiveChanged -= HandleLive;
            _input.Release(this);
        }

        // By the attempt's owner, not the current one: a handler earlier in the event may already have closed its
        // popup and handed the input to the popup under it.
        private void HandleAttempt(SignAttempt attempt)
        {
            if (ReferenceEquals(attempt.Owner, this)) _onAttempt?.Invoke(attempt);
        }

        private void HandleLive()
        {
            if (IsOwner) _onLive?.Invoke(_input.Live);
        }
    }
}
