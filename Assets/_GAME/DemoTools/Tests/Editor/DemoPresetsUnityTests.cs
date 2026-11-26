using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SignQuest.Game.DemoTools.Editor;
using SignQuest.Game.Editor;
using UnityEditor;
using UnityEngine;

namespace SignQuest.Game.DemoTools.Tests
{
    /// <summary>The real preset assets against the real catalog and map layout (Unity's Test Runner only).</summary>
    [Category("NeedsUnity")]
    public sealed class DemoPresetsUnityTests
    {
        private static IEnumerable<(int scene, SavePreset preset)> Presets() =>
            Enumerable.Range(1, DemoDirector.SceneCount).Select(n => (n, DemoSceneSetup.FindPreset(n)));

        [Test]
        public void PresetsFolder_HasTheExactNameTheCodeUses()
        {
            // A case-sensitive checkout (Linux, macOS) would not find "Presets" if the folder is spelled otherwise.
            var parent = System.IO.Path.Combine(Application.dataPath, "_GAME", "DemoTools");
            var names = System.IO.Directory.GetDirectories(parent).Select(System.IO.Path.GetFileName).ToList();
            CollectionAssert.Contains(names, System.IO.Path.GetFileName(DemoSceneSetup.PresetsFolder));
        }

        [Test]
        public void AllNinePresetsExist_AndChainResolves()
        {
            foreach (var (scene, preset) in Presets())
            {
                Assert.IsNotNull(preset, $"scene {scene}: no preset");
                var warnings = new List<string>();
                preset.Flatten(warnings);
                Assert.IsEmpty(warnings, $"scene {scene}: " + string.Join(" | ", warnings));
            }
        }

        [Test]
        public void Signs_AllResolveInCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SignCatalogAsset>(SignCatalogAsset.AssetPath).Build();
            foreach (var (scene, preset) in Presets())
            {
                var warnings = new List<string>();
                var save = PresetSave.ToSaveData(preset.Flatten(warnings), catalog, warnings);
                Assert.IsEmpty(warnings, $"scene {scene}: " + string.Join(" | ", warnings));
                Assert.AreEqual(preset.Flatten(null).Signs.Count, save.Signs.Count, $"scene {scene}");
            }
        }

        [Test]
        public void Positions_InsideARegion()
        {
            var regions = new[] { Chapter01Layout.Village, Chapter01Layout.Outskirts, Chapter01Layout.Castle, Chapter01Layout.Island, Chapter01Layout.Dungeon, Chapter01Layout.Antechamber };
            foreach (var (scene, preset) in Presets())
            {
                var d = preset.Flatten(null);
                if (!d.HasPosition) continue;
                Assert.IsTrue(regions.Any(r => r.Contains((Vector2)d.Position)), $"scene {scene}: {d.Position} is outside every region");
            }
        }
    }
}
