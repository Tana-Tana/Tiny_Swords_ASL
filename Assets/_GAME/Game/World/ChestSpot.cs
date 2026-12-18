using System.Collections.Generic;
using System.Linq;
using SignQuest.UI;
using UnityEngine;
using SignQuest.Audio;

namespace SignQuest.Game
{
    public enum ChestLock
    {
        /// <summary>Locked by a set sign (Rương Tập Sự: OPEN).</summary>
        Fixed,
        /// <summary>Rương Chữ: a letter the player already signs well.</summary>
        Letter,
        /// <summary>Rương Ôn: the weakest sign; refills every play day.</summary>
        Review,
    }

    /// <summary>A chest opened by signing; optionally asks a thank-you sign after the gift.</summary>
    public sealed class ChestSpot : Interactable
    {
        [SerializeField] private ChestLock lockMode;
        [Tooltip("Rương Ôn: 0 = ký hiệu yếu nhất, 1 = yếu thứ hai… (quay vòng khi Sổ ít ký hiệu yếu)")]
        [SerializeField] private int reviewRank;
        [SerializeField] private string sign = "OPEN";
        [SerializeField] private string fallbackSign;
        [Tooltip("Nhãn trên thẻ ký hiệu")]
        [SerializeField] private string reason = "KHOÁ BẰNG KÝ HIỆU";
        [Tooltip("Ký hiệu cảm ơn sau khi nhận quà (trống = không hỏi): THANK-YOU")]
        [SerializeField] private string thankSign;
        [SerializeField] private int thankCoins = 5;
        [SerializeField] private Sprite picture;
        [SerializeField] private string sub = "Làng Khởi Đầu";
        [SerializeField] private int rewardExp = 10;
        [SerializeField] private int rewardCoins = 5;

        protected override string Source => "chest";

        public override IEnumerable<SignRef> SignRefs()
        {
            if (lockMode == ChestLock.Fixed) yield return new SignRef(sign, fallbackSign);
            if (!string.IsNullOrEmpty(thankSign)) yield return new SignRef(thankSign, null, optional: true);
        }

        public void SetupLock(ChestLock mode, string lockSign, string fallback, string thank, Sprite chestPicture, string subtitle,
            int rank = 0)
        {
            lockMode = mode;
            reviewRank = rank;
            sign = lockSign;
            fallbackSign = fallback;
            thankSign = thank;
            picture = chestPicture;
            sub = subtitle;
        }

        public void SetupReward(int exp, int coins)
        {
            rewardExp = exp;
            rewardCoins = coins;
        }

        private string OpenedFlag(PlayerProgress p) =>
            lockMode == ChestLock.Review ? $"{DoneFlag(EventId)}:day{p.Day}" : DoneFlag(EventId);

        /// <summary>Opened (today, for a review chest).</summary>
        public bool IsOpened(GameContext ctx) => ctx.Progress.Flags.Contains(OpenedFlag(ctx.Progress));

        public override void Restore(GameContext ctx) => Tint(IsOpened(ctx));

        protected override void Run(GameContext ctx, GameFlows flows)
        {
            if (ReplayIfDone(ctx, OpenedFlag(ctx.Progress), EventId))
            {
                Toast.Show(lockMode == ChestLock.Review ? "Rương Ôn đã mở hôm nay, mai quay lại nhé" : "Rương đã mở rồi");
                return;
            }
            var pick = Pick(ctx);
            flows.Encounter.Run(new EncounterRequest
            {
                Kind = EncounterKind.Chest,
                Name = DisplayName,
                Sub = sub,
                Picture = picture,
                Reward = $"{rewardCoins} coin · {rewardExp} EXP",
                NextSign = _ => pick,
                Done = opened =>
                {
                    if (opened) Opened(ctx, flows);
                },
            });
        }

        private SignPick Pick(GameContext ctx)
        {
            switch (lockMode)
            {
                case ChestLock.Letter: return ctx.Queue.PickChestSign(ChestMode.Letter, 0, EventId);
                case ChestLock.Review: return ctx.Queue.PickChestSign(ChestMode.Review, reviewRank, EventId);
                default:
                    string glyph = ctx.Catalog.Resolve(sign, fallbackSign);
                    return glyph != null ? new SignPick(glyph, reason, !ctx.Progress.Contains(glyph)) : ctx.Queue.PickChestSign(ChestMode.Letter, 0, EventId);
            }
        }

        private void Opened(GameContext ctx, GameFlows flows)
        {
            Sound.Play(SoundKeys.WorldChest);
            ctx.Progress.Flags.Add(OpenedFlag(ctx.Progress));
            Tint(true);
            ctx.Reward(rewardExp, rewardCoins, $"{DisplayName} mở! +{rewardCoins} coin · +{rewardExp} EXP");

            string thank = ctx.Catalog.Resolve(thankSign, null);
            if (thank == null)
            {
                ctx.Events.Raise(EventId);
                return;
            }
            flows.Encounter.Run(new EncounterRequest
            {
                Kind = EncounterKind.Chest,
                Name = "Lời cảm ơn",
                Sub = "Nhận quà rồi, cảm ơn một tiếng nào",
                Picture = picture,
                Reward = $"{thankCoins} coin",
                TeachContext = $"Nhận quà rồi! Học {thank} để cảm ơn.",
                NextSign = _ => new SignPick(thank, "CẢM ƠN", !ctx.Progress.Contains(thank)),
                Done = thanked =>
                {
                    if (thanked) ctx.Reward(0, thankCoins, $"Cảm ơn! +{thankCoins} coin");
                    ctx.Events.Raise(EventId);
                },
            });
        }

        private void Tint(bool opened)
        {
            var color = opened ? new Color(0.6f, 0.6f, 0.6f) : Color.white;
            foreach (var r in GetComponentsInChildren<SpriteRenderer>()) r.color = color;
        }
    }
}
