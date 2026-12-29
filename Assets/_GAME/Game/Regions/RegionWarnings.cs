using System;
using System.Collections.Generic;

namespace SignQuest.Game
{
    /// <summary>The "under the recommended level" toast is shown once per region per play session, not on every crossing.</summary>
    public sealed class RegionWarnings
    {
        private readonly HashSet<string> _warned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public bool ShouldWarn(string regionId) => _warned.Add(regionId ?? "");
    }
}
