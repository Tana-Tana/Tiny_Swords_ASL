using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>
    /// A box of a region on the map (a region may have several). Drawn as a gizmo so it can be dragged into place
    /// with Map.unity open next to the content scene.
    /// </summary>
    public sealed class AreaTrigger : MonoBehaviour
    {
        [SerializeField] private RegionDefinition region;
        [Tooltip("Kích thước hộp (world), tâm ở vị trí object")]
        [SerializeField] private Vector2 size = new Vector2(10f, 10f);

        public RegionDefinition Region => region;

        public Rect WorldRect => new Rect((Vector2)transform.position - size / 2f, size);

        public void Setup(RegionDefinition definition, Rect area)
        {
            region = definition;
            size = area.size;
            transform.position = area.center;
        }

        private void OnDrawGizmos()
        {
            var r = WorldRect;
            Gizmos.color = new Color(1f, 0.85f, 0.1f, 0.9f);
            Gizmos.DrawWireCube(r.center, r.size);
#if UNITY_EDITOR
            if (region != null) UnityEditor.Handles.Label(new Vector3(r.xMin + 0.3f, r.yMax - 0.3f), region.Name);
#endif
        }
    }
}
