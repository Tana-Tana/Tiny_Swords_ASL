using System;
using System.Collections.Generic;
using UnityEngine;

namespace SignQuest.Game.DemoTools
{
    /// <summary>One sign of a demo preset's book and how its attempts went.</summary>
    [Serializable]
    public sealed class PresetSign
    {
        public string Glyph;
        [Tooltip("Dùng khi Glyph bị tắt hoặc model không có (STUCK → PLEASE)")]
        public string Fallback;
        [Tooltip("Các lượt gần nhất, cũ → mới: o = đúng, x = sai, ? = không chắc (tối đa 10)")]
        public string Recent;
        [Tooltip("Lượt đúng cũ hơn 10 lượt gần nhất")]
        public int OlderCorrect;
        [Tooltip("Lượt sai cũ hơn 10 lượt gần nhất")]
        public int OlderWrong;
        [Tooltip("Model hay nhận thành ký hiệu này (mọi lượt sai tính vào đây): C")]
        public string ConfusedWith;
        public int LastScore = 85;
        [Tooltip("Ngày chơi của lượt ký cuối (nhỏ hơn Day của preset = đến hạn ôn)")]
        public int LastDay;
        [Tooltip("Nơi học (trống = \"Nạp sẵn (demo)\")")]
        public string LearnedAt;
    }

    /// <summary>The state a demo jump starts from: the book, level, quest, world flags and where Pim stands.</summary>
    [Serializable]
    public sealed class PresetData
    {
        public string Title;
        public int Level = 1;
        public int Exp;
        public int Coins;
        [Tooltip("Ngày chơi (F7 = +1)")]
        public int Day;
        public string QuestId;
        public int QuestStep;
        [Tooltip("Đền đã lưu (save:den-ghi-nho): lần sau Pim xuất hiện ở đó")]
        public string RespawnId;
        [Tooltip("Bỏ qua hướng dẫn lần đầu (coach marks)")]
        public bool SkipTutorials = true;
        [Tooltip("Cờ thế giới: done:{eventId}, met:{eventId}, visited:{vùng}")]
        public List<string> Flags = new List<string>();
        public List<PresetSign> Signs = new List<PresetSign>();
        [Tooltip("Đặt Pim tại Position (tầng ElevationLevel); tắt = chỗ map để")]
        public bool HasPosition;
        public Vector3 Position;
        public int ElevationLevel;
    }
}
