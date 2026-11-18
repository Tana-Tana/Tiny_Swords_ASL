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
        [Tooltip("Display only: drawn points glide to each new result over about this many seconds, so the skeleton " +
                 "moves at the game's frame rate instead of jumping at the recognizer's (~15-20 results/s). 0 = jump.")]
        [SerializeField, Min(0f)] private float smoothingSeconds = 0.06f;

        private readonly List<Vector2> _points = new List<Vector2>();   // drawn
        private readonly List<Vector2> _targets = new List<Vector2>();  // latest result
        private readonly List<int> _handSizes = new List<int>();
        private Rect _window = new Rect(0f, 0f, 1f, 1f);

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void SetHands(IReadOnlyList<Vector2[]> hands)
        {
            var sizes = new List<int>();
            _targets.Clear();
            if (hands != null)
            {
                foreach (var hand in hands)
                {
                    if (hand == null) continue;
                    _targets.AddRange(hand);
                    sizes.Add(hand.Length);
                }
            }
            // A hand appeared/disappeared: nothing sensible to glide from, so jump.
            bool sameLayout = sizes.Count == _handSizes.Count;
            for (int i = 0; sameLayout && i < sizes.Count; i++) sameLayout = sizes[i] == _handSizes[i];
            if (!sameLayout || smoothingSeconds <= 0f)
            {
                _handSizes.Clear();
                _handSizes.AddRange(sizes);
                _points.Clear();
                _points.AddRange(_targets);
            }
            SetVerticesDirty();
        }

        private void Update()
        {
            if (smoothingSeconds <= 0f || _points.Count != _targets.Count || _points.Count == 0) return;
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime / smoothingSeconds);
            bool moved = false;
            for (int i = 0; i < _points.Count; i++)
            {
                var p = _points[i];
                var target = _targets[i];
                if ((target - p).sqrMagnitude < 1e-8f) continue;
                _points[i] = Vector2.Lerp(p, target, k);
                moved = true;
            }
            if (moved) SetVerticesDirty();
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
