using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SignQuest.Game.Editor
{
    /// <summary>Tools/SignQuest/Validate Content: checks the chapter's quests, conversations and interactables.</summary>
    public static class ContentValidatorMenu
    {
        public const string QuestsFolder = "Assets/_GAME/Game/Content/Quests";

        [MenuItem("Tools/SignQuest/Validate Content")]
        public static void Run()
        {
            var issues = ContentValidator.Validate(Snapshot());
            foreach (var issue in issues)
            {
                string line = $"[Validate] {issue.Where}: {issue.Message}";
                if (issue.Level == IssueLevel.Error) Debug.LogError(line);
                else Debug.LogWarning(line);
            }
            int errors = issues.Count(i => i.Level == IssueLevel.Error);
            Debug.Log($"[Validate] {errors} lỗi, {issues.Count - errors} cảnh báo");
        }

        /// <summary>The content as plain data: opens the content scene additively for a moment if it is not loaded.</summary>
        public static ContentSnapshot Snapshot()
        {
            var snapshot = new ContentSnapshot();
            var catalogAsset = AssetDatabase.LoadAssetAtPath<SignCatalogAsset>(SignCatalogAsset.AssetPath);
            snapshot.Catalog = catalogAsset != null ? catalogAsset.Build() : new SignCatalog(null);
            snapshot.Quests = AssetDatabase.FindAssets("t:QuestDefinition", new[] { QuestsFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<QuestDefinition>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(q => q != null)
                .Select(q => q.ToData())
                .ToList();

            var scene = SceneManager.GetSceneByPath(Chapter01ContentBuilder.ScenePath);
            bool opened = false;
            if (!scene.IsValid() || !scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(Chapter01ContentBuilder.ScenePath, OpenSceneMode.Additive);
                opened = true;
            }
            try
            {
                var roots = scene.GetRootGameObjects();
                foreach (var spot in roots.SelectMany(r => r.GetComponentsInChildren<Interactable>(true)))
                {
                    snapshot.Spots.Add(spot.Describe());
                    if (spot is DungeonGateSpot gate && gate.Destination != null) snapshot.Destinations.Add(gate.Destination.position);
                    if (spot is ShrineSpot shrine) snapshot.Destinations.Add(shrine.RespawnPosition);
                }
                var byId = new Dictionary<string, RegionData>();
                foreach (var area in roots.SelectMany(r => r.GetComponentsInChildren<AreaTrigger>(true)).Where(a => a.Region != null))
                {
                    string id = area.Region.Id ?? "";
                    if (!byId.TryGetValue(id, out var data)) byId[id] = data = area.Region.ToData();
                    snapshot.Areas.Add((data, area.WorldRect));
                }
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
            return snapshot;
        }
    }
}
