using System;
using SignQuest.UI;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>
    /// A monster fought with signs: the first blows use set signs, the rest come from
    /// <see cref="SignQueue.PickEncounterSign"/> (due, weak, then new signs from the pool, taught on the spot).
    /// </summary>
    public sealed class MonsterSpot : Interactable
    {
        [SerializeField] private int hp = 20;
        [SerializeField] private float attackSeconds = 12f;
        [SerializeField] private int attackDamage = 10;
        [SerializeField] private int level = 1;
        [SerializeField] private string sub = "bìa làng";
        [SerializeField] private SignKind signKind = SignKind.Letter;
        [Tooltip("Ký hiệu của các đòn đầu, theo thứ tự (kịch bản ép B rồi O)")]
        [SerializeField] private string[] fixedSigns = Array.Empty<string>();
        [Tooltip("Ký hiệu mới được dạy tại trận khi hàng đợi cần")]
        [SerializeField] private string[] newPool = Array.Empty<string>();
        [SerializeField] private int rewardExp = 25;
        [SerializeField] private int rewardCoins = 5;

        protected override string Source => "monster";

        public void SetupFight(string[] fixedSignList, string[] newSignPool, string subtitle)
        {
            fixedSigns = fixedSignList ?? Array.Empty<string>();
            newPool = newSignPool ?? Array.Empty<string>();
            sub = subtitle;
        }

        private string DefeatedFlag => "defeated:" + EventId;

        public override void Restore(GameContext ctx)
        {
            if (ctx.Progress.Flags.Contains(DefeatedFlag)) gameObject.SetActive(false);
        }

        protected override void Run(GameContext ctx, GameFlows flows)
        {
            flows.Encounter.Run(new EncounterRequest
            {
                Kind = EncounterKind.Monster,
                Name = DisplayName,
                Sub = $"Lv {level} · {sub}",
                Hp = hp,
                AttackSeconds = attackSeconds,
                AttackDamage = attackDamage,
                Reward = $"{rewardCoins} coin · {rewardExp} EXP",
                NextSign = turn => NextSign(ctx, turn),
                Done = won =>
                {
                    if (!won) return;
                    ctx.Progress.Flags.Add(DefeatedFlag);
                    ctx.Reward(rewardExp, rewardCoins, $"{DisplayName} bỏ chạy! +{rewardCoins} coin · +{rewardExp} EXP");
                    ctx.Events.Raise(EventId);
                    gameObject.SetActive(false);
                },
            });
        }

        private SignPick NextSign(GameContext ctx, int turn)
        {
            if (turn < fixedSigns.Length)
            {
                string glyph = ctx.Catalog.Resolve(fixedSigns[turn], null);
                if (glyph != null)
                {
                    bool isNew = !ctx.Progress.Contains(glyph);
                    return new SignPick(glyph, isNew ? "CHỮ MỚI" : "ĐÃ HỌC", isNew);
                }
            }
            var pick = ctx.Queue.PickEncounterSign(signKind, newPool);
            return pick.Glyph == null ? pick : new SignPick(pick.Glyph, "AI CHỌN · " + pick.Reason, pick.IsNew);
        }
    }
}
