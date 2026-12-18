using System.Collections.Generic;
using System.Linq;

namespace SignQuest.Audio
{
    public enum SoundKind { Sfx, Music }

    /// <summary>One sound the game asks for: its key, where it shows in the Sound Board, and what it is for.</summary>
    public sealed class SoundKeyInfo
    {
        public string Key { get; }
        public string Group { get; }
        public SoundKind Kind { get; }
        public string Description { get; }
        /// <summary>Heard in the defense demo script: find these first.</summary>
        public bool Priority { get; }

        public SoundKeyInfo(string key, string group, SoundKind kind, string description, bool priority)
        {
            Key = key;
            Group = group;
            Kind = kind;
            Description = description;
            Priority = priority;
        }
    }

    /// <summary>
    /// Every sound key the game plays, in Sound Board order. The game calls these keys whether or not a clip is set;
    /// the user drops clips onto them in Tools > SignQuest > Sound Board.
    /// </summary>
    public static class SoundKeys
    {
        public const string MusicExplore = "music.explore";
        public const string MusicCombat = "music.combat";
        public const string MusicAcademy = "music.academy";
        public const string MusicShrine = "music.shrine";
        public const string MusicDungeon = "music.dungeon";

        public const string PlayerStep = "player.step";
        public const string PlayerDash = "player.dash";
        public const string PlayerAttack = "player.attack";
        public const string PlayerHurt = "player.hurt";
        public const string PlayerDodge = "player.dodge";
        public const string PlayerHeal = "player.heal";

        public const string GoblinNotice = "goblin.notice";
        public const string GoblinWindup = "goblin.windup";
        public const string GoblinSwing = "goblin.swing";
        public const string GoblinHurt = "goblin.hurt";
        public const string GoblinDie = "goblin.die";
        public const string GoblinRespawn = "goblin.respawn";

        public const string SkillCharge = "skill.charge";
        public const string SkillPerfect = "skill.perfect";
        public const string SkillFizzle = "skill.fizzle";

        public const string CombatEngage = "combat.engage";
        public const string CombatStun = "combat.stun";
        public const string CombatKo = "combat.ko";
        public const string CombatVictory = "combat.victory";
        public const string CombatLoot = "combat.loot";

        public const string SignOk = "sign.ok";
        public const string SignWrong = "sign.wrong";
        public const string SignLearned = "sign.learned";
        public const string SignLevelup = "sign.levelup";
        public const string SignNext = "sign.next";
        public const string SignCombo = "sign.combo";

        public const string WorldChest = "world.chest";
        public const string WorldDoor = "world.door";
        public const string WorldGate = "world.gate";
        public const string WorldShrine = "world.shrine";
        public const string WorldWarning = "world.warning";
        public const string WorldArea = "world.area";
        public const string QuestStep = "quest.step";
        public const string QuestComplete = "quest.complete";
        public const string QuestReward = "quest.reward";

        public const string ChestBurst = "chest.burst";
        public const string RewardCoin = "reward.coin";
        public const string RewardExp = "reward.exp";

        public const string UiClick = "ui.click";
        public const string UiOpen = "ui.open";
        public const string UiClose = "ui.close";
        public const string UiToast = "ui.toast";
        public const string UiDialogue = "ui.dialogue";

        /// <summary>The sign-strike spells, in SignStrikeDirector's order.</summary>
        public static readonly string[] SkillIds = { "fire", "meteor", "poison", "thunder", "dark", "frost" };
        private static readonly string[] SkillNames = { "Hỏa cầu", "Thiên thạch", "Độc dược", "Sấm sét", "Hắc ám", "Băng giá" };

        public static string SkillCast(string skillId) => "skill." + skillId + ".cast";
        public static string SkillImpact(string skillId) => "skill." + skillId + ".impact";

        private const string GMusic = "Nhạc nền", GPim = "Pim", GGoblin = "Goblin", GSkill = "Chiêu ký hiệu",
            GCombat = "Trận đánh", GSign = "Nhận diện", GWorld = "Thế giới & nhiệm vụ", GReward = "Phần thưởng", GUi = "Giao diện";

        public static IReadOnlyList<SoundKeyInfo> All { get; } = Build();
        private static readonly Dictionary<string, SoundKeyInfo> ByKey = All.ToDictionary(k => k.Key);

        public static SoundKeyInfo Find(string key) =>
            key != null && ByKey.TryGetValue(key, out var info) ? info : null;

        private static List<SoundKeyInfo> Build()
        {
            var list = new List<SoundKeyInfo>();
            void M(string key, string description, bool star = false) => list.Add(new SoundKeyInfo(key, GMusic, SoundKind.Music, description, star));
            void S(string group, string key, string description, bool star = false) => list.Add(new SoundKeyInfo(key, group, SoundKind.Sfx, description, star));

            M(MusicExplore, "Nhạc khám phá làng, map", true);
            M(MusicCombat, "Nhạc trận đánh goblin", true);
            M(MusicAcademy, "Nhạc Học Viện");
            M(MusicShrine, "Nhạc Đền Ghi Nhớ");
            M(MusicDungeon, "Nhạc hầm D1");

            S(GPim, PlayerStep, "Bước chân (nên kéo 3–4 clip)", true);
            S(GPim, PlayerDash, "Lướt né (dash)", true);
            S(GPim, PlayerAttack, "Vung kiếm");
            S(GPim, PlayerHurt, "Pim bị đánh trúng", true);
            S(GPim, PlayerDodge, "Né được đòn goblin");
            S(GPim, PlayerHeal, "Hồi máu");

            S(GGoblin, GoblinNotice, "Goblin phát hiện Pim");
            S(GGoblin, GoblinWindup, "Goblin lấy đà đánh", true);
            S(GGoblin, GoblinSwing, "Goblin vung chùy");
            S(GGoblin, GoblinHurt, "Goblin trúng đòn", true);
            S(GGoblin, GoblinDie, "Goblin chết", true);
            S(GGoblin, GoblinRespawn, "Goblin hồi sinh");

            S(GSkill, SkillCharge, "Tụ lực (mọi chiêu)", true);
            S(GSkill, SkillPerfect, "Hào quang Perfect Sign");
            for (int i = 0; i < SkillIds.Length; i++)
                S(GSkill, SkillCast(SkillIds[i]), SkillIds[i] == "meteor" ? "Thiên thạch: tiếng rơi từ trời" : SkillNames[i] + ": phóng");
            for (int i = 0; i < SkillIds.Length; i++)
                S(GSkill, SkillImpact(SkillIds[i]), SkillNames[i] + ": trúng đích");
            S(GSkill, SkillFizzle, "Ký sai, chiêu xịt", true);

            S(GCombat, CombatEngage, "Vào trận", true);
            S(GCombat, CombatStun, "Goblin choáng");
            S(GCombat, CombatKo, "Hạ gục goblin", true);
            S(GCombat, CombatVictory, "Thắng trận (nhạc ngắn 2–4 s)", true);
            S(GCombat, CombatLoot, "Rơi đồ, xu", true);

            S(GSign, SignOk, "Ký đúng", true);
            S(GSign, SignWrong, "Ký sai (nhẹ, đừng gắt)", true);
            S(GSign, SignLearned, "Ký hiệu vào Sổ", true);
            S(GSign, SignLevelup, "Lên cấp");
            S(GSign, SignNext, "Giới thiệu ký hiệu mới");
            S(GSign, SignCombo, "Khen combo ở Trạm Luyện Tập");

            S(GWorld, WorldChest, "Mở rương", true);
            S(GWorld, WorldDoor, "Mở cửa");
            S(GWorld, WorldGate, "Mở cổng lâu đài", true);
            S(GWorld, WorldShrine, "Kích hoạt Đền", true);
            S(GWorld, WorldWarning, "Cảnh báo cửa hầm");
            S(GWorld, WorldArea, "Vào vùng mới");
            S(GWorld, QuestStep, "Bước nhiệm vụ mới");
            S(GWorld, QuestComplete, "Hoàn thành nhiệm vụ", true);
            S(GWorld, QuestReward, "Nhận thưởng coin/EXP", true);

            S(GReward, ChestBurst, "Kho báu tung ra khỏi rương");
            S(GReward, RewardCoin, "Coin bay vào ô coin");
            S(GReward, RewardExp, "Thanh EXP chạy");

            S(GUi, UiClick, "Bấm nút", true);
            S(GUi, UiOpen, "Mở popup");
            S(GUi, UiClose, "Đóng popup");
            S(GUi, UiToast, "Thông báo nhỏ");
            S(GUi, UiDialogue, "Câu thoại mới", true);
            return list;
        }
    }
}
