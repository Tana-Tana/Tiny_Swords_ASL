using System.Collections.Generic;
using System.Linq;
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
        [Tooltip("Quái lang thang: thua rồi thì hôm sau (login mới) quay lại")]
        [SerializeField] private bool respawnDaily;

        protected override string Source => "monster";

        public override IEnumerable<SignRef> SignRefs() =>
            fixedSigns.Concat(newPool).Where(s => !string.IsNullOrEmpty(s)).Select(s => new SignRef(s, null, optional: true));

        public bool RespawnDaily
        {
            get => respawnDaily;
            set => respawnDaily = value;
        }

        public void SetupFight(string[] fixedSignList, string[] newSignPool, string subtitle)
        {
            fixedSigns = fixedSignList ?? Array.Empty<string>();
            newPool = newSignPool ?? Array.Empty<string>();
            sub = subtitle;
        }

        /// <param name="damage">0: it never hits back (the village's stray goblin only teaches the sign blow).</param>
        public void SetupStats(int hpValue, float attackEvery, int damage, int levelValue, int exp, int coins)
        {
            hp = hpValue;
            attackSeconds = attackEvery;
            attackDamage = damage;
            level = levelValue;
            rewardExp = exp;
            rewardCoins = coins;
        }

        private string DefeatedFlag(PlayerProgress p) => respawnDaily ? $"{DoneFlag(EventId)}:day{p.Day}" : DoneFlag(EventId);

        /// <summary>Hidden while beaten; a daily monster comes back on the next play day.</summary>
        public override void Restore(GameContext ctx)
        {
            ReplayIfDone(ctx, DefeatedFlag(ctx.Progress), EventId);
            UpdateVisibility(ctx);
        }

        /// <summary>Shown from its quest step until beaten.</summary>
        public override void UpdateVisibility(GameContext ctx) =>
            gameObject.SetActive(QuestReady(ctx) && !ctx.Progress.Flags.Contains(DefeatedFlag(ctx.Progress)));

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
                    ctx.Progress.Flags.Add(DefeatedFlag(ctx.Progress));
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
                    return new SignPick(glyph, ctx.Queue.ReasonFor(glyph), !ctx.Progress.Contains(glyph));
                }
            }
            var pick = ctx.Queue.PickEncounterSign(signKind, newPool, EventId);
            return pick.Glyph == null ? pick : new SignPick(pick.Glyph, "AI CHỌN · " + pick.Reason, pick.IsNew);
        }
    }
}
