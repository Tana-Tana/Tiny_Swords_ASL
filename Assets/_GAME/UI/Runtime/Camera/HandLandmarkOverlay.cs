using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SignQuest.UI
{
    /// <summary>
    /// Draws hand skeletons (21 points + bones) as one mesh over the camera feed; no GameObject per point.
    /// Landmarks come already mirrored for the selfie view (see <see cref="ICameraFeedSource.Hands"/>), so no flip here.
    /// Bones use the Graphic color, joints <see cref="jointColor"/>.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HandLandmarkOverlay : MaskableGraphic
    {
        private const int HandPoints = 21;

        // MediaPipe hand topology.
        private static readonly int[] Bones =
        {
            0, 1, 1, 2, 2, 3, 3, 4,
            0, 5, 5, 6, 6, 7, 7, 8,
            5, 9, 9, 10, 10, 11, 11, 12,
            9, 13, 13, 14, 14, 15, 15, 16,
            13, 17, 0, 17, 17, 18, 18, 19, 19, 20,
        };

        [SerializeField] private Color jointColor = Color.white;
        [SerializeField, Min(0.5f)] private float boneWidth = 3f;
        [SerializeField, Min(1f)] private float jointSize = 7f;

        private readonly List<Vector2> _points = new List<Vector2>();
        private readonly List<int> _handSizes = new List<int>();
        private Rect _window = new Rect(0f, 0f, 1f, 1f);

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void SetHands(IReadOnlyList<Vector2[]> hands)
        {
            _points.Clear();
            _handSizes.Clear();
            if (hands != null)
            {
                foreach (var hand in hands)
                {
                    if (hand == null) continue;
                    _points.AddRange(hand);
                    _handSizes.Add(hand.Length);
                }
            }
            SetVerticesDirty();
        }

        /// <summary>Part of the displayed frame this overlay covers (see <see cref="CameraFeedLayout.Cover"/>).</summary>
        public void SetWindow(Rect window)
        {
            if (window == _window) return;
            _window = window;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            int start = 0;
            foreach (int count in _handSizes)
            {
                if (count == HandPoints)
                {
                    for (int i = 0; i < Bones.Length; i += 2)
                        AddBone(vh, Map(start + Bones[i], rect), Map(start + Bones[i + 1], rect));
                }
                for (int i = 0; i < count; i++)
                    AddJoint(vh, Map(start + i, rect));
                start += count;
            }
        }

        private Vector2 Map(int index, Rect rect) => CameraFeedLayout.ToLocal(_points[index], _window, rect);

        private void AddBone(VertexHelper vh, Vector2 a, Vector2 b)
        {
            var direction = b - a;
            if (direction.sqrMagnitude < 1e-6f) return;
            var normal = new Vector2(-direction.y, direction.x).normalized * (boneWidth * 0.5f);
            AddQuad(vh, a - normal, a + normal, b + normal, b - normal, color);
        }

        private void AddJoint(VertexHelper vh, Vector2 center)
        {
            float h = jointSize * 0.5f;
            AddQuad(vh, center + new Vector2(-h, -h), center + new Vector2(-h, h), center + new Vector2(h, h),
                center + new Vector2(h, -h), jointColor);
        }

        private static void AddQuad(VertexHelper vh, Vector2 v0, Vector2 v1, Vector2 v2, Vector2 v3, Color32 tint)
        {
            int index = vh.currentVertCount;
            vh.AddVert(v0, tint, Vector4.zero);
            vh.AddVert(v1, tint, Vector4.zero);
            vh.AddVert(v2, tint, Vector4.zero);
            vh.AddVert(v3, tint, Vector4.zero);
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index + 2, index + 3, index);
        }
    }
}
