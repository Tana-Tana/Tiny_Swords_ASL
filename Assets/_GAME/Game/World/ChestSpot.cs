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
        [Header("Hình rương (RPG Chests)")]
        [Tooltip("Kiểu rương 0–8 trong RPG Chests.png; -1 = theo loại khoá (Tập Sự gỗ, Chữ bạc, Ôn vàng). " +
                 "Đổi xong chạy Tools > SignQuest > World > Apply RPG Chest Art")]
        [SerializeField] private int style = -1;
        [Tooltip("4 khung mở nắp (đóng → mở), gán bằng Tools > SignQuest > World > Apply RPG Chest Art")]
        [SerializeField] private Sprite[] frames;

        protected override string Source => "chest";

        public int Style => style;
        public ChestLock Lock => lockMode;

        public void SetupArt(Sprite[] chestFrames) => frames = chestFrames;

        private bool HasFrames => frames != null && frames.Length == ChestArt.Frames && frames[0] != null && frames[ChestArt.Frames - 1] != null;

        /// <summary>The closed chest (popup picture).</summary>
        private Sprite Closed => HasFrames ? frames[0] : picture;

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
                Picture = Closed,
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
            ctx.Progress.Flags.Add(OpenedFlag(ctx.Progress));
            var chest = GetComponentInChildren<SpriteRenderer>();
            var pile = new List<RewardPiece>();
            bool scene = HasFrames && chest != null;
            if (scene)
            {
                // The world scene holds the reward show until the pile has landed (spec 2026-12-18 reward FX §5.3).
                ChestOpening.Play(chest, frames, rewardExp, rewardCoins, pile, null);
            }
            else
            {
                Sound.Play(SoundKeys.WorldChest);
                Tint(true);
            }
            // The thank-you only comes once the treasure has flown into the HUD.
            ctx.Reward(rewardExp, rewardCoins, null, scene ? RewardOrigin.Pile(pile) : null, () =>
            {
                if (this == null) return; // the scene went away meanwhile
                AfterReward(ctx, flows);
            });
        }

        private void AfterReward(GameContext ctx, GameFlows flows)
        {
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
                IntroBanner = SignFx.Texts.ThanksBanner,
                Sub = "Nhận quà rồi, cảm ơn một tiếng nào",
                Picture = Closed,
                Reward = $"{thankCoins} coin",
                TeachContext = $"Nhận quà rồi! Học {thank} để cảm ơn.",
                NextSign = _ => new SignPick(thank, "CẢM ƠN", !ctx.Progress.Contains(thank)),
                Done = thanked =>
                {
                    if (thanked) ctx.Reward(0, thankCoins, null);
                    ctx.Events.Raise(EventId);
                },
            });
        }

        /// <summary>Open chests show the open lid (old art: greyed out).</summary>
        private void Tint(bool opened)
        {
            if (HasFrames)
            {
                var chest = GetComponentInChildren<SpriteRenderer>();
                if (chest == null) return;
                chest.sprite = frames[ChestArt.Frame(opened)];
                chest.color = Color.white;
                return;
            }
            var color = opened ? new Color(0.6f, 0.6f, 0.6f) : Color.white;
            foreach (var r in GetComponentsInChildren<SpriteRenderer>()) r.color = color;
        }
    }
}
