using System;
using System.Collections.Generic;

namespace AslRecognition
{
    /// <summary>
    /// Tracks frames sent to the server that have no result yet. The server answers frames in order, so
    /// each result completes the oldest one. Allowing 2 in flight lets the server start the next frame as
    /// soon as it finishes one, instead of idling while Unity encodes and sends. Thread-safe.
    /// </summary>
    public sealed class AslFrameFlow
    {
        private readonly int _maxInFlight;
        private readonly LinkedList<double> _sentAt = new LinkedList<double>();
        private readonly object _lock = new object();

        public AslFrameFlow(int maxInFlight)
        {
            if (maxInFlight < 1) throw new ArgumentOutOfRangeException(nameof(maxInFlight), "must be >= 1");
            _maxInFlight = maxInFlight;
        }

        public int InFlight
        {
            get { lock (_lock) return _sentAt.Count; }
        }

        public bool CanBegin
        {
            get { lock (_lock) return _sentAt.Count < _maxInFlight; }
        }

        /// <summary>Reserves a slot for a frame sent at <paramref name="nowSeconds"/>; false if all are taken.</summary>
        public bool TryBegin(double nowSeconds)
        {
            lock (_lock)
            {
                if (_sentAt.Count >= _maxInFlight) return false;
                _sentAt.AddLast(nowSeconds);
                return true;
            }
        }

        /// <summary>A result arrived: frees the oldest frame.</summary>
        public void Complete()
        {
            lock (_lock)
                if (_sentAt.Count > 0) _sentAt.RemoveFirst();
        }

        /// <summary>The newest frame was never sent (send failed): frees it.</summary>
        public void Abort()
        {
            lock (_lock)
                if (_sentAt.Count > 0) _sentAt.RemoveLast();
        }

        public void Reset()
        {
            lock (_lock) _sentAt.Clear();
        }

        /// <summary>How long the oldest unanswered frame has been waiting; 0 if none.</summary>
        public double OldestAgeSeconds(double nowSeconds)
        {
            lock (_lock) return _sentAt.Count > 0 ? nowSeconds - _sentAt.First.Value : 0.0;
        }
    }
}
