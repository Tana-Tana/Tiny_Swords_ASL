using System.Collections.Generic;

namespace SignQuest.Audio
{
    /// <summary>
    /// Background music by context: the top layer plays; when it ends the one below comes back. Push and Pop always
    /// add/remove a layer (so they stay balanced) and return whether the playing key changed.
    /// </summary>
    public sealed class MusicStack
    {
        private readonly List<string> _layers = new List<string>();

        public string Top => _layers.Count > 0 ? _layers[_layers.Count - 1] : null;

        /// <summary>Drops every layer and starts again from <paramref name="baseKey"/>.</summary>
        public bool Reset(string baseKey)
        {
            string before = Top;
            _layers.Clear();
            if (!string.IsNullOrEmpty(baseKey)) _layers.Add(baseKey);
            return Top != before;
        }

        public bool Push(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            string before = Top;
            _layers.Add(key);
            return Top != before;
        }

        /// <summary>Removes the topmost layer with this key, even if it is not on top.</summary>
        public bool Pop(string key)
        {
            int i = _layers.LastIndexOf(key);
            if (i < 0) return false;
            string before = Top;
            _layers.RemoveAt(i);
            return Top != before;
        }
    }
}
