using System.Collections.Generic;

namespace SignQuest.UI
{
    /// <summary>
    /// Rewards waiting to fly, one at a time and in order. While anything waits or flies the HUD shows
    /// <see cref="Shown"/> instead of the live numbers, so it never jumps ahead of the pieces.
    /// </summary>
    public sealed class RewardQueue
    {
        private readonly Queue<RewardFxRequest> _pending = new Queue<RewardFxRequest>();

        public RewardFxRequest Current { get; private set; }
        public int Pending => _pending.Count;
        /// <summary>What the HUD shows now; null when nothing waits or flies (the HUD shows the live numbers).</summary>
        public RewardStats? Shown { get; private set; }

        /// <summary>Queues <paramref name="r"/>; an empty reward is done at once and never queued.</summary>
        public void Enqueue(RewardFxRequest r)
        {
            if (r == null) return;
            if (r.IsEmpty)
            {
                r.Done?.Invoke();
                return;
            }
            if (Current == null && _pending.Count == 0) Shown = r.Before;
            _pending.Enqueue(r);
        }

        /// <summary>Starts the next reward when nothing flies and <paramref name="canStart"/>; returns it or null.</summary>
        public RewardFxRequest TryStart(bool canStart)
        {
            if (!canStart || Current != null || _pending.Count == 0) return null;
            Current = _pending.Dequeue();
            Shown = Current.Before;
            return Current;
        }

        public void SetShown(RewardStats s) => Shown = s;

        /// <summary>The flying reward is done: its callback runs once, the HUD moves on to the next one's start.</summary>
        public void Finish()
        {
            var done = Current;
            if (done == null) return;
            Current = null;
            Shown = _pending.Count > 0 ? _pending.Peek().Before : (RewardStats?)null;
            done.Done?.Invoke();
        }

        /// <summary>Drops everything: every callback runs once, in order, and the HUD shows the live numbers.</summary>
        public void Clear()
        {
            Finish();
            while (_pending.Count > 0)
            {
                var r = _pending.Dequeue();
                r.Done?.Invoke();
            }
            Shown = null;
        }
    }
}
