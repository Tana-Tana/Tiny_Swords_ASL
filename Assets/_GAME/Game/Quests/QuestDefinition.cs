using System.Collections.Generic;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>A quest edited in the Inspector: its steps complete on game events raised by the world.</summary>
    [CreateAssetMenu(menuName = "SignQuest/Quest", fileName = "Quest")]
    public sealed class QuestDefinition : ScriptableObject
    {
        [Tooltip("M01")] public string Id;
        public QuestType Type;
        [Tooltip("CHƯƠNG 0")] public string Chapter;
        public string Title;
        [Tooltip("Quest bắt đầu khi quest này xong")] public QuestDefinition Next;
        public List<QuestStepDef> Steps = new List<QuestStepDef>();

        public QuestData ToData() => new QuestData
        {
            Id = Id, Type = Type, Chapter = Chapter, Title = Title, NextId = Next != null ? Next.Id : null,
            Steps = new List<QuestStepDef>(Steps ?? new List<QuestStepDef>()),
        };
    }
}
