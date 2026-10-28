using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

namespace SignQuest.UI.Editor
{
    /// <summary>
    /// Builds <see cref="SignVideoLibrary"/> from the sign videos copied by Tools~/SignVideos/copy_sign_videos.py:
    /// Letters/&lt;GLYPH&gt;.mp4 and Words/&lt;GLYPH&gt;.mp4. Sets their import settings (no audio, no transcoding:
    /// the files are already H.264). Running it again keeps the asset's GUID.
    /// </summary>
    public static class SignVideoLibraryBuilder
    {
        public const string LibraryPath = SignVideoLibrary.AssetPath;
        public const string VideosRoot = "Assets/_GAME/Signs/Videos";

        private static readonly (string folder, SignKind kind)[] Folders =
        {
            ("Letters", SignKind.Letter),
            ("Words", SignKind.Word),
        };

        [MenuItem("Tools/SignQuest/UI/Build Sign Video Library")]
        public static SignVideoLibrary Build()
        {
            var entries = new List<SignVideoLibrary.Entry>();
            foreach (var (folder, kind) in Folders)
            {
                string dir = VideosRoot + "/" + folder;
                if (!AssetDatabase.IsValidFolder(dir)) continue;
                foreach (var guid in AssetDatabase.FindAssets("t:VideoClip", new[] { dir }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!path.EndsWith(".mp4")) continue;
                    ConfigureImporter(path);
                    var clip = AssetDatabase.LoadAssetAtPath<VideoClip>(path);
                    entries.Add(new SignVideoLibrary.Entry
                    {
                        Glyph = Path.GetFileNameWithoutExtension(path), Kind = kind, Clip = clip,
                    });
                }
            }

            var library = AssetDatabase.LoadAssetAtPath<SignVideoLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<SignVideoLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }
            library.SetEntries(entries);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log($"[UI] Sign video library: {library.Entries.Count} clips -> {LibraryPath}");
            return library;
        }

        private static void ConfigureImporter(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is VideoClipImporter importer)) return;
            var settings = importer.defaultTargetSettings;
            if (!importer.importAudio && !settings.enableTranscoding) return;
            importer.importAudio = false;
            settings.enableTranscoding = false;
            importer.defaultTargetSettings = settings;
            importer.SaveAndReimport();
        }
    }
}
