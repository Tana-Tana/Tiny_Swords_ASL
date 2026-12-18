using System;
using System.Collections.Generic;

namespace SignQuest.Audio
{
    /// <summary>
    /// Keeps one-shots from piling up: the same key again within <see cref="SameKeyWindow"/> is dropped, a key plays at
    /// most <see cref="MaxPerKey"/> times at once, and a "soft" key (popup open/close, toast, reward) yields when another
    /// sound has played around it. A soft key is decided at the end of the frame (<see cref="Submit"/>, then
    /// <see cref="Flush"/>), so it also yields to a sound that comes later in the same frame (quest finished: only
    /// quest.complete). Only call it for keys that have a clip: a pass counts as played.
    /// </summary>
    public sealed class SfxGate
    {
        public const float SameKeyWindow = 0.06f;
        public const int MaxPerKey = 3;
        public const float SoftWindow = 0.1f;

        private static readonly HashSet<string> Soft = new HashSet<string>
        {
            SoundKeys.UiOpen, SoundKeys.UiClose, SoundKeys.UiToast, SoundKeys.QuestReward, SoundKeys.QuestStep,
        };

        private readonly Dictionary<string, float> _lastByKey = new Dictionary<string, float>();
        private float _lastAt = float.NegativeInfinity;
        private string _lastKey;
        private readonly List<string> _pending = new List<string>();
        private readonly List<string> _ready = new List<string>();

        public bool HasPending => _pending.Count > 0;

        public static bool IsSoft(string key) => key != null && Soft.Contains(key);

        public bool TryPass(string key, float now, int activeOfKey)
        {
            if (activeOfKey >= MaxPerKey) return false;
            if (_lastByKey.TryGetValue(key, out float last) && now - last < SameKeyWindow) return false;
            if (IsSoft(key) && _lastKey != key && now - _lastAt < SoftWindow) return false;
            _lastByKey[key] = now;
            _lastAt = now;
            _lastKey = key;
            return true;
        }

        /// <summary>Hard keys are decided now (true = play it); soft keys wait for <see cref="Flush"/> and return false.</summary>
        public bool Submit(string key, float now, int activeOfKey)
        {
            if (!IsSoft(key)) return TryPass(key, now, activeOfKey);
            if (!_pending.Contains(key)) _pending.Add(key);
            return false;
        }

        /// <summary>End of frame: the waiting soft keys that may still play, in the order they came. The list is reused.</summary>
        public IReadOnlyList<string> Flush(float now, Func<string, int> activeOf)
        {
            _ready.Clear();
            foreach (var key in _pending)
                if (TryPass(key, now, activeOf(key))) _ready.Add(key);
            _pending.Clear();
            return _ready;
        }

        public void Clear()
        {
            _pending.Clear();
            _lastByKey.Clear();
            _lastAt = float.NegativeInfinity;
            _lastKey = null;
        }
    }
}
