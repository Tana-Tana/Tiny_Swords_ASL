using System;
using System.Collections.Generic;
using SignQuest.UI;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>One "Ở ĐÂY CÓ" line on the region's banner: "Học Viện · Dạy chữ B, C, L, I".</summary>
    [Serializable]
    public sealed class RegionPoint
    {
        public AreaPointKind Kind;
        public string Name;
        public string Detail;
        [Tooltip("Thứ bí mật (rương ẩn): vẽ mờ")]
        public bool Hidden;
    }

    /// <summary>A region as plain data (the <see cref="RegionDefinition"/> asset copies itself into one).</summary>
    public sealed class RegionData
    {
        public string Id;
        public string Name;
        public string Subtitle;
        public string Chapter;
        public int RecommendedLevel = 1;
        public List<RegionPoint> Points = new List<RegionPoint>();
    }
}
