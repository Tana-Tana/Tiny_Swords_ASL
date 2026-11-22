using SignQuest.UI;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>
    /// A dungeon door (warning popup, YES goes in) or, with <c>warn</c> off, the way back out. Either way Pim is moved
    /// to <c>destination</c> on its height level.
    /// </summary>
    public sealed class DungeonGateSpot : Interactable
    {
        [Tooltip("Tắt = cổng về làng: dịch chuyển ngay, không hỏi")]
        [SerializeField] private bool warn = true;
        [SerializeField] private string dungeonName = "D1 · Hầm Rễ Cây";
        [SerializeField] private string questLabel = "M08 · Thử thách thứ nhất";
        [SerializeField] private int recommendedLevel = 4;
        [SerializeField] private string reward = "100 coin · 300 EXP";
        [SerializeField] private string rewardExtra = "Ấn Đất";
        [SerializeField] private string signsNeeded = "F, OPEN, A/T";
        [SerializeField] private Transform destination;
        [Tooltip("Tầng địa hình ở điểm đến")]
        [SerializeField] private int destinationLevel;

        protected override string Source => "dungeon";

        public Transform Destination => destination;

        public void SetupGate(bool showWarning, string dungeon, string quest, int level, string rewardText, string extra, string signs,
            Transform target, int targetLevel)
        {
            warn = showWarning;
            dungeonName = dungeon;
            questLabel = quest;
            recommendedLevel = level;
            reward = rewardText;
            rewardExtra = extra;
            signsNeeded = signs;
            destination = target;
            destinationLevel = targetLevel;
        }

        protected override void Run(GameContext ctx, GameFlows flows)
        {
            if (destination == null)
            {
                Debug.LogWarning($"[Game] {name}: no destination", this);
                return;
            }
            if (!warn)
            {
                Go(ctx);
                Toast.Show("Về " + DisplayName);
                return;
            }
            flows.DungeonGate.Run(new DungeonWarningModel
            {
                DungeonName = dungeonName, Quest = questLabel, RecommendedLevel = recommendedLevel, Reward = reward,
                RewardExtra = rewardExtra, SignsNeeded = signsNeeded,
            }, enter =>
            {
                if (enter) Go(ctx);
            });
        }

        // The event first (the quest step that opens the dungeon's rooms), then the move.
        private void Go(GameContext ctx)
        {
            ctx.Progress.Flags.Add(DoneFlag(EventId));
            ctx.Events.Raise(EventId);
            var player = GameObject.Find("Player");
            if (player != null) PlayerWarp.To(player.transform, destination.position, destinationLevel);
            ctx.RefreshHud();
        }
    }
}
