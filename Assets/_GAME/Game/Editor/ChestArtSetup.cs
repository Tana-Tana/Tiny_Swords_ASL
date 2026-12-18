using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SignQuest.Game.Editor
{
    /// <summary>
    /// Puts the RPG Chests art (4 lid frames, spec 2026-12-18 reward FX) on the chests: Tools > SignQuest > World >
    /// Apply RPG Chest Art for the open scenes; <see cref="Chapter01ContentBuilder"/> calls <see cref="Apply"/> too.
    /// Running it again changes nothing (the size is matched only when the old icon is replaced).
    /// </summary>
    public static class ChestArtSetup
    {
        public const string Sheet = "Assets/_GAME/Texture/Chest/RPG Chests.png";
        private const string Prefix = "RPG Chests_";

        [MenuItem("Tools/SignQuest/World/Apply RPG Chest Art")]
        public static void ApplyAll()
        {
            int n = 0;
            foreach (var spot in Object.FindObjectsByType<ChestSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (Apply(spot)) n++;
            Debug.Log($"[Chest] art applied to {n} chests");
        }

        /// <summary>Gives <paramref name="spot"/> its style's 4 frames and shows the closed one at the old icon's width.</summary>
        public static bool Apply(ChestSpot spot)
        {
            if (spot == null) return false;
            var frames = Frames(spot.Style >= 0 ? spot.Style : ChestArt.DefaultStyle(spot.Lock));
            if (frames == null)
            {
                Debug.LogWarning("[Chest] RPG Chests sprites not found at " + Sheet);
                return false;
            }
            Undo.RecordObject(spot, "Apply chest art");
            spot.SetupArt(frames);
            EditorUtility.SetDirty(spot);
            var sr = spot.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null)
            {
                Undo.RecordObject(sr, "Apply chest art");
                Undo.RecordObject(sr.transform, "Apply chest art");
                bool replacing = sr.sprite != null && !sr.sprite.name.StartsWith(Prefix);
                float oldWidth = sr.sprite != null ? sr.sprite.bounds.size.x : 0f;
                sr.sprite = frames[0];
                sr.color = Color.white;
                float newWidth = frames[0].bounds.size.x;
                if (replacing && oldWidth > 0f && newWidth > 0f) sr.transform.localScale *= oldWidth / newWidth;
                EditorUtility.SetDirty(sr);
                EditorUtility.SetDirty(sr.transform);
            }
            if (spot.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(spot.gameObject.scene);
            return true;
        }

        private static Sprite[] Frames(int style)
        {
            ConfigureSheet();
            var sprites = new Dictionary<string, Sprite>();
            foreach (var s in AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>()) sprites[s.name] = s;
            var frames = new Sprite[ChestArt.Frames];
            for (int f = 0; f < ChestArt.Frames; f++)
                if (!sprites.TryGetValue(Prefix + ChestArt.Index(Mathf.Clamp(style, 0, ChestArt.Styles - 1), f), out frames[f]))
                    return null;
            return frames;
        }

        /// <summary>Pixel art: crisp (point filter) and uncompressed; the existing slices stay.</summary>
        private static void ConfigureSheet()
        {
            if (!(AssetImporter.GetAtPath(Sheet) is TextureImporter importer)) return;
            if (importer.filterMode == FilterMode.Point && importer.textureCompression == TextureImporterCompression.Uncompressed) return;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
