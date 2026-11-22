using System.Collections.Generic;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>Which region a world position is in: the smallest area box that contains it, or none.</summary>
    public sealed class RegionMap
    {
        private readonly List<(RegionData region, Rect area)> _areas = new List<(RegionData, Rect)>();

        public RegionMap(IEnumerable<(RegionData region, Rect area)> areas)
        {
            if (areas == null) return;
            foreach (var a in areas)
                if (a.region != null && a.area.width > 0f && a.area.height > 0f)
                    _areas.Add(a);
        }

        public IReadOnlyList<(RegionData region, Rect area)> Areas => _areas;

        public RegionData Locate(Vector2 p)
        {
            RegionData best = null;
            float bestSize = float.MaxValue;
            foreach (var (region, area) in _areas)
            {
                if (!area.Contains(p)) continue;
                float size = area.width * area.height;
                if (size >= bestSize) continue;
                best = region;
                bestSize = size;
            }
            return best;
        }
    }
}
