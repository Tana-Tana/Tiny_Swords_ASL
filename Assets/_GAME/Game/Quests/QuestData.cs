using System;
using System.Collections.Generic;

namespace SignQuest.Game
{
    public enum QuestType
    {
        Main,
        Side,
    }

    /// <summary>One quest step: tracker text, the game event that completes it, and its reward.</summary>
    [Serializable]
    public sealed class QuestStepDef
    {
        [UnityEngine.Tooltip("Dòng hiện trên thanh nhiệm vụ: \"Mở Rương Tập Sự (OPEN)\"")]
        public string Text;
        [UnityEngine.Tooltip("Event hoàn thành bước: talk:ba-vu, open:ruong-tap-su, defeat:goblin-1, learn:B, station:done, book:open")]
        public string CompleteOn;
        [UnityEngine.Tooltip("Tuỳ chọn: toast khi bước bắt đầu")]
        public string StartToast;
        public int RewardExp;
        public int RewardCoins;
    }

    /// <summary>A quest as plain data (the <see cref="QuestDefinition"/> asset copies itself into one).</summary>
    public sealed class QuestData
    {
        public string Id;
        public QuestType Type;
        public string Chapter;
        public string Title;
        public string NextId;
        public List<QuestStepDef> Steps = new List<QuestStepDef>();
    }
}
