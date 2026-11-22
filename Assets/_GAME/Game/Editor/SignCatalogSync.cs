using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SignQuest.UI;
using SignQuest.UI.Editor;
using UnityEditor;
using UnityEngine;

namespace SignQuest.Game.Editor
{
    /// <summary>What a catalog sync would change, and what is still missing.</summary>
    public sealed class SyncPlan
    {
        public List<string> Create = new List<string>();
        public List<string> MarkSupported = new List<string>();
        public List<string> MarkUnsupported = new List<string>();
        public List<string> MissingVideo = new List<string>();
        public List<string> MissingText = new List<string>();
    }

    /// <summary>
    /// Tools/SignQuest/Sync Sign Catalog: one <see cref="SignDefinition"/> per label of the recognizer (words + letters),
    /// <see cref="SignDefinition.ModelSupported"/> kept in step with the models, empty text filled from
    /// <see cref="SignSeed"/>, and a list of what is still missing.
    /// </summary>
    public static class SignCatalogSync
    {
        public const string SignsFolder = "Assets/_GAME/Game/Content/Signs";

        public static SyncPlan Plan(IEnumerable<SignData> existing, IEnumerable<string> modelGlyphs, ISet<string> videoGlyphs)
        {
            var plan = new SyncPlan();
            var model = new HashSet<string>(modelGlyphs ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            // An unreadable or empty labels file would mark every sign unsupported: refuse instead.
            if (model.Count == 0) throw new InvalidDataException("model has no labels");
            var videos = new HashSet<string>(videoGlyphs ?? new HashSet<string>(), StringComparer.OrdinalIgnoreCase);
            var have = new Dictionary<string, SignData>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in existing ?? Enumerable.Empty<SignData>())
                if (s != null && !string.IsNullOrWhiteSpace(s.Glyph)) have[s.Glyph.Trim()] = s;

            foreach (var glyph in modelGlyphs ?? Enumerable.Empty<string>())
            {
                if (!have.TryGetValue(glyph, out var sign)) plan.Create.Add(glyph);
                plan.MarkSupported.Add(glyph);
                if (!videos.Contains(glyph)) plan.MissingVideo.Add(glyph);
                if (sign != null && (string.IsNullOrWhiteSpace(sign.Meaning) || string.IsNullOrWhiteSpace(sign.Handshape)))
                    plan.MissingText.Add(glyph);
            }
            foreach (var glyph in have.Keys)
                if (!model.Contains(glyph)) plan.MarkUnsupported.Add(glyph);
            return plan;
        }

        [MenuItem("Tools/SignQuest/Sync Sign Catalog")]
        public static void Sync()
        {
            string root = Path.GetDirectoryName(Application.dataPath);
            var words = SignLabels.ParseWords(File.ReadAllText(Path.Combine(root, SignLabels.WordsPath)));
            var letters = SignLabels.ParseLetters(File.ReadAllText(Path.Combine(root, SignLabels.AlphabetPath)));
            var library = SignVideoLibraryBuilder.Build();
            var videos = new HashSet<string>(library.Entries.Where(e => e.Clip != null).Select(e => e.Glyph),
                StringComparer.OrdinalIgnoreCase);

            var kinds = new Dictionary<string, SignKind>(StringComparer.OrdinalIgnoreCase);
            foreach (var l in letters) kinds[l] = SignKind.Letter;
            foreach (var w in words) kinds[w] = SignKind.Word;
            if (kinds.Count == 0)
            {
                Debug.LogError($"[SignCatalog] No labels read from {SignLabels.WordsPath} / {SignLabels.AlphabetPath}; nothing changed");
                return;
            }

            EnsureFolder(SignsFolder);
            var assets = new Dictionary<string, SignDefinition>(StringComparer.OrdinalIgnoreCase);
            foreach (var guid in AssetDatabase.FindAssets("t:SignDefinition", new[] { SignsFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<SignDefinition>(path);
                if (asset == null) continue;
                if (string.IsNullOrWhiteSpace(asset.Glyph))
                {
                    Debug.LogWarning($"[SignCatalog] {path} has no glyph; skipped", asset);
                    continue;
                }
                string key = asset.Glyph.Trim();
                if (assets.ContainsKey(key))
                {
                    Debug.LogWarning($"[SignCatalog] {path} repeats glyph {key}; kept {AssetDatabase.GetAssetPath(assets[key])}", asset);
                    continue;
                }
                assets[key] = asset;
            }

            foreach (var glyph in kinds.Keys)
            {
                if (assets.ContainsKey(glyph)) continue;
                var asset = ScriptableObject.CreateInstance<SignDefinition>();
                asset.Glyph = glyph;
                asset.Kind = kinds[glyph];
                AssetDatabase.CreateAsset(asset, $"{SignsFolder}/{FileName(glyph)}.asset");
                assets[glyph] = asset;
            }

            foreach (var asset in assets.Values)
            {
                asset.ModelSupported = kinds.ContainsKey(asset.Glyph);
                ApplySeed(asset);
                EditorUtility.SetDirty(asset);
            }

            var plan = Plan(assets.Values.Select(a => a.ToData()), kinds.Keys, videos);
            var catalog = AssetDatabase.LoadAssetAtPath<SignCatalogAsset>(SignCatalogAsset.AssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<SignCatalogAsset>();
                AssetDatabase.CreateAsset(catalog, SignCatalogAsset.AssetPath);
            }
            catalog.Signs = assets.Values
                .OrderBy(a => a.Kind == SignKind.Letter ? 0 : 1)
                .ThenBy(a => a.Glyph, StringComparer.Ordinal)
                .ToList();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();

            Debug.Log($"[SignCatalog] {catalog.Signs.Count(s => s.ModelSupported)} signs " +
                      $"({letters.Count} letters, {words.Count} words)");
            if (plan.MarkUnsupported.Count > 0)
                Debug.LogWarning("[SignCatalog] No longer in the models (kept, turned off): " + string.Join(", ", plan.MarkUnsupported));
            if (plan.MissingVideo.Count > 0)
                Debug.LogWarning("[SignCatalog] No sample video: " + string.Join(", ", plan.MissingVideo));
            if (plan.MissingText.Count > 0)
                Debug.LogWarning($"[SignCatalog] No meaning / how-to-sign text ({plan.MissingText.Count}): " +
                                 string.Join(", ", plan.MissingText));
        }

        /// <summary>Fills only empty fields, so text written in the Inspector is never overwritten.</summary>
        internal static void ApplySeed(SignDefinition asset)
        {
            if (!SignSeed.All.TryGetValue(asset.Glyph, out var seed))
            {
                if (string.IsNullOrWhiteSpace(asset.Meaning) && asset.Kind == SignKind.Letter) asset.Meaning = "Chữ " + asset.Glyph;
                return;
            }
            if (string.IsNullOrWhiteSpace(asset.Meaning)) asset.Meaning = seed.Meaning;
            if (string.IsNullOrWhiteSpace(asset.Handshape)) asset.Handshape = seed.Handshape;
            if (string.IsNullOrWhiteSpace(asset.Location)) asset.Location = seed.Location;
            if (string.IsNullOrWhiteSpace(asset.Movement)) asset.Movement = seed.Movement;
            if (string.IsNullOrWhiteSpace(asset.SeenAt)) asset.SeenAt = seed.SeenAt;
            if (asset.Confusables == null || asset.Confusables.Count == 0)
                asset.Confusables = seed.Confusables.Select(c => new Confusable { Glyph = c.Glyph, Note = c.Note }).ToList();
            if (SignSeed.Core.Contains(asset.Glyph)) asset.Tier = SignTier.Core;
        }

        private static string FileName(string glyph) => glyph.Replace('/', '_').Replace('\\', '_');

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
