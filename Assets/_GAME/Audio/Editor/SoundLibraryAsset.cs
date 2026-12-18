using UnityEditor;
using UnityEngine;

namespace SignQuest.Audio.Editor
{
    /// <summary>Finds or makes Assets/Resources/SoundLibrary.asset (a new one starts with the Epic Toon FX sounds).</summary>
    public static class SoundLibraryAsset
    {
        public const string Path = "Assets/Resources/SoundLibrary.asset";

        public static SoundLibrary GetOrCreate()
        {
            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(Path);
            if (lib != null) return lib;
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            lib = ScriptableObject.CreateInstance<SoundLibrary>();
            AssetDatabase.CreateAsset(lib, Path);
            EtfxPrefill.Fill(lib);
            AssetDatabase.SaveAssets();
            SoundLibrary.ClearCache();
            Debug.Log("[Sound] Created " + Path);
            return lib;
        }
    }
}
