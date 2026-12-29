using System;
using System.Collections.Generic;
using UnityEngine;

namespace SignQuest.UI
{
    /// <summary>The player numbers the HUD shows: level, EXP toward the next level, and coins.</summary>
    public readonly struct RewardStats : IEquatable<RewardStats>
    {
        public readonly int Level;
        public readonly int Exp;
        public readonly int ExpMax;
        public readonly int Coins;

        public RewardStats(int level, int exp, int expMax, int coins)
        {
            Level = level;
            Exp = exp;
            ExpMax = expMax;
            Coins = coins;
        }

        public bool Equals(RewardStats o) => Level == o.Level && Exp == o.Exp && ExpMax == o.ExpMax && Coins == o.Coins;
        public override bool Equals(object obj) => obj is RewardStats o && Equals(o);
        public override int GetHashCode() => ((Level * 397 ^ Exp) * 397 ^ ExpMax) * 397 ^ Coins;
        public override string ToString() => $"Lv {Level} · EXP {Exp}/{ExpMax} · {Coins} coin";
    }

    public enum RewardOriginKind
    {
        /// <summary>The middle of the screen (lesson, practice, dialogue).</summary>
        Center,
        /// <summary>The quest tracker row on the HUD.</summary>
        Quest,
        /// <summary>A world object's spot on screen (Pim after a goblin).</summary>
        World,
        /// <summary>World pieces already on screen (the chest's treasure pile).</summary>
        Pile,
    }

    /// <summary>Where the treasure pieces of a reward come from.</summary>
    public sealed class RewardOrigin
    {
        public RewardOriginKind Kind { get; private set; }
        public Transform Target { get; private set; }
        public List<RewardPiece> Pieces { get; private set; }

        public static readonly RewardOrigin Center = new RewardOrigin { Kind = RewardOriginKind.Center };
        public static readonly RewardOrigin Quest = new RewardOrigin { Kind = RewardOriginKind.Quest };

        /// <summary>From <paramref name="target"/>'s spot on screen; null means the screen centre.</summary>
        public static RewardOrigin At(Transform target) =>
            target == null ? Center : new RewardOrigin { Kind = RewardOriginKind.World, Target = target };

        /// <summary>From world pieces (filled in later by the chest scene).</summary>
        public static RewardOrigin Pile(List<RewardPiece> pieces) =>
            new RewardOrigin { Kind = RewardOriginKind.Pile, Pieces = pieces ?? new List<RewardPiece>() };
    }

    public enum RewardPieceKind
    {
        Coin,
        Exp,
    }

    /// <summary>One treasure piece: flies to the coin box or the EXP bar and adds <see cref="Value"/> when it lands.</summary>
    public sealed class RewardPiece
    {
        public RewardPieceKind Kind;
        public int Value;
        public Sprite Sprite;
        /// <summary>Its world object while it lies in the chest's pile; destroyed when it takes off.</summary>
        public Transform World;
    }

    /// <summary>One reward to show: the HUD numbers before and after, what was gained, and where it flies from.</summary>
    public sealed class RewardFxRequest
    {
        public RewardStats Before;
        public RewardStats After;
        public int Exp;
        public int Coins;
        public RewardOrigin Origin = RewardOrigin.Center;
        /// <summary>Runs once when the reward has landed (or was cut short).</summary>
        public Action Done;

        public bool IsEmpty => Exp <= 0 && Coins <= 0;
    }

    /// <summary>The HUD the rewards fly into (the exploration HUD).</summary>
    public interface IRewardHud
    {
        /// <summary>False while a popup hides the HUD.</summary>
        bool Visible { get; }
        RectTransform CoinAnchor { get; }
        RectTransform ExpAnchor { get; }
        RectTransform LevelAnchor { get; }
        RectTransform QuestAnchor { get; }
        /// <summary>Shows these numbers now (the count-up drives it).</summary>
        void ShowStats(RewardStats s);
    }

    /// <summary>Draws the reward flights; in Play this is <see cref="SignFxLayer"/>.</summary>
    public interface IRewardFxPlayer
    {
        /// <summary>Kills the running flight's visuals.</summary>
        void Stop();
    }
}
