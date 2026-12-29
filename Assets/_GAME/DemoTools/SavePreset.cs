using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SignQuest.Game.DemoTools
{
    /// <summary>
    /// A demo save state (kịch bản: S0–S3 and the scenes between): the book with per-sign stats, level, quest, world
    /// flags and where Pim stands. A preset may build on a <see cref="Base"/> and list only what it adds.
    /// </summary>
    [CreateAssetMenu(menuName = "SignQuest/Demo Save Preset", fileName = "SavePreset")]
    public sealed class SavePreset : ScriptableObject
    {
        [Tooltip("Preset nền: ký hiệu và cờ của nó được giữ, preset này chỉ ghi phần thêm/đổi")]
        public SavePreset Base;
        public PresetData Data = new PresetData();

        /// <summary>This preset with its bases merged in (a Base loop stops with a warning).</summary>
        public PresetData Flatten(List<string> warnings)
        {
            var chain = PresetSave.Chain(this, p => p.Base, out bool cyclic);
            if (cyclic) warnings?.Add($"[Demo] Preset {name}: Base vòng hoặc quá sâu, dừng ở {chain[0].name}");
            return PresetSave.Merge(chain.Select(p => p.Data).ToList());
        }
    }
}
