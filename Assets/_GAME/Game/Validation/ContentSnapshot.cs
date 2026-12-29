using System.Collections.Generic;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>A sign named by content, with its fallback; optional ones (a monster's pool) only warn when unusable.</summary>
    public readonly struct SignRef
    {
        public readonly string Sign;
        public readonly string Fallback;
        public readonly bool Optional;

        public SignRef(string sign, string fallback = null, bool optional = false)
        {
            Sign = sign;
            Fallback = fallback;
            Optional = optional;
        }
    }

    /// <summary>What the validator needs to know about one interactable of the content scene.</summary>
    public sealed class SpotInfo
    {
        public string Name;
        public string Type;
        public string EventId;
        public Vector2 Position;
        public List<SignRef> Signs = new List<SignRef>();
        /// <summary>Every event it can raise (its own, and its dialogue's choices).</summary>
        public List<string> Raises = new List<string>();
    }

    /// <summary>All the chapter's content, as plain data, for <see cref="ContentValidator"/>.</summary>
    public sealed class ContentSnapshot
    {
        public SignCatalog Catalog;
        public List<QuestData> Quests = new List<QuestData>();
        public List<SpotInfo> Spots = new List<SpotInfo>();
        public List<(RegionData region, Rect area)> Areas = new List<(RegionData, Rect)>();
        /// <summary>Where warps put Pim (dungeon door targets, shrine respawns): must be inside a region too.</summary>
        public List<Vector2> Destinations = new List<Vector2>();
    }

    public enum IssueLevel
    {
        Error,
        Warning,
    }

    public sealed class ContentIssue
    {
        public IssueLevel Level;
        /// <summary>The object or quest at fault: "BaVu", "M03 bước 2".</summary>
        public string Where;
        public string Message;

        public override string ToString() => $"{Level}: {Where}: {Message}";
    }
}
