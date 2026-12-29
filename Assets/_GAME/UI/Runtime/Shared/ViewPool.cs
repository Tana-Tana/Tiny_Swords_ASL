using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SignQuest.UI
{
    /// <summary>
    /// Item views of a list (cards of a grid): the ones already in the prefab are reused, more are cloned from the
    /// first next to it, and none is destroyed. Items past the shown count are only deactivated, so switching
    /// between lists of different lengths does not instantiate again.
    /// </summary>
    public sealed class ViewPool<T> where T : Component
    {
        private readonly List<T> _items;
        private readonly Action<T> _onCreated;

        /// <param name="items">Views already in the hierarchy; the first is the template.</param>
        /// <param name="onCreated">Runs once per view, for these and the clones (e.g. hook up click events).</param>
        public ViewPool(IEnumerable<T> items, Action<T> onCreated = null)
        {
            _items = new List<T>(items);
            if (_items.Count == 0) throw new ArgumentException("ViewPool needs a template item", nameof(items));
            _onCreated = onCreated;
            if (_onCreated != null) foreach (var item in _items) _onCreated(item);
        }

        /// <summary>Views created so far (shown or not).</summary>
        public int Count => _items.Count;

        public T this[int index] => _items[index];

        /// <summary>Shows the first <paramref name="count"/> views and renders each with its index.</summary>
        public void Show(int count, Action<T, int> render)
        {
            var template = _items[0];
            while (_items.Count < count)
            {
                var clone = Object.Instantiate(template, template.transform.parent);
                clone.name = $"{template.name} ({_items.Count})";
                _items.Add(clone);
                _onCreated?.Invoke(clone);
            }
            for (int i = 0; i < _items.Count; i++)
            {
                bool shown = i < count;
                if (_items[i].gameObject.activeSelf != shown) _items[i].gameObject.SetActive(shown);
                if (shown) render(_items[i], i);
            }
        }
    }
}
