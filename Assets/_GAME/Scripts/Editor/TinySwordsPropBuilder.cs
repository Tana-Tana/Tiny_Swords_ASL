using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

// Dựng prefab đặt lên map vào Assets/_GAME/Prefabs/Environment/<Nhóm>:
// trang trí, lính canh, thợ, nhà cửa, tài nguyên và variant của NPC trong Assets/_GAME/Prefabs/NPC.
// Gốc prefab đặt ở chân vật (sắp xếp trước/sau theo trục Y), sprite + Animator nằm ở con "Visual".
public static class TinySwordsPropBuilder
{
    public const string PrefabRoot = "Assets/_GAME/Prefabs/Environment";
    public static readonly string[] Factions = { "Black", "Blue", "Purple", "Red", "Yellow" };

    private const string TS = "Assets/Tiny Swords";
    private const string Deco = TS + "/Terrain/Decorations";
    private const string Res = TS + "/Pawn and Resources";
    private const string NpcFolder = "Assets/_GAME/Prefabs/NPC";

    private enum ColliderKind { None, Box, Capsule, Circle, AutoBuilding }

    private class PropDef
    {
        public string Folder, Name, Texture, Controller, StartState;
        public MapProp.Placement Placement;
        public ColliderKind Collider;
        public Vector2 ColliderSize, ColliderOffset;
        public float FootInset;   // dời điểm chân lên chút (gốc cây không nằm sát mép ảnh)
        public bool Drift, FlipX;
    }

    [MenuItem("Tools/Tiny Swords/Build Prop Prefabs")]
    public static void BuildAll()
    {
        EnsureYSort();
        var defs = Definitions();
        var built = defs.Count(BuildPrefab);
        var npcs = BuildNpcVariants();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[TinySwordsProps] Đã dựng {built} prefab + {npcs} variant NPC trong {PrefabRoot}");
    }

    private static List<PropDef> Definitions()
    {
        var list = new List<PropDef>();

        // ---- trang trí thiên nhiên ----
        for (var i = 1; i <= 4; i++)
        {
            list.Add(new PropDef
            {
                Folder = "Bushes", Name = $"Bush_{i}", Texture = $"{Deco}/Bushes/Bush {i}.png",
                Controller = $"{Deco}/Bushes/Bush {i} Animation/Bush {i}.controller",
                Collider = ColliderKind.Box, ColliderSize = new Vector2(1.0f, 0.45f), ColliderOffset = new Vector2(0, 0.22f),
            });
            list.Add(new PropDef
            {
                Folder = "Trees", Name = $"Tree_{i}", Texture = $"{Res}/Wood/Trees/Tree{i}.png",
                Controller = $"{Res}/Wood/Trees/Tree {i} Animation/Tree {i}.controller", StartState = "Idle",
                Collider = ColliderKind.Capsule, ColliderSize = new Vector2(0.9f, 0.45f), ColliderOffset = new Vector2(0, 0.22f),
                FootInset = 0.1f,
            });
            list.Add(new PropDef
            {
                Folder = "Rocks", Name = $"Rock_{i}", Texture = $"{Deco}/Rocks/Rock{i}.png",
                Collider = ColliderKind.Box, ColliderSize = new Vector2(0.7f, 0.35f), ColliderOffset = new Vector2(0, 0.17f),
            });
            list.Add(new PropDef
            {
                Folder = "WaterRocks", Name = $"WaterRock_{i}", Texture = $"{Deco}/Rocks in the Water/Water Rocks_0{i}.png",
                Controller = $"{Deco}/Rocks in the Water/Rock {i} Animation/Rock {i}.controller",
                Placement = MapProp.Placement.Water,
                Collider = ColliderKind.Circle, ColliderSize = new Vector2(0.35f, 0), ColliderOffset = new Vector2(0, 0.3f),
            });
        }
        foreach (var flip in new[] { false, true })
            list.Add(new PropDef
            {
                Folder = "Ducks", Name = flip ? "Duck_Left" : "Duck_Right", Texture = $"{Deco}/Rubber Duck/Rubber duck.png",
                Controller = $"{Deco}/Rubber Duck/Rubber duck.controller", Placement = MapProp.Placement.Water, FlipX = flip,
            });
        for (var i = 1; i <= 8; i++)
            list.Add(new PropDef
            {
                Folder = "Clouds", Name = $"Cloud_{i}", Texture = $"{Deco}/Clouds/Clouds_0{i}.png",
                Placement = MapProp.Placement.Sky, Drift = true,
            });

        // ---- lính canh, thợ, nhà cửa theo màu phe ----
        var unitTextures = new Dictionary<string, string>
        {
            ["Warrior"] = "Warrior_Idle.png", ["Archer"] = "Archer_Idle.png", ["Lancer"] = "Lancer_Idle.png", ["Monk"] = "Idle.png",
        };
        var buildings = new[] { "Castle", "Tower", "Barracks", "Archery", "Monastery", "House1", "House2", "House3" };
        foreach (var color in Factions)
        {
            foreach (var (unit, tex) in unitTextures)
            {
                var folder = $"{TS}/Units/{color} Units/{unit}";
                list.Add(new PropDef
                {
                    Folder = $"Guards_{unit}", Name = $"{unit}_{color}", Texture = $"{folder}/{tex}",
                    Controller = FindController(folder), StartState = "Idle",
                    Collider = ColliderKind.Box, ColliderSize = new Vector2(0.6f, 0.35f), ColliderOffset = new Vector2(0, 0.17f),
                });
            }

            var pawn = $"{Res}/Pawn/{color} Pawn";
            list.Add(new PropDef
            {
                Folder = "Workers", Name = $"Pawn_{color}", Texture = $"{pawn}/Pawn_Idle.png",
                Controller = FindController(pawn), StartState = "Idle",
                Collider = ColliderKind.Box, ColliderSize = new Vector2(0.5f, 0.3f), ColliderOffset = new Vector2(0, 0.15f),
            });

            foreach (var b in buildings)
                list.Add(new PropDef
                {
                    Folder = b.StartsWith("House") ? "Houses" : b, Name = $"{b}_{color}",
                    Texture = $"{TS}/Buildings/{color} Buildings/{b}.png", Collider = ColliderKind.AutoBuilding,
                });
        }

        // ---- tài nguyên ----
        for (var i = 1; i <= 6; i++)
            list.Add(new PropDef
            {
                Folder = "Resources", Name = $"GoldStone_{i}", Texture = $"{Res}/Gold/Gold Stones/Gold Stone {i}.png",
                Controller = $"{Res}/Gold/Gold Stones/Gold Stone {i} Animation/Gold Stone {i}.controller", StartState = "Static",
                Collider = ColliderKind.AutoBuilding,
            });
        list.Add(new PropDef
        {
            Folder = "Resources", Name = "GoldPile", Texture = $"{Res}/Gold/Gold Resource/Gold_Resource.png",
            Collider = ColliderKind.Box, ColliderSize = new Vector2(0.6f, 0.3f), ColliderOffset = new Vector2(0, 0.15f),
        });
        list.Add(new PropDef
        {
            Folder = "Resources", Name = "MeatPile", Texture = $"{Res}/Meat/Meat Resource/Meat Resource.png",
            Collider = ColliderKind.Box, ColliderSize = new Vector2(0.6f, 0.3f), ColliderOffset = new Vector2(0, 0.15f),
        });
        for (var i = 1; i <= 4; i++)
            list.Add(new PropDef
            {
                Folder = "Resources", Name = $"Stump_{i}", Texture = $"{Res}/Wood/Trees/Stump {i}.png",
                Collider = ColliderKind.Box, ColliderSize = new Vector2(0.7f, 0.35f), ColliderOffset = new Vector2(0, 0.17f),
            });
        list.Add(new PropDef
        {
            Folder = "Resources", Name = "Sheep", Texture = $"{Res}/Meat/Sheep/Sheep_Idle.png",
            Controller = $"{Res}/Meat/Sheep/Sheep Animations/Sheep.controller", StartState = "Idle",
            Collider = ColliderKind.Box, ColliderSize = new Vector2(0.7f, 0.3f), ColliderOffset = new Vector2(0, 0.15f),
        });

        return list;
    }

    private static bool BuildPrefab(PropDef d)
    {
        var sprite = FirstFrame(d.Texture);
        if (!sprite) { Debug.LogError($"[TinySwordsProps] Không thấy sprite {d.Texture}"); return false; }

        var root = new GameObject(d.Name);
        root.AddComponent<SortingGroup>();
        var prop = root.AddComponent<MapProp>();
        var so = new SerializedObject(prop);
        so.FindProperty("placement").enumValueIndex = (int)d.Placement;
        so.ApplyModifiedPropertiesWithoutUndo();

        var visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.flipX = d.FlipX;

        // dời Visual lên để hàng pixel thấp nhất (chân vật) chạm gốc prefab
        var opaque = OpaqueRect(sprite);
        var ppu = sprite.pixelsPerUnit;
        var footY = (sprite.pivot.y - opaque.yMin) / ppu - d.FootInset;
        visual.transform.localPosition = d.Placement == MapProp.Placement.Sky ? Vector3.zero : new Vector3(0, footY, 0);

        if (d.Controller != null) AttachAnimator(visual, d);
        AddCollider(root, d, opaque, sprite);
        if (d.Drift) root.AddComponent<CloudDrift>();

        var folder = $"{PrefabRoot}/{d.Folder}";
        Directory.CreateDirectory(folder);
        PrefabUtility.SaveAsPrefabAsset(root, $"{folder}/{d.Name}.prefab");
        Object.DestroyImmediate(root);
        return true;
    }

    private static void AttachAnimator(GameObject visual, PropDef d)
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(d.Controller);
        if (!ctrl) { Debug.LogWarning($"[TinySwordsProps] Không thấy controller {d.Controller}"); return; }

        var machine = ctrl.layers[0].stateMachine;
        var state = (d.StartState != null ? machine.states.Select(s => s.state).FirstOrDefault(s => s.name.Contains(d.StartState)) : null)
                    ?? machine.defaultState;
        if (state && state.motion is AnimationClip clip) SetLoop(clip);

        visual.AddComponent<Animator>().runtimeAnimatorController = ctrl;
        var rnd = visual.AddComponent<RandomAnimStart>();
        var so = new SerializedObject(rnd);
        so.FindProperty("startState").stringValue = state ? state.name : "";
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddCollider(GameObject root, PropDef d, Rect opaque, Sprite sprite)
    {
        switch (d.Collider)
        {
            case ColliderKind.Box:
                var box = root.AddComponent<BoxCollider2D>();
                box.size = d.ColliderSize; box.offset = d.ColliderOffset;
                break;
            case ColliderKind.Capsule:
                var cap = root.AddComponent<CapsuleCollider2D>();
                cap.direction = CapsuleDirection2D.Horizontal;
                cap.size = d.ColliderSize; cap.offset = d.ColliderOffset;
                break;
            case ColliderKind.Circle:
                var circle = root.AddComponent<CircleCollider2D>();
                circle.radius = d.ColliderSize.x; circle.offset = d.ColliderOffset;
                break;
            case ColliderKind.AutoBuilding:
            {
                // phủ phần móng: rộng ~85% bề ngang ảnh thật, cao ~40% (tối đa nửa bề ngang)
                var ppu = sprite.pixelsPerUnit;
                var w = opaque.width / ppu * 0.85f;
                var h = Mathf.Min(opaque.height / ppu * 0.4f, w * 0.5f);
                var cx = (opaque.center.x - sprite.pivot.x) / ppu;
                var b = root.AddComponent<BoxCollider2D>();
                b.size = new Vector2(w, h);
                b.offset = new Vector2(cx, h / 2f);
                break;
            }
        }
    }

    // variant của NPC: giữ liên kết với prefab gốc, chỉ thêm MapProp
    private static int BuildNpcVariants()
    {
        if (!AssetDatabase.IsValidFolder(NpcFolder)) return 0;
        var folder = $"{PrefabRoot}/NPC";
        Directory.CreateDirectory(folder);
        var count = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { NpcFolder }))
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            var path = $"{folder}/{source.name}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) { count++; continue; }   // đã có, giữ chỉnh sửa của bạn

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            if (!instance.GetComponent<SortingGroup>()) instance.AddComponent<SortingGroup>();
            instance.AddComponent<MapProp>();
            PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            count++;
        }
        return count;
    }

    private static string FindController(string folder)
    {
        var full = Path.GetFullPath(folder);
        if (!Directory.Exists(full)) return null;
        var file = Directory.GetFiles(full, "*.controller", SearchOption.AllDirectories).FirstOrDefault();
        return file == null ? null : "Assets" + file.Replace('\\', '/').Substring(Path.GetFullPath("Assets").Replace('\\', '/').Length);
    }

    private static Sprite FirstFrame(string texturePath)
    {
        var sprites = AssetDatabase.LoadAllAssetsAtPath(texturePath).OfType<Sprite>().ToList();
        if (sprites.Count == 0) return null;
        return sprites.OrderBy(s => int.TryParse(s.name.Substring(s.name.LastIndexOf('_') + 1), out var n) ? n : 0).First();
    }

    // khung chứa pixel có alpha trong sprite (đọc thẳng file PNG, không cần bật Read/Write)
    private static Rect OpaqueRect(Sprite sprite)
    {
        var path = AssetDatabase.GetAssetPath(sprite.texture);
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        var r = sprite.rect;
        if (!tex.LoadImage(File.ReadAllBytes(path))) return new Rect(0, 0, r.width, r.height);

        int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
        var pixels = tex.GetPixels32();
        for (var y = (int)r.yMin; y < (int)r.yMax; y++)
        for (var x = (int)r.xMin; x < (int)r.xMax; x++)
        {
            if (pixels[y * tex.width + x].a < 50) continue;
            minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
            minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
        }
        Object.DestroyImmediate(tex);
        if (maxX < 0) return new Rect(0, 0, r.width, r.height);
        return new Rect(minX - r.xMin, minY - r.yMin, maxX - minX + 1, maxY - minY + 1);
    }

    private static void SetLoop(AnimationClip clip)
    {
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        if (settings.loopTime) return;
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
    }

    // Built-in pipeline: sắp xếp sprite theo trục Y (đi sau cây/nhà thì bị che)
    private static void EnsureYSort()
    {
        GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
        GraphicsSettings.transparencySortAxis = new Vector3(0, 1, 0);
    }
}
