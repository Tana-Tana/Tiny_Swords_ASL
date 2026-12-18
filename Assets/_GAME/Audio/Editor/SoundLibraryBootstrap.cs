using UnityEditor;

namespace SignQuest.Audio.Editor
{
    /// <summary>
    /// Makes Assets/Resources/SoundLibrary.asset as soon as the Editor loads, if it is missing. Combat turned off the
    /// Epic Toon FX prefabs' own AudioSources, so without the library (and its prefilled ETFX sounds) spells go silent.
    /// </summary>
    [InitializeOnLoad]
    internal static class SoundLibraryBootstrap
    {
        static SoundLibraryBootstrap()
        {
            EditorApplication.delayCall += EnsureAsset;
        }

        private static void EnsureAsset()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.LoadAssetAtPath<SoundLibrary>(SoundLibraryAsset.Path) != null) return;
            SoundLibraryAsset.GetOrCreate();
        }
    }
}
