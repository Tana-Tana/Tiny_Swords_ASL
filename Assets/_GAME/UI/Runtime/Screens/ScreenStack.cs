using System.Collections.Generic;

namespace SignQuest.UI
{
    /// <summary>Order of open popups, topmost last. Pure C# so the rules can be tested without Unity.</summary>
    public sealed class ScreenStack<T> where T : class
    {
        private readonly List<T> _items = new List<T>();

        public int Count => _items.Count;
        public T Top => _items.Count > 0 ? _items[_items.Count - 1] : null;
        public IReadOnlyList<T> Items => _items;

        /// <summary>Puts <paramref name="item"/> on top. Returns false if it was already open (it moves to the top).</summary>
        public bool Push(T item)
        {
            bool wasOpen = _items.Remove(item);
            _items.Add(item);
            return !wasOpen;
        }

        /// <summary>Removes <paramref name="item"/> wherever it is. Returns false if it was not open.</summary>
        public bool Remove(T item) => _items.Remove(item);

        public bool Contains(T item) => _items.Contains(item);
    }
}
