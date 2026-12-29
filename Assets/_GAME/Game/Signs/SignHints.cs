using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>Hint that grows with the misses: 1 handshape, 2 where and how, 3 what it is confused with.</summary>
    public static class SignHints
    {
        public static HintInfo For(SignData sign, int level)
        {
            if (sign == null) return null;
            level = level < 1 ? 1 : level > 3 ? 3 : level;
            string text = sign.Hints != null && sign.Hints.Length >= level && !string.IsNullOrEmpty(sign.Hints[level - 1])
                ? sign.Hints[level - 1]
                : Generated(sign, level);
            return new HintInfo { Level = level, Text = text };
        }

        private static string Generated(SignData s, int level)
        {
            string movement = (s.Movement ?? "").ToLowerInvariant();
            if (level == 1) return s.Handshape;
            if (level == 2) return $"{s.Handshape}. {s.Location}; {movement}.";
            var confusable = s.FirstConfusable;
            return confusable == null || string.IsNullOrEmpty(confusable.Glyph)
                ? $"{s.Location}; {movement}. Ký chậm, rõ, rồi giữ yên."
                : $"Đừng nhầm với {confusable.Glyph}: {confusable.Note}";
        }
    }
}
