using System.IO;
using SignQuest.Game;
using SignQuest.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > SignQuest > Combat: the FX library the fight director loads from Resources, and the CombatDemo scene
/// (map + one goblin + encounter popup + webcam recognizer) to try the goblin behaviour and the sign-blow cinematic.
/// </summary>
public static class CombatDemoBuilder
{
    public const string LibraryPath = "Assets/Resources/CombatFxLibrary.asset";
    public const string ScenePath = "Assets/_GAME/Scenes/CombatDemo.unity";

    private const string Etfx = "Assets/Epic Toon FX/Prefabs";
    private const string UiRoot = "Assets/_GAME/UI";
    private const string GoblinPrefab = "Assets/HeroEditor4D/FantasyHeroes/Prefabs/Goblin.prefab";
    // Bangers 2.100 with full Vietnamese, built by Tools/SignQuest/UI/Build Sign FX Library (same font as the sign FX).
    private const string PraiseFont = "Assets/_GAME/UI/Fonts/FX_Bangers SDF.asset";
    private const string BodyFont = PraiseFont;
    private const string VideoLibrary = "Assets/_GAME/Signs/SignVideoLibrary.asset";

    /// <summary>Key, ETFX prefab file name, scale in the 2D world.</summary>
    private static readonly (string key, string prefab, float scale)[] Fx =
    {
        ("notice", "WarningExclamation", 1.1f),
        ("engage", "RoundHitYellow", 0.45f),
        ("charge.normal", "MagicChargeBlue", 0.35f),
        ("charge.strong", "MagicChargeYellow", 0.4f),
        ("charge.perfect", "MagicChargeYellow", 0.5f),
        ("aura.perfect", "LevelupCylinderYellow", 0.35f),
        ("missile.normal", "MagicMissileSoftBlue", 0.35f),
        ("missile.strong", "FireballMissileFire", 0.55f),
        ("missile.perfect", "NovaMissileFire", 0.65f),
        ("impact.normal", "ToonPunchMedium", 0.55f),
        ("impact2.normal", "RoundHitBlue", 0.6f),
        ("impact.strong", "ToonPunchHeavy", 0.7f),
        ("impact2.strong", "StarExplosionOrange", 0.7f),
        ("word.strong", "Pow", 0.55f),
        ("impact.perfect", "ToonRadialPunchExtreme", 0.85f),
        ("impact2.perfect", "StarIntenseExplosionOrange", 0.85f),
        ("word.perfect", "KaPow", 0.65f),
        ("pillar.perfect", "MagicPillarBlastYellow", 0.55f),
        ("stun", "StunnedCirclingStars", 0.3f),
        ("death", "SoulCuteDeath", 0.45f),
        ("death2", "GlitterExplosionYellow", 0.45f),
        ("victory", "LevelupNovaYellow", 0.35f),
        ("player.hurt", "RoundHitRed", 0.4f),
        ("dash", "StarPoof", 0.25f),
        // Random sign skills (scale x tier size 0.85 / 1.1 / 1.35). "big" is the headline blast: the biggest,
        // scariest explosion of the element, spawned at the goblin's feet so it rises over him.
        ("s.fire.charge", "MagicChargeYellow", 0.45f),
        ("s.fire.fly", "FireballMissileFire", 0.8f),
        ("s.fire.big", "NukeVerticalExplosionFire", 0.8f),
        ("s.fire.hit", "ExplosionFireballFire", 1f),
        ("s.fire.hit2", "NovaFireRed", 0.8f),
        ("s.meteor.charge", "MagicCircleYellow", 0.45f),
        ("s.meteor.fly", "FireballSharpMissileFire", 1.3f),
        ("s.meteor.big", "NukeExplosionFire", 0.8f),
        ("s.meteor.hit", "ExplosionFireballSharpFire", 1.1f),
        ("s.meteor.hit2", "ToonBodySlam", 0.9f),
        ("s.meteor.after", "DustDirtyPoof", 1.1f),
        ("s.poison.charge", "MagicChargeGreen", 0.45f),
        ("s.poison.fly", "LiquidMissileAcid", 0.8f),
        ("s.poison.big", "NukeExplosionGreen", 0.8f),
        ("s.poison.hit", "LiquidExplosionAcidBig", 0.8f),
        ("s.poison.hit2", "PoisonSkullExplosion", 0.9f),
        ("s.poison.after", "StinkyCloud", 0.8f),
        ("s.thunder.charge", "MagicChargeBlue", 0.45f),
        ("s.thunder.fly", "LightningOrbSharpBlue", 0.7f),
        ("s.thunder.big", "NukeVerticalExplosionBlue", 0.6f),
        ("s.thunder.hit", "LightningBlastBlue", 1f),
        ("s.thunder.hit2", "LightningExplosionBlue", 1f),
        ("s.thunder.after", "NovaLightningBlue", 0.8f),
        ("s.dark.charge", "MagicChargeBlue", 0.45f),
        ("s.dark.fly", "MysticMissilePurple", 0.9f),
        ("s.dark.big", "NukeExplosionPink", 0.8f),
        ("s.dark.hit", "MysticExplosionDark", 1.1f),
        ("s.dark.hit2", "SoulExplosionPurple", 1f),
        ("s.dark.after", "VortexPortalPurple", 0.7f),
        ("s.frost.charge", "MagicChargeBlue", 0.45f),
        ("s.frost.fly", "FrostMissile", 0.8f),
        ("s.frost.big", "NukeExplosionBlue", 0.8f),
        ("s.frost.hit", "FrostExplosion", 1.1f),
        ("s.frost.hit2", "NovaFrost", 0.8f),
        ("s.frost.after", "SnowExplosion", 1f),
        // K.O.: the finishing blast.
        ("ko.nova", "ExplosionNovaFire", 0.9f),
        ("ko.pillar", "MagicPillarBlastYellow", 0.9f),
        ("ko.ring", "LevelupNovaYellow", 0.8f),
        ("ko.confetti", "ConfettiBlastRainbow", 0.7f),
        ("ko.word", "Boom", 0.8f),
        // Loot after a K.O., at Pim.
        ("loot.coins", "GoldCoinBlast", 0.6f),
        ("loot.glow", "LevelupCylinderYellow", 0.45f),
        ("loot.spark", "GlitterExplosionYellow", 0.3f),
        // Rewards: chest opening and level-up (spec 2026-12-18 reward FX).
        ("chest.rays", "TreasureChestGlowRays", 0.5f),
        ("chest.unbox", "UnboxExplosion", 0.5f),
        ("chest.coins", "GoldCoinFountain", 0.5f),
        ("chest.sparkle", "ItemSparkleYellow", 0.4f),
        ("levelup.nova", "LevelupNovaYellow", 0.45f),
        // A beaten goblin coming back.
        ("respawn", "RespawnExplosion", 1f),
        ("respawn2", "MagicPillarBlastGreen", 0.7f),
        // Hold H: heal.
        ("heal.field", "HealField", 0.5f),
        ("heal.tick", "HealOnce", 0.45f),
        ("heal.burst", "HealNova", 0.5f),
        ("goblin.slam", "ToonBodySlam", 0.4f),
        ("goblin.dust", "RoundHitRed", 0.5f),
        ("impact.flash", "FlashExplosionYellow", 0.4f),
    };

    [MenuItem("Tools/SignQuest/Combat/Build FX Library")]
    public static CombatFxLibrary BuildLibrary()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath) ?? "Assets/Resources");
        var lib = AssetDatabase.LoadAssetAtPath<CombatFxLibrary>(LibraryPath);
        if (lib == null)
        {
            lib = ScriptableObject.CreateInstance<CombatFxLibrary>();
            AssetDatabase.CreateAsset(lib, LibraryPath);
        }
        lib.Entries.Clear();
        foreach (var (key, prefab, scale) in Fx)
        {
            var go = FindPrefab(prefab);
            if (go == null) Debug.LogWarning($"[Combat] ETFX prefab {prefab} not found for {key}");
            lib.Entries.Add(new CombatFxLibrary.Entry { Key = key, Prefab = go, Scale = scale });
        }
        lib.PraiseFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PraiseFont);
        lib.BodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFont);
        EditorUtility.SetDirty(lib);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Combat] FX library written to {LibraryPath} ({lib.Entries.Count} effects)");
        return lib;
    }

    private static GameObject FindPrefab(string fileName)
    {
        foreach (var guid in AssetDatabase.FindAssets(fileName + " t:Prefab", new[] { Etfx }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == fileName) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        return null;
    }

    [MenuItem("Tools/SignQuest/Combat/Build Combat Demo Scene")]
    public static void BuildScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildLibrary();
        string[] paths =
        {
            UiRoot + "/Prefabs/SignInput.prefab", UiRoot + "/Prefabs/UIRoot.prefab", UiRoot + "/Prefabs/Shared/Toast.prefab",
            UiRoot + "/Prefabs/Shared/KeyPrompt.prefab", UiRoot + "/Prefabs/Popup_Practice.prefab",
            UiRoot + "/Prefabs/Popup_Encounter.prefab", UiRoot + "/Prefabs/Popup_LearnSign.prefab", GoblinPrefab,
        };
        var p = new GameObject[paths.Length];
        for (int i = 0; i < paths.Length; i++)
        {
            p[i] = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
            if (p[i] != null) continue;
            Debug.LogError($"[Combat] {paths[i]} missing (run the Tools/SignQuest UI builders first)");
            return;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // Load after NewScene: it unloads unused assets.
        var catalog = AssetDatabase.LoadAssetAtPath<SignCatalogAsset>(SignCatalogAsset.AssetPath);
        var videos = AssetDatabase.LoadAssetAtPath<SignVideoLibrary>(VideoLibrary);
        for (int i = 0; i < paths.Length; i++) p[i] = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);

        Place(p[0], null); // recognizer + camera feed + SignInputService
        var uiRoot = Place(p[1], null);
        var hudCanvas = uiRoot.transform.Find("HUDCanvas");
        var popups = uiRoot.transform.Find("PopupCanvas");
        var toasts = uiRoot.transform.Find("ToastCanvas");
        Place(p[2], toasts);
        var keyPrompt = Place(p[3], hudCanvas);
        keyPrompt.SetActive(false);
        var practice = Place(p[4], popups);
        var encounter = Place(p[5], popups);
        var learn = Place(p[6], popups); // the lesson opens over the fight: drawn last

        var root = new GameObject("CombatDemo");
        var interaction = root.AddComponent<InteractionController>();
        Assign(interaction, "keyPrompt", keyPrompt.GetComponent<KeyPrompt>());
        var demo = root.AddComponent<CombatDemo>();
        Assign(demo, "encounter", encounter.GetComponent<EncounterScreen>());
        Assign(demo, "learn", learn.GetComponent<LearnSignScreen>());
        Assign(demo, "practice", practice.GetComponent<PracticeScreen>());
        Assign(demo, "interaction", interaction);
        Assign(demo, "catalog", catalog);
        Assign(demo, "videos", videos);
        Assign(demo, "goblinPrefab", p[7]);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuild(ScenePath);
        Debug.Log($"[Combat] Scene written to {ScenePath}. Play it: Map.unity loads on top, a goblin appears near Pim.");
    }

    private static GameObject Place(GameObject prefab, Transform parent)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = prefab.name;
        return go;
    }

    private static void Assign(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null)
        {
            Debug.LogError($"[Combat] {target.GetType().Name}.{field} not found");
            return;
        }
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddToBuild(string path)
    {
        var scenes = EditorBuildSettings.scenes;
        foreach (var s in scenes)
            if (s.path == path)
                return;
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes) { new EditorBuildSettingsScene(path, true) };
        EditorBuildSettings.scenes = list.ToArray();
    }
}
