using System;
using System.Collections.Generic;

namespace SignQuest.Game
{
    /// <summary>The save file: flat lists only, so old saves stay readable as fields are added.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public int Level = 1;
        public int Exp;
        public int ExpMax = 100;
        public int Hp = 100;
        public int HpMax = 100;
        public int Coins;
        public int Day;
        /// <summary>Calendar date of the last launch (yyyy-MM-dd), for <see cref="DayClock"/>.</summary>
        public string LastLoginDate;
        public string QuestId;
        public int QuestStep;
        public string RespawnId;
        public List<string> Flags = new List<string>();
        public List<string> CoachSeen = new List<string>();
        public List<SignSave> Signs = new List<SignSave>();
    }

    [Serializable]
    public sealed class SignSave
    {
        public string Glyph;
        public bool Learned;
        public int LearnedOrder;
        public string LearnedAt;
        public int Attempts;
        public int Correct;
        public int LastScore = -1;
        public int LastAttemptDay = -1;
        public List<int> Recent = new List<int>();
        public List<string> ConfusionKeys = new List<string>();
        public List<int> ConfusionCounts = new List<int>();
    }
}
