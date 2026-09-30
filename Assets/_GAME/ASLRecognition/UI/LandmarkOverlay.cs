using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AslRecognition
{
    /// <summary>Draws landmark dots over the camera view. Expects coordinates normalized 0..1
    /// with origin top-left on the mirrored frame — the same orientation the view displays.</summary>
    public sealed class LandmarkOverlay : MonoBehaviour
    {
        // Pose indices 0..24 = head, torso, arms. 25..32 are legs, usually off-screen.
        private const int UpperBodyPoseCount = 25;

        [SerializeField] private RectTransform area;
        [SerializeField] private Sprite dotSprite;
        [SerializeField] private float dotSize = 8f;
        [SerializeField] private Color handColor = new Color(0.2f, 1f, 0.4f);
        [SerializeField] private Color poseColor = new Color(1f, 0.85f, 0.2f);

        private readonly List<Image> _dots = new List<Image>();
        private int _used;

        public void Show(AslPrediction prediction)
        {
            _used = 0;
            if (prediction != null)
            {
                foreach (var hand in prediction.Hands)
                    foreach (var point in hand)
                        Place(point, handColor);

                if (prediction.Pose != null)
                    for (int i = 0; i < prediction.Pose.Length && i < UpperBodyPoseCount; i++)
                        Place(prediction.Pose[i], poseColor);
            }

            for (int i = _used; i < _dots.Count; i++)
                _dots[i].enabled = false;
        }

        private void Place(Vector2 normalized, Color color)
        {
            if (normalized.x < 0f || normalized.x > 1f || normalized.y < 0f || normalized.y > 1f) return;

            var dot = _used < _dots.Count ? _dots[_used] : CreateDot();
            _used++;
            dot.enabled = true;
            dot.color = color;
            var size = area.rect.size;
            dot.rectTransform.anchoredPosition = new Vector2(normalized.x * size.x, (1f - normalized.y) * size.y);
        }

        private Image CreateDot()
        {
            var go = new GameObject("Dot", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(area, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(dotSize, dotSize);
            var image = go.GetComponent<Image>();
            image.sprite = dotSprite;
            image.raycastTarget = false;
            _dots.Add(image);
            return image;
        }
    }
}
