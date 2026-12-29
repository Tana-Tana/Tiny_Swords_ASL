using System;
using System.Collections.Generic;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>An answer card: the sign to make, what it means here, and what happens after.</summary>
    [Serializable]
    public sealed class DialogueChoice
    {
        public string Sign;
        [Tooltip("Dùng khi ký hiệu chính bị tắt / model không có (ví dụ HUNGRY → YES)")]
        public string FallbackSign;
        [Tooltip("Câu Pim nói: “Cháu chào bà ạ”")]
        public string Meaning;
        [Tooltip("Dòng tiếp theo (chỉ số); -1 = kết thúc hội thoại")]
        public int NextLine = -1;
        [Tooltip("Event phát ra khi chọn (tuỳ chọn)")]
        public string RaiseEvent;
        public int RewardExp;
        public int RewardCoins;
        [Tooltip("Toast sau khi chọn (tuỳ chọn): Bà Vú: “Vậy ăn sáng thôi!”")]
        public string RewardToast;
        [Tooltip("Thẻ xin gợi ý (STUCK): chọn thẻ này thì hiện gợi ý của ký hiệu này, không phát event/thưởng")]
        public string HintSign;
        [Tooltip("Mức gợi ý (1 hình tay, 2 vị trí + chuyển động, 3 phân biệt với ký hiệu hay nhầm)")]
        public int HintLevel = 3;
    }

    [Serializable]
    public sealed class DialogueLine
    {
        [TextArea(1, 3)] public string Text;
        [Tooltip("Câu ở bài học khi thẻ trả lời chưa học. Trống: \"Học X để trả lời <NPC>.\"")]
        public string TeachContext;
        public List<DialogueChoice> Choices = new List<DialogueChoice>();
    }

    /// <summary>A conversation as plain data (the <see cref="DialogueAsset"/> copies itself into one).</summary>
    public sealed class DialogueData
    {
        public string NpcName;
        public Sprite Portrait;
        public string IntroChapter;
        public string IntroDescription;
        public string IntroLocation;
        public string QuestLabel;
        public List<DialogueLine> Lines = new List<DialogueLine>();
        /// <summary>Short talk for later visits; null repeats this one.</summary>
        public DialogueData AfterFirstTime;
    }
}
