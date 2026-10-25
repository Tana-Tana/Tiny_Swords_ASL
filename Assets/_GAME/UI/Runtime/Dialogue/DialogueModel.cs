using System.Collections.Generic;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>"NHÂN VẬT MỚI" card, shown the first time the player meets an NPC.</summary>
    public sealed class NpcIntroInfo
    {
        /// <summary>"Chương 1 · Lễ Chọn Kế Vị".</summary>
        public string Chapter;
        public string Name;
        public string Description;
        /// <summary>"Lâu đài Bình Minh (32, 23)".</summary>
        public string Location;
        /// <summary>What the NPC teaches: "Dạy chữ A–I"; empty hides the chip.</summary>
        public string Teaches;
    }

    /// <summary>One answer the player gives by signing (UI_LAYOUT_SPEC §2 SignChoiceCard).</summary>
    public sealed class SignChoiceInfo
    {
        public string Glyph;
        /// <summary>What it means here: "“Con muốn nghe”", "Rời cuộc trò chuyện".</summary>
        public string Meaning;
        /// <summary>False when the sign is not in the book yet: picking it opens the lesson first.</summary>
        public bool Learned = true;
    }

    /// <summary>NPC conversation popup (UI_LAYOUT_SPEC §3.3, Dialogue.dc.html).</summary>
    public sealed class DialogueModel
    {
        public const int MaxChoices = 3;

        /// <summary>Only on the first meeting; null hides the card.</summary>
        public NpcIntroInfo FirstMeet;
        public string NpcName;
        /// <summary>Null keeps the prefab's portrait.</summary>
        public Sprite Portrait;
        /// <summary>"M05 · Phép đầu tiên"; empty hides the quest line.</summary>
        public string Quest;
        /// <summary>"2 / 4".</summary>
        public string Step;
        /// <summary>What the NPC says (quotes included).</summary>
        public string Line;
        /// <summary>1–3 answers, picked with keys 1–3 or by signing.</summary>
        public List<SignChoiceInfo> Choices = new List<SignChoiceInfo>();
        /// <summary>Choice the recognizer currently sees (teal frame); -1 for none.</summary>
        public int Highlighted = -1;
        /// <summary>A hand is in view and being recognized.</summary>
        public bool Recognizing;

        public static string KeyLabel(int index, bool learned) =>
            learned ? $"phím {index + 1}" : $"phím {index + 1} · chưa học";
    }
}
