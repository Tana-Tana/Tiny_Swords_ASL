using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SignQuest.UI
{
    /// <summary>
    /// Makes a layout group's own size win over the Image on the same object. A sliced rounded-rect Image
    /// reports its sprite borders (64 px) as preferred size whatever its pixelsPerUnitMultiplier, and Unity takes
    /// the larger of the two, so a small chip or a one-line bubble would grow to 64 px. This element has a
    /// higher layoutPriority and returns the group's values.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(LayoutGroup))]
    public sealed class LayoutGroupSize : UIBehaviour, ILayoutElement
    {
        private LayoutGroup _group;

        private LayoutGroup Group => _group != null ? _group : _group = GetComponent<LayoutGroup>();

        public float minWidth => Group.minWidth;
        public float preferredWidth => Group.preferredWidth;
        public float flexibleWidth => Group.flexibleWidth;
        public float minHeight => Group.minHeight;
        public float preferredHeight => Group.preferredHeight;
        public float flexibleHeight => Group.flexibleHeight;
        public int layoutPriority => 2;

        // The group computes these itself.
        public void CalculateLayoutInputHorizontal() { }
        public void CalculateLayoutInputVertical() { }
    }
}
