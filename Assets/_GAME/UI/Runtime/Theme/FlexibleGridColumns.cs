using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SignQuest.UI
{
    /// <summary>
    /// CSS <c>grid-template-columns: repeat(N, 1fr)</c>: widens the cells of a fixed-column-count
    /// <see cref="GridLayoutGroup"/> so the N columns fill the width, whatever the screen shape. Cell height stays.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(GridLayoutGroup))]
    public sealed class FlexibleGridColumns : UIBehaviour
    {
        private bool _pending;

        protected override void OnEnable()
        {
            base.OnEnable();
            Apply();
        }

        protected override void OnRectTransformDimensionsChange() => Apply();

        // Changing the cell size inside a layout pass would be ignored with a warning: wait for the next frame.
        private void Update()
        {
            if (_pending) Apply();
        }

        private void Apply()
        {
            if (!IsActive()) return;
            if (CanvasUpdateRegistry.IsRebuildingLayout())
            {
                _pending = true;
                return;
            }
            _pending = false;
            var grid = GetComponent<GridLayoutGroup>();
            int columns = Mathf.Max(1, grid.constraintCount);
            float width = ((RectTransform)transform).rect.width - grid.padding.horizontal - grid.spacing.x * (columns - 1);
            float cell = Mathf.Floor(width / columns);
            if (cell > 0f && !Mathf.Approximately(cell, grid.cellSize.x))
                grid.cellSize = new Vector2(cell, grid.cellSize.y);
        }
    }
}
