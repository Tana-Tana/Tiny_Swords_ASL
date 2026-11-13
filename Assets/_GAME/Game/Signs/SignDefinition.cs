using System;
using System.Collections.Generic;
using SignQuest.UI;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>
    /// One sign, edited in the Inspector. Created and kept in step with the recognizer by
    /// Tools/SignQuest/Sync Sign Catalog; the game reads it through <see cref="ToData"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "SignQuest/Sign", fileName = "Sign")]
    public sealed class SignDefinition : ScriptableObject
    {
        public string Glyph;
        public SignKind Kind;
        [Tooltip("Nghĩa tiếng Việt: “xin chào”, Chữ B")]
        public string Meaning;
        [TextArea(1, 3)] public string Handshape;
        public string Location;
        [TextArea(1, 3)] public string Movement;
        [Tooltip("Tuỳ chọn: gợi ý mức 1, 2, 3. Để trống thì game tự sinh từ cách ký.")]
        public string[] Hints = Array.Empty<string>();
        public List<Confusable> Confusables = new List<Confusable>();
        public SignTier Tier = SignTier.Extension;
        [Tooltip("Tắt nếu ký hiệu nhận không ổn trên máy demo (dưới 9/10 khi tổng duyệt).")]
        public bool EnabledInGame = true;
        [Tooltip("Chỉ do Sync Sign Catalog ghi: model có nhãn này.")]
        public bool ModelSupported;
        public string SeenAt;

        public SignData ToData() => new SignData
        {
            Glyph = Glyph, Kind = Kind, Meaning = Meaning, Handshape = Handshape, Location = Location,
            Movement = Movement, Hints = Hints ?? Array.Empty<string>(),
            Confusables = Confusables != null ? new List<Confusable>(Confusables) : new List<Confusable>(),
            Tier = Tier, EnabledInGame = EnabledInGame, ModelSupported = ModelSupported, SeenAt = SeenAt,
        };
    }
}
