using SignQuest.UI;
using UnityEngine;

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

        public void SetupLock(ChestLock mode, string lockSign, string fallback, string thank, Sprite chestPicture, string subtitle)
        {
            lockMode = mode;
            sign = lockSign;
            fallbackSign = fallback;
            thankSign = thank;
            picture = chestPicture;
            sub = subtitle;
        }

        private string OpenedFlag(PlayerProgress p) =>
            lockMode == ChestLock.Review ? $"chest:{EventId}:day{p.Day}" : "chest:" + EventId;

        public override void Restore(GameContext ctx) => Tint(ctx.Progress.Flags.Contains(OpenedFlag(ctx.Progress)));

        protected override void Run(GameContext ctx, GameFlows flows)
        {
            if (ctx.Progress.Flags.Contains(OpenedFlag(ctx.Progress)))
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
                case ChestLock.Letter: return ctx.Queue.PickChestSign(ChestMode.Letter);
                case ChestLock.Review: return ctx.Queue.PickChestSign(ChestMode.Review);
                default:
                    string glyph = ctx.Catalog.Resolve(sign, fallbackSign);
                    return glyph != null ? new SignPick(glyph, reason, !ctx.Progress.Contains(glyph)) : ctx.Queue.PickChestSign(ChestMode.Letter);
            }
        }

        private void Opened(GameContext ctx, GameFlows flows)
        {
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
