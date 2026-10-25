using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>"object-fit: cover" for the camera: fills a view of any size by cropping the frame's center.</summary>
    public static class CameraFeedLayout
    {
        /// <param name="frameAspect">Camera width / height.</param>
        /// <param name="viewSize">Size of the RawImage.</param>
        /// <param name="baseUv">uvRect that shows the whole frame upright and mirrored.</param>
        /// <param name="uv">uvRect to assign: <paramref name="baseUv"/> narrowed to the visible part.</param>
        /// <param name="window">Visible part in displayed-frame coordinates (0..1, origin top-left), to map landmarks.</param>
        public static void Cover(float frameAspect, Vector2 viewSize, Rect baseUv, out Rect uv, out Rect window)
        {
            float visibleWidth = 1f, visibleHeight = 1f;
            if (frameAspect > 0f && viewSize.x > 0f && viewSize.y > 0f)
            {
                float viewAspect = viewSize.x / viewSize.y;
                if (frameAspect > viewAspect) visibleWidth = viewAspect / frameAspect;
                else visibleHeight = frameAspect / viewAspect;
            }

            // The crop is centered, so it is the same whichever way baseUv flips the frame.
            float x0 = (1f - visibleWidth) * 0.5f, y0 = (1f - visibleHeight) * 0.5f;
            window = new Rect(x0, y0, visibleWidth, visibleHeight);
            uv = new Rect(baseUv.x + baseUv.width * x0, baseUv.y + baseUv.height * y0,
                          baseUv.width * visibleWidth, baseUv.height * visibleHeight);
        }

        /// <summary>Displayed-frame point (0..1, top-left) to local position in <paramref name="rect"/>.</summary>
        public static Vector2 ToLocal(Vector2 point, Rect window, Rect rect)
        {
            float u = (point.x - window.x) / window.width;
            float v = (point.y - window.y) / window.height;
            return new Vector2(rect.xMin + u * rect.width, rect.yMax - v * rect.height);
        }
    }
}
