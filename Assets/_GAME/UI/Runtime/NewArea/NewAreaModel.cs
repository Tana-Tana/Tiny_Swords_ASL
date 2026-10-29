using System.Collections.Generic;
using System.Globalization;

namespace SignQuest.UI
{
    /// <summary>What a point of interest is; picks its icon.</summary>
    public enum AreaPointKind
    {
        Place,
        Npc,
        Guard,
        Chest,
    }

    /// <summary>One "Ở ĐÂY CÓ" entry: "Học Viện Phép · Dạy chữ A–I".</summary>
    public sealed class AreaPoint
    {
        public AreaPointKind Kind;
        public string Name;
        public string Detail;
        /// <summary>Hidden things (a secret chest): drawn dimmed, like a sign not learned yet.</summary>
        public bool Hidden;
    }

    /// <summary>
    /// "VÙNG MỚI" banner (UI_LAYOUT_SPEC §3.7, NewLocation.dc.html): the area name big at the top and what is there
    /// at the bottom. Does not block input; fades out after <see cref="Seconds"/> (unscaled) or on Enter.
    /// </summary>
    public sealed class NewAreaModel
    {
        public const float DefaultSeconds = 4f;
        public const float FadeSeconds = 0.35f;

        public string Name;
        /// <summary>"Plateau phía bắc làng · Chương 1".</summary>
        public string Subtitle;
        public List<AreaPoint> Points = new List<AreaPoint>();
        /// <summary>The points were marked on the minimap and the map.</summary>
        public bool AddedToMap = true;
        public float Seconds = DefaultSeconds;

        /// <summary>"Tự ẩn sau 4 s · Enter để đóng".</summary>
        public string HideHint => $"Tự ẩn sau {SecondsLabel(Seconds)} s · Enter để đóng";

        private static string SecondsLabel(float seconds) =>
            seconds % 1f == 0f ? ((int)seconds).ToString(CultureInfo.InvariantCulture) : UIFormat.OneDecimal(seconds);

        /// <summary>Opacity <paramref name="elapsed"/> seconds after showing: fades in, holds, fades out by the end.</summary>
        public static float Alpha(float elapsed, float duration, float fade = FadeSeconds)
        {
            if (elapsed <= 0f || elapsed >= duration) return 0f;
            if (fade <= 0f) return 1f;
            float alpha = elapsed / fade;
            float remaining = (duration - elapsed) / fade;
            if (remaining < alpha) alpha = remaining;
            return alpha > 1f ? 1f : alpha;
        }

        /// <summary>Time to jump to so that Enter starts the fade-out now (never backwards, never earlier than shown).</summary>
        public static float SkipTo(float elapsed, float duration, float fade = FadeSeconds)
        {
            float fadeOutStart = duration - fade * Alpha(elapsed, duration, fade);
            return fadeOutStart > elapsed ? fadeOutStart : elapsed;
        }
    }
}
