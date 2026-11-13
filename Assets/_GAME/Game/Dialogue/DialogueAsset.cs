using System.Collections.Generic;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>A conversation edited in the Inspector: lines, and answer cards that are signs.</summary>
    [CreateAssetMenu(menuName = "SignQuest/Dialogue", fileName = "Dialogue")]
    public sealed class DialogueAsset : ScriptableObject
    {
        public string NpcName;
        public Sprite Portrait;
        [Header("Thẻ giới thiệu lần gặp đầu")]
        public string IntroChapter;
        [TextArea(1, 3)] public string IntroDescription;
        public string IntroLocation;
        [Tooltip("M01 · Buổi sáng ở làng")]
        public string QuestLabel;
        public List<DialogueLine> Lines = new List<DialogueLine>();
        [Tooltip("Hội thoại ngắn cho các lần nói chuyện sau (trống = lặp lại hội thoại này)")]
        public DialogueAsset AfterFirstTime;

        public DialogueData ToData() => ToData(2);

        private DialogueData ToData(int depth) => new DialogueData
        {
            NpcName = NpcName, Portrait = Portrait, IntroChapter = IntroChapter, IntroDescription = IntroDescription,
            IntroLocation = IntroLocation, QuestLabel = QuestLabel,
            Lines = new List<DialogueLine>(Lines ?? new List<DialogueLine>()),
            AfterFirstTime = AfterFirstTime != null && AfterFirstTime != this && depth > 0 ? AfterFirstTime.ToData(depth - 1) : null,
        };
    }
}
