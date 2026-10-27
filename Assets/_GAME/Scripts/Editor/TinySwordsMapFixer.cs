using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

// Kiểm tra + sửa map đã sinh, đọc thẳng từ tilemap (không cần seed) -> vẫn đúng sau khi tự vẽ thêm tile:
//   - cầu thang lỗi: ô ngay trên đỉnh dốc là vách/mặt cỏ (dốc đâm vào tường) hoặc prop chắn lối. Dời sang chỗ hợp lệ gần nhất trên cùng cao nguyên;
//     không có chỗ thì bỏ đi nếu cao nguyên còn cầu thang khác, ngược lại giữ nguyên và báo.
//   - ô đỉnh dốc thiếu ô chân dốc -> vẽ bù. Cao nguyên chưa có cầu thang -> thêm 1 cái.
//   - trigger cầu thang: thêm cái thiếu, xoá cái thừa, sửa cấu hình / box phủ 2 ô dốc.
//   - va chạm Collision_L{k} dựng lại từ mặt cỏ, vách, cầu thang (cùng luật với TinySwordsMapGenerator).
//   - sorting: prop trên đất về layer Default, tilemap địa hình nằm dưới Default (không vẽ đè nhân vật).
public static class TinySwordsMapFixer
{
    private const int MaxLevel = 4;
    private const string ActorLayer = "Default";
    private static readonly Vector3Int Up = Vector3Int.up, Down = Vector3Int.down, Left = Vector3Int.left, Right = Vector3Int.right;
    private static readonly int[] StairTops = { TinySwordsMapGenerator.StairWestTop, TinySwordsMapGenerator.StairEastTop };
    private static readonly int[] StairBottoms = { TinySwordsMapGenerator.StairWestBottom, TinySwordsMapGenerator.StairEastBottom };

    public struct Stair
    {
        public int Level;
        public Vector3Int Top;
        public bool West;   // dốc nằm bên trái mặt cỏ
        public Vector3Int Away => West ? Left : Right;
        public Vector3Int Bottom => Top + Down;
        public Vector3Int Inner => Top - Away;
        public Vector3Int Landing => Bottom + Down;
    }

    public struct Issue
    {
        public string Message;
        public Vector3 Position;
    }

    private class Map
    {
        public GameObject Root;
        public bool UseUndo;
        public ElevationManager Manager;
        public Tilemap[] Ground = new Tilemap[MaxLevel + 1], Cliff = new Tilemap[MaxLevel + 1], Shadow = new Tilemap[MaxLevel + 1],
            Road = new Tilemap[MaxLevel + 1], Collision = new Tilemap[MaxLevel + 1];
        public Transform Triggers;
        public HashSet<Vector3Int> PropCells = new();   // ô có prop đứng / collider prop phủ lên

        public Map(GameObject root)
        {
            Root = root;
            Manager = root.GetComponent<ElevationManager>();
            for (var k = 0; k <= MaxLevel; k++)
            {
                Ground[k] = Find(root.transform, $"L{k}_Ground");
                Cliff[k] = Find(root.transform, $"L{k}_Cliff");
                Shadow[k] = Find(root.transform, $"L{k}_Shadow");
                Road[k] = Find(root.transform, $"Roads/Road_L{k}");
                Collision[k] = Find(root.transform, $"Collision/Collision_L{k}");
            }
            Triggers = root.transform.Find("ElevationTriggers");
            var props = root.transform.Find("Props");
            if (!props || !Ground[0]) return;
            foreach (var p in props.GetComponentsInChildren<MapProp>(true).Where(p => p.Kind == MapProp.Placement.Ground))
                PropCells.Add(Ground[0].WorldToCell(p.transform.position));
            foreach (var c in props.GetComponentsInChildren<Collider2D>(true).Where(c => !c.isTrigger && c.enabled && c.gameObject.activeInHierarchy))
            {
                if (c.GetComponentInParent<MapProp>()?.Kind == MapProp.Placement.Sky) continue;
                var b = Bounds(c);
                var a = Ground[0].WorldToCell(b.min + new Vector3(0.02f, 0.02f));
                var z = Ground[0].WorldToCell(b.max - new Vector3(0.02f, 0.02f));
                for (var x = a.x; x <= z.x; x++)
                for (var y = a.y; y <= z.y; y++)
                    PropCells.Add(new Vector3Int(x, y, 0));
            }
        }

        public Vector3 World(Vector3Int c) => Ground[0].GetCellCenterWorld(c);

        private static Tilemap Find(Transform root, string path)
        {
            var t = root.Find(path);
            return t ? t.GetComponent<Tilemap>() : null;
        }
    }

    // ---------------- đọc ----------------

    public static List<Stair> FindStairs(GameObject root, out List<Stair> bad)
    {
        var map = new Map(root);
        var all = AllStairs(map);
        bad = all.Where(s => IsBad(map, s)).ToList();
        return all;
    }

    // ô đi được ở tầng k (mặt cỏ + dốc cầu thang, trừ ô va chạm), dùng cho kiểm tra che khuất
    public static List<Vector3> WalkableCells(GameObject root, int k)
    {
        var map = new Map(root);
        if (!map.Ground[k] || !map.Collision[k]) return new List<Vector3>();
        var cells = Cells(map.Ground[k]);
        if (k > 0) cells.AddRange(Cells(map.Cliff[k]).Where(c => IsStair(map.Cliff[k], c)));
        return cells.Where(c => !Has(map.Collision[k], c)).Select(map.World).ToList();
    }

    public static List<Issue> Validate(GameObject root)
    {
        var map = new Map(root);
        var issues = new List<Issue>();
        void Add(string msg, Vector3Int cell) => issues.Add(new Issue { Message = msg, Position = map.World(cell) });
        if (!map.Manager || !map.Ground[0])
        {
            issues.Add(new Issue { Message = "Không thấy map (ElevationManager / L0_Ground).", Position = root.transform.position });
            return issues;
        }

        var stairs = AllStairs(map);
        foreach (var s in stairs.Where(s => WallAbove(map, s)))
            Add($"Cầu thang tầng {s.Level} ở ô ({s.Top.x}, {s.Top.y}): phía trên đỉnh dốc là vách -> dốc đâm vào tường.", s.Top);
        foreach (var s in stairs.Where(s => !WallAbove(map, s) && PropOnPath(map, s)))
            Add($"Cầu thang tầng {s.Level} ở ô ({s.Top.x}, {s.Top.y}): có prop chắn lối lên/xuống.", s.Top);
        foreach (var s in stairs.Where(s => !WallAbove(map, s) && !PropOnPath(map, s) && LandingBlocked(map, s)))
            Add($"Cầu thang tầng {s.Level} ở ô ({s.Top.x}, {s.Top.y}): ô chân dốc bị chặn (kề cao nguyên) -> kẹt trên dốc.", s.Top);
        foreach (var s in stairs.Where(s => !StairBottoms.Contains(Index(map.Cliff[s.Level], s.Bottom))))
            Add($"Cầu thang tầng {s.Level} ở ô ({s.Top.x}, {s.Top.y}) thiếu ô chân dốc.", s.Top);
        for (var k = 1; k <= MaxLevel; k++)
            foreach (var c in Cells(map.Cliff[k]).Where(c => StairBottoms.Contains(Index(map.Cliff[k], c)) && !StairTops.Contains(Index(map.Cliff[k], c + Up))))
                Add($"Ô chân dốc tầng {k} ở ({c.x}, {c.y}) không có đỉnh dốc phía trên.", c);

        var triggers = AllTriggers(map);
        foreach (var s in stairs)
        {
            var t = TriggerAt(triggers, map, s.Top);
            if (!t) Add($"Cầu thang tầng {s.Level} ở ô ({s.Top.x}, {s.Top.y}) chưa có ElevationTrigger -> đi lên không đổi tầng.", s.Top);
            else if (!TriggerOk(t, map, s)) Add($"{t.name}: cấu hình trigger sai (tầng / hướng mặt cỏ / box / manager).", s.Top);
        }
        foreach (var t in triggers.Where(t => !stairs.Any(s => Vector2.Distance(t.transform.position, map.World(s.Top)) < 0.1f)))
            issues.Add(new Issue { Message = $"{t.name}: trigger thừa, không nằm trên đỉnh dốc nào.", Position = t.transform.position });

        for (var k = 1; k <= MaxLevel && !ClimbWalls(map); k++)
            foreach (var plateau in Plateaus(map.Ground[k]).Where(p => !stairs.Any(s => s.Level == k && p.Contains(s.Inner))))
                Add($"Cao nguyên tầng {k} ({plateau.Count} ô) không có cầu thang -> không lên được.", plateau.First());

        for (var k = 0; k <= MaxLevel; k++)
        {
            if (!map.Ground[k]) continue;
            if (!map.Collision[k])
            {
                Add($"Thiếu Collision/Collision_L{k} cho tầng {k}.", Vector3Int.zero);
                continue;
            }
            var diff = CollisionDiff(map, k).ToList();
            if (diff.Count > 0)
                Add($"Collision_L{k} lệch {diff.Count} ô so với tile (mặt cỏ / vách mới vẽ chưa có va chạm), ví dụ ô ({diff[0].cell.x}, {diff[0].cell.y}).", diff[0].cell);
        }

        var shapeDiff = ShapesOutdated(map);
        if (shapeDiff > 0) Add($"{shapeDiff} cầu thang thiếu / sai collider dốc (đứng trên đá vách ở chân dốc, đi xuyên mép dốc).", Vector3Int.zero);

        var levels = CollisionLevels(map.Manager);
        var expected = ExpectedLevels(map);
        if (!levels.SequenceEqual(expected)) Add("ElevationManager.collisionLevels không khớp các Collision_L{k}.", Vector3Int.zero);

        var actor = SortingLayer.GetLayerValueFromName(ActorLayer);
        foreach (var r in TerrainRenderers(map).Where(r => SortingLayer.GetLayerValueFromName(r.sortingLayerName) >= actor))
            issues.Add(new Issue { Message = $"Tilemap \"{r.name}\" ở layer {r.sortingLayerName} (>= {ActorLayer}) -> vẽ đè nhân vật.", Position = r.transform.position });
        foreach (var p in root.GetComponentsInChildren<MapProp>(true).Where(p => p.Kind == MapProp.Placement.Ground && p.GetComponent<SortingGroup>().sortingLayerName != ActorLayer).Take(20))
            issues.Add(new Issue { Message = $"Prop \"{p.name}\" ở layer {p.GetComponent<SortingGroup>().sortingLayerName}, khác layer nhân vật -> không sắp theo Y.", Position = p.transform.position });

        return issues;
    }

    private static List<Stair> AllStairs(Map map)
    {
        var result = new List<Stair>();
        for (var k = 1; k <= MaxLevel; k++)
        {
            var cliff = map.Cliff[k];
            foreach (var c in Cells(cliff))
            {
                var i = Index(cliff, c);
                if (StairTops.Contains(i)) result.Add(new Stair { Level = k, Top = c, West = i == TinySwordsMapGenerator.StairWestTop });
            }
        }
        return result;
    }

    private static bool WallAbove(Map map, Stair s) => Has(map.Cliff[s.Level], s.Top + Up) || Has(map.Ground[s.Level], s.Top + Up);

    // prop đứng trên lối đi của cầu thang (chân, dốc, ô cỏ đầu dốc)
    private static bool PropOnPath(Map map, Stair s) => new[] { s.Landing, s.Bottom, s.Top, s.Inner }.Any(c => PropIn(map, c));

    // ô chân dốc bị chặn ở tầng trên hoặc tầng dưới (vd. kề chính cao nguyên đó) -> đứng trên dốc không bước xuống được
    private static bool LandingBlocked(Map map, Stair s) => ShouldBlock(map, s.Level, s.Landing) || ShouldBlock(map, s.Level - 1, s.Landing);

    private static bool IsBad(Map map, Stair s) => WallAbove(map, s) || PropOnPath(map, s) || LandingBlocked(map, s);

    // ---------------- sửa ----------------

    public static string Fix(GameObject root, bool undo)
    {
        var map = new Map(root) { UseUndo = undo };
        if (!map.Manager || !map.Ground[0]) return "Không thấy map (ElevationManager / L0_Ground).";
        if (undo) RecordUndo(map);
        return WithManualComposites(map, () => FixAll(map));
    }

    private static string FixAll(Map map)
    {
        var sorting = FixSorting(map);
        var levels = FixLevels(map);
        RebuildCollision(map);   // chỗ đặt cầu thang mới dựa vào va chạm tầng dưới
        var bottoms = PaintMissingBottoms(map);
        var (moved, removed, kept) = MoveBadStairs(map);
        var added = ClimbWalls(map) ? 0 : AddStairs(map, 0, 12);   // chế độ không cầu thang: nhảy lên vách, không cần thêm
        var (created, deleted, fixedTriggers) = SyncTriggers(map);
        var collision = RebuildCollision(map);
        var shapes = SyncStairShapes(map);

        var msg = $"Cầu thang: dời {moved}, bỏ {removed}, vẽ bù chân dốc {bottoms}, thêm cho cao nguyên chưa có lối {added}.\n" +
                  $"Trigger: thêm {created}, xoá {deleted}, sửa {fixedTriggers}. Va chạm: sửa {collision} ô{(shapes ? ", dựng lại collider dốc" : "")}.\n" +
                  $"Sorting: sửa {sorting} renderer/prop.{(levels ? " Đã nối lại ElevationManager.collisionLevels." : "")}";
        if (kept.Count > 0) msg += $"\nKhông tìm được chỗ mới, giữ nguyên: {string.Join(", ", kept)}.";
        return msg;
    }

    // thêm cầu thang quanh map: mỗi cao nguyên 1 cái + 1 cái mỗi `cellsPerStair` ô, cách nhau >= `spacing` ô, ưu tiên chỗ xa cầu thang cũ nhất
    public static string AddStairs(GameObject root, bool undo, int cellsPerStair, int spacing)
    {
        var map = new Map(root) { UseUndo = undo };
        if (!map.Manager || !map.Ground[0]) return "Không thấy map (ElevationManager / L0_Ground).";
        if (undo) RecordUndo(map);

        return WithManualComposites(map, () =>
        {
            RebuildCollision(map);
            var before = AllStairs(map).Count;
            var added = AddStairs(map, cellsPerStair, spacing);
            SyncTriggers(map);
            RebuildCollision(map);
            SyncStairShapes(map);
            return $"Thêm {added} cầu thang ({before} -> {before + added}).";
        });
    }

    private static void RecordUndo(Map map)
    {
        var objs = new List<Object>();
        for (var k = 0; k <= MaxLevel; k++) objs.AddRange(new Object[] { map.Ground[k], map.Cliff[k], map.Collision[k] }.Where(o => o));
        if (map.Triggers) objs.AddRange(map.Triggers.GetComponentsInChildren<Component>(true).Where(c => c is BoxCollider2D || c is ElevationTrigger));
        objs.AddRange(TerrainRenderers(map));
        objs.AddRange(map.Root.GetComponentsInChildren<MapProp>(true).Select(p => (Object)p.GetComponent<SortingGroup>()));
        if (map.Manager) objs.Add(map.Manager);
        Undo.RegisterCompleteObjectUndo(objs.ToArray(), "Fix Tiny Swords Map");
    }

    private static int FixSorting(Map map)
    {
        var n = 0;
        foreach (var p in map.Root.GetComponentsInChildren<MapProp>(true))
        {
            var group = p.GetComponent<SortingGroup>();
            var layer = group.sortingLayerName;
            p.ApplySorting();
            if (group.sortingLayerName != layer) n++;
        }

        var actor = SortingLayer.GetLayerValueFromName(ActorLayer);
        foreach (var r in TerrainRenderers(map).Where(r => SortingLayer.GetLayerValueFromName(r.sortingLayerName) >= actor))
        {
            r.sortingLayerName = TerrainLayer(r.name);
            n++;
        }
        return n;
    }

    // L{k}_Ground / Road_L{k} -> Level{k}; L{k}_Cliff / L{k}_Shadow -> nằm trên mặt cỏ tầng dưới; tilemap tự thêm -> trên cùng các tầng
    private static string TerrainLayer(string name)
    {
        var m = Regex.Match(name, @"L(\d)");
        if (!m.Success) return $"Level{MaxLevel}";
        var k = int.Parse(m.Groups[1].Value);
        return (name.Contains("Cliff") || name.Contains("Shadow")) && k > 0 ? $"Level{k - 1}" : $"Level{k}";
    }

    private static IEnumerable<TilemapRenderer> TerrainRenderers(Map map)
    {
        var collision = map.Root.transform.Find("Collision");
        return map.Root.GetComponentsInChildren<TilemapRenderer>(true)
            .Where(r => (!collision || !r.transform.IsChildOf(collision)) && r.sortingLayerName != "Sky" && r.sortingLayerName != "Background");
    }

    private static bool FixLevels(Map map)
    {
        var expected = ExpectedLevels(map);
        if (CollisionLevels(map.Manager).SequenceEqual(expected)) return false;
        map.Manager.Configure(expected);
        EditorUtility.SetDirty(map.Manager);
        return true;
    }

    private static GameObject[] ExpectedLevels(Map map)
    {
        var count = map.Collision.TakeWhile(c => c).Count();
        return map.Collision.Take(count).Select(c => c.gameObject).ToArray();
    }

    private static GameObject[] CollisionLevels(ElevationManager manager)
    {
        var prop = new SerializedObject(manager).FindProperty("collisionLevels");
        var result = new GameObject[prop.arraySize];
        for (var i = 0; i < result.Length; i++) result[i] = prop.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
        return result;
    }

    // ---------------- va chạm ----------------

    // giống BuildScene của generator: chặn vòng ô ngay ngoài mặt cỏ tầng k (trừ dốc cầu thang) + mọi ô thuộc tầng k+1 (mặt cỏ, vách)
    private static bool ShouldBlock(Map map, int k, Vector3Int c)
    {
        if (k < MaxLevel && (Has(map.Ground[k + 1], c) || (Has(map.Cliff[k + 1], c) && !IsStair(map.Cliff[k + 1], c)))) return true;
        var walk = map.Ground[k];
        if (Has(walk, c) || (k > 0 && IsStair(map.Cliff[k], c))) return false;
        return Neighbors8(c).Any(n => Has(walk, n));
    }

    private static IEnumerable<(Vector3Int cell, bool block)> CollisionDiff(Map map, int k)
    {
        var bounds = map.Ground[0].cellBounds;
        foreach (var t in new[] { map.Ground[k], map.Collision[k], k < MaxLevel ? map.Ground[k + 1] : null, k < MaxLevel ? map.Cliff[k + 1] : null }.Where(t => t))
        {
            var b = t.cellBounds;
            bounds.SetMinMax(Vector3Int.Min(bounds.min, b.min), Vector3Int.Max(bounds.max, b.max));
        }

        for (var x = bounds.xMin - 1; x <= bounds.xMax; x++)
        for (var y = bounds.yMin - 1; y <= bounds.yMax; y++)
        {
            var c = new Vector3Int(x, y, 0);
            var block = ShouldBlock(map, k, c);
            if (block != Has(map.Collision[k], c)) yield return (c, block);
        }
    }

    private static int RebuildCollision(Map map)
    {
        var tile = AssetDatabase.LoadAssetAtPath<TileBase>($"{TinySwordsMapGenerator.TileDir}/Water Background color.asset");
        var n = 0;
        for (var k = 0; k <= MaxLevel; k++)
        {
            if (!map.Ground[k] || !map.Collision[k]) continue;
            // gom 1 lần SetTiles: mỗi SetTile lẻ làm CompositeCollider2D dựng lại cả tầng
            var diff = CollisionDiff(map, k).ToList();
            if (diff.Count == 0) continue;
            map.Collision[k].SetTiles(diff.Select(d => d.cell).ToArray(), diff.Select(d => d.block ? tile : null).ToArray());
            n += diff.Count;
        }
        return n;
    }

    // tạm tắt tự dựng CompositeCollider2D trong lúc sửa nhiều tile, xong dựng lại 1 lần
    private static T WithManualComposites<T>(Map map, System.Func<T> edit)
    {
        var composites = map.Collision.Where(c => c).Select(c => c.GetComponent<CompositeCollider2D>()).Where(c => c).ToList();
        var modes = composites.Select(c => c.generationType).ToList();
        foreach (var c in composites) c.generationType = CompositeCollider2D.GenerationType.Manual;
        try { return edit(); }
        finally
        {
            for (var i = 0; i < composites.Count; i++)
            {
                composites[i].generationType = modes[i];
                composites[i].GenerateGeometry();
            }
        }
    }

    // ---------------- chế độ không cầu thang ----------------

    [System.Serializable]
    private class StairCache
    {
        public List<CachedStair> stairs = new();
    }

    [System.Serializable]
    private class CachedStair
    {
        public int level, x, y;
        public bool west;
    }

    private static bool ClimbWalls(Map map) => map.Manager && map.Manager.ClimbWalls;

    private static void SetClimbWalls(Map map, bool value)
    {
        var so = new SerializedObject(map.Manager);
        so.FindProperty("climbWalls").boolValue = value;
        if (map.UseUndo) so.ApplyModifiedProperties();
        else so.ApplyModifiedPropertiesWithoutUndo();
    }

    // lưu mọi cầu thang ra `cachePath` (JSON) rồi bỏ khỏi map, bật climbWalls: đi vào vách / mép tầng trên thì nhảy lên
    public static string RemoveStairs(GameObject root, bool undo, string cachePath)
    {
        var map = new Map(root) { UseUndo = undo };
        if (!map.Manager || !map.Ground[0]) return "Không thấy map (ElevationManager / L0_Ground).";
        var stairs = AllStairs(map);
        if (stairs.Count == 0)
        {
            SetClimbWalls(map, true);
            return "Map không còn cầu thang nào; đã bật chế độ nhảy vách.";
        }
        if (undo) RecordUndo(map);

        var cache = new StairCache();
        cache.stairs.AddRange(stairs.Select(s => new CachedStair { level = s.Level, x = s.Top.x, y = s.Top.y, west = s.West }));
        System.IO.File.WriteAllText(cachePath, JsonUtility.ToJson(cache, true));
        AssetDatabase.ImportAsset(cachePath);

        return WithManualComposites(map, () =>
        {
            foreach (var s in stairs) RemoveStair(map, s);
            SyncTriggers(map);
            RebuildCollision(map);
            SyncStairShapes(map);
            SetClimbWalls(map, true);
            return $"Đã bỏ {stairs.Count} cầu thang (lưu ở {cachePath}), bật nhảy vách.";
        });
    }

    // vẽ lại cầu thang từ `cachePath`; chỗ nào đã bị vẽ đè (không còn là đất trống cạnh mặt cỏ) thì bỏ qua
    public static string RestoreStairs(GameObject root, bool undo, string cachePath)
    {
        var map = new Map(root) { UseUndo = undo };
        if (!map.Manager || !map.Ground[0]) return "Không thấy map (ElevationManager / L0_Ground).";
        if (!System.IO.File.Exists(cachePath)) return $"Không thấy file lưu cầu thang {cachePath}.";
        var cache = JsonUtility.FromJson<StairCache>(System.IO.File.ReadAllText(cachePath));
        if (undo) RecordUndo(map);

        return WithManualComposites(map, () =>
        {
            var restored = 0;
            var skipped = new List<string>();
            foreach (var c in cache.stairs)
            {
                var s = new Stair { Level = c.level, Top = new Vector3Int(c.x, c.y, 0), West = c.west };
                var k = s.Level;
                var free = new[] { s.Top, s.Bottom }.All(p => !Has(map.Ground[k], p) && !Has(map.Cliff[k], p)) && Has(map.Ground[k], s.Inner);
                if (!free || TriggerAt(AllTriggers(map), map, s.Top))
                {
                    skipped.Add($"({c.x}, {c.y})");
                    continue;
                }
                AddStair(map, s, $"Stair_L{k}_restored{restored}");
                restored++;
            }
            SyncTriggers(map);
            RebuildCollision(map);
            SyncStairShapes(map);
            SetClimbWalls(map, false);
            var msg = $"Khôi phục {restored}/{cache.stairs.Count} cầu thang, tắt nhảy lên vách.";
            if (skipped.Count > 0) msg += $"\nBỏ qua (ô đã bị vẽ đè): {string.Join(", ", skipped)}.";
            return msg;
        });
    }

    // ---------------- collider dốc ----------------

    public const string ShapesName = "StairShapes";

    // Dải cỏ của dốc chạy chéo: góc dưới (phía mặt cỏ) ô chân dốc là đá vách, góc trên (phía xa) ô đỉnh dốc là đất tầng dưới.
    // Toạ độ (u, v) so với tâm ô đỉnh dốc, u dương = phía xa mặt cỏ (Away). Chặn 2 góc đó -> bấm lên thì trượt chéo theo dốc vào mặt cỏ,
    // bấm xuống thì trượt chéo về chân dốc, không còn đứng trên đá.
    private static readonly Vector2[] StoneShape = { new(-0.5f, -0.7f), new(-0.5f, -1.5f), new(0.1f, -1.5f) };
    // bên cạnh chân dốc (phía xa) bị chặn -> chỉ vào được từ ngay dưới chân dốc, chừa lối rộng 0.7 ô
    private static readonly Vector2[] NarrowStoneShape = { new(-0.5f, -0.8f), new(-0.5f, -1.5f), new(-0.2f, -1.5f) };
    // mép chéo 45° kéo dài sang cột bên cạnh dốc: bấm lên từ chân dốc luôn bị dẫn chéo vào mặt cỏ, không lọt ra cột đất bên cạnh
    private static readonly Vector2[] RampEdgeShape = { new(-0.5f, 0.5f), new(1.5f, 0.5f), new(1.5f, -1.5f) };
    // tầng dưới: ô đỉnh dốc cao ngang mặt cỏ -> chặn hẳn, chỉ vào dốc từ chân dốc
    private static readonly Vector2[] TopBlockShape = { new(-0.5f, 0.5f), new(0.5f, 0.5f), new(0.5f, -0.5f), new(-0.5f, -0.5f) };

    // tầng k: đá + mép dốc; tầng k-1: đá + chặn ô đỉnh
    public static List<Vector2[]> StairShapes(int level, bool west, int stairLevel, bool narrow)
    {
        var stone = narrow ? NarrowStoneShape : StoneShape;
        var shapes = level == stairLevel ? new[] { stone, RampEdgeShape } : new[] { stone, TopBlockShape };
        var a = west ? -1f : 1f;
        return shapes.Select(s => s.Select(p => new Vector2(p.x * a, p.y)).ToArray()).ToList();
    }

    public static void BuildStairShapes(GameObject root) => SyncStairShapes(new Map(root));

    private static IEnumerable<(int level, string name, Vector3 pos, List<Vector2[]> paths)> ExpectedShapes(Map map)
    {
        foreach (var s in AllStairs(map))
        {
            // lối vào phải liền mạch qua 2 tầng (đổi tầng ngay ở chân dốc) -> bị chặn ở tầng nào cũng dùng bản hẹp cho cả 2
            var narrow = PropIn(map, s.Bottom + s.Away) || Has(map.Collision[s.Level], s.Bottom + s.Away) || Has(map.Collision[s.Level - 1], s.Bottom + s.Away);
            foreach (var j in new[] { s.Level, s.Level - 1 })
            {
                if (!map.Collision[j]) continue;
                yield return (j, $"Stair_L{s.Level}_{s.Top.x}_{s.Top.y}", map.World(s.Top), StairShapes(j, s.West, s.Level, narrow));
            }
        }

        // dải lùi mép Nam: mỗi đoạn hàng cỏ cuối (dưới là vách) chặn thêm EdgeInset ô phía dưới, trừ ô đầu dốc cầu thang
        for (var k = 1; k <= MaxLevel; k++)
        {
            if (!map.Collision[k] || !map.Ground[k] || !map.Cliff[k]) continue;
            // giữ trống ô đầu dốc của cầu thang tầng k và chỗ chân dốc của cầu thang tầng k + 1 (chân dốc đặt trên mép tầng k)
            var stairInner = new HashSet<Vector3Int>(AllStairs(map).Where(s => s.Level == k).Select(s => s.Inner)
                .Concat(AllStairs(map).Where(s => s.Level == k + 1).SelectMany(s => new[] { s.Landing, s.Landing + s.Away, s.Bottom + s.Away })));
            var edge = Cells(map.Ground[k])
                .Where(c => Has(map.Cliff[k], c + Down) && !IsStair(map.Cliff[k], c + Down) && !stairInner.Contains(c))
                .OrderBy(c => c.y).ThenBy(c => c.x).ToList();
            var paths = new List<Vector2[]>();
            for (var i = 0; i < edge.Count;)
            {
                var j = i;
                while (j + 1 < edge.Count && edge[j + 1].y == edge[i].y && edge[j + 1].x == edge[j].x + 1) j++;
                var a = map.World(edge[i]);
                var b = map.World(edge[j]);
                var bottom = a.y - 0.5f;
                paths.Add(new[]
                {
                    new Vector2(a.x - 0.5f, bottom), new Vector2(b.x + 0.5f, bottom),
                    new Vector2(b.x + 0.5f, bottom + ElevationManager.EdgeInset), new Vector2(a.x - 0.5f, bottom + ElevationManager.EdgeInset)
                });
                i = j + 1;
            }
            if (paths.Count > 0) yield return (k, $"EdgeInset_L{k}", Vector3.zero, paths);
        }
    }

    private static int ShapesOutdated(Map map)
    {
        var expected = ExpectedShapes(map).ToList();
        var n = 0;
        foreach (var e in expected)
        {
            var t = map.Collision[e.level].transform.Find($"{ShapesName}/{e.name}");
            var poly = t ? t.GetComponent<PolygonCollider2D>() : null;
            if (!poly || poly.pathCount != e.paths.Count || Vector2.Distance(t.position, e.pos) > 0.01f
                || poly.compositeOperation != Collider2D.CompositeOperation.Merge
                || Enumerable.Range(0, e.paths.Count).Any(i => !poly.GetPath(i).SequenceEqual(e.paths[i]))) n++;
        }
        for (var k = 0; k <= MaxLevel; k++)
        {
            var container = map.Collision[k] ? map.Collision[k].transform.Find(ShapesName) : null;
            if (container) n += Mathf.Max(0, container.childCount - expected.Count(e => e.level == k));
        }
        return n;
    }

    // dựng lại collider dốc dưới Collision_L{k}/StairShapes (gộp vào CompositeCollider2D của tầng); trả về true nếu có đổi
    private static bool SyncStairShapes(Map map)
    {
        if (ShapesOutdated(map) == 0) return false;
        for (var k = 0; k <= MaxLevel; k++)
        {
            if (!map.Collision[k]) continue;
            var old = map.Collision[k].transform.Find(ShapesName);
            if (old)
            {
                if (map.UseUndo) Undo.DestroyObjectImmediate(old.gameObject);
                else Object.DestroyImmediate(old.gameObject);
            }
        }

        var containers = new Dictionary<int, Transform>();
        foreach (var (level, name, pos, paths) in ExpectedShapes(map))
        {
            if (!containers.TryGetValue(level, out var container))
            {
                container = new GameObject(ShapesName).transform;
                if (map.UseUndo) Undo.RegisterCreatedObjectUndo(container.gameObject, "Fix Tiny Swords Map");
                container.SetParent(map.Collision[level].transform, false);
                containers[level] = container;
            }
            var go = new GameObject(name);
            go.transform.SetParent(container, false);
            go.transform.position = pos;
            var poly = go.AddComponent<PolygonCollider2D>();
            poly.pathCount = paths.Count;
            for (var i = 0; i < paths.Count; i++) poly.SetPath(i, paths[i]);
            poly.compositeOperation = Collider2D.CompositeOperation.Merge;
        }
        return true;
    }

    // ---------------- cầu thang ----------------

    private static int PaintMissingBottoms(Map map)
    {
        var n = 0;
        foreach (var s in AllStairs(map).Where(s => !StairBottoms.Contains(Index(map.Cliff[s.Level], s.Bottom))))
        {
            var color = Color(map.Cliff[s.Level].GetTile(s.Top));
            map.Cliff[s.Level].SetTile(s.Bottom, Tile(color, s.West ? TinySwordsMapGenerator.StairWestBottom : TinySwordsMapGenerator.StairEastBottom));
            n++;
        }
        return n;
    }

    private static (int moved, int removed, List<string> kept) MoveBadStairs(Map map)
    {
        var moved = 0;
        var removed = 0;
        var kept = new List<string>();

        foreach (var s in AllStairs(map).Where(s => IsBad(map, s)).ToList())
        {
            var plateau = Plateau(map.Ground[s.Level], s.Inner);
            RemoveStair(map, s);

            var spot = Candidates(map, s.Level, plateau, 3).OrderBy(c => (c.Top - s.Top).sqrMagnitude).Select(c => (Stair?)c).FirstOrDefault();
            if (spot.HasValue)
            {
                AddStair(map, spot.Value, $"Stair_L{s.Level}_moved{moved}");
                moved++;
            }
            else if (AllStairs(map).Any(o => o.Level == s.Level && plateau.Contains(o.Inner)))
            {
                removed++;
            }
            else
            {
                AddStair(map, s, $"Stair_L{s.Level}_kept");
                kept.Add($"({s.Top.x}, {s.Top.y})");
            }
        }
        return (moved, removed, kept);
    }

    // cellsPerStair = 0: chỉ thêm cho cao nguyên chưa có cầu thang nào
    private static int AddStairs(Map map, int cellsPerStair, int spacing)
    {
        var added = 0;
        for (var k = 1; k <= MaxLevel; k++)
        {
            if (!map.Ground[k] || !map.Cliff[k]) continue;
            foreach (var plateau in Plateaus(map.Ground[k]))
            {
                var want = 1 + (cellsPerStair > 0 ? plateau.Count / cellsPerStair : 0);
                var have = AllStairs(map).Count(s => s.Level == k && plateau.Contains(s.Inner));
                while (have < want)
                {
                    var existing = StairPositions(map, k);
                    float Far(Stair c) => existing.Count == 0 ? 0f : existing.Min(e => Vector2.Distance(e, map.World(c.Top)));
                    var sp = have == 0 ? 3 : spacing;

                    // xa cầu thang cũ nhất (rải đều quanh map); góc lồi có sẵn được cộng điểm vì không phải khoét
                    var spots = Candidates(map, k, plateau, sp).Select(c => (stair: c, carve: (List<Vector3Int>)null))
                        .Concat(Bays(map, k, plateau, sp))
                        .OrderByDescending(c => Far(c.stair) + (c.carve == null ? 6f : 0f));
                    var best = spots.FirstOrDefault(c => c.carve == null || Connected(new HashSet<Vector3Int>(plateau.Except(c.carve))));
                    if (best.stair.Level == 0) break;   // không còn chỗ nào

                    if (best.carve != null) Carve(map, k, plateau, best.carve);
                    AddStair(map, best.stair, $"Stair_L{k}_added{added}");
                    added++;
                    have++;
                }
            }
        }
        return added;
    }

    private static void RemoveStair(Map map, Stair s)
    {
        var k = s.Level;
        map.Cliff[k].SetTile(s.Top, null);
        map.Cliff[k].SetTile(s.Bottom, null);
        RepaintEdge(map, k, s.Inner);

        var trigger = TriggerAt(AllTriggers(map), map, s.Top);
        if (!trigger) return;
        if (map.UseUndo) Undo.DestroyObjectImmediate(trigger.gameObject);
        else Object.DestroyImmediate(trigger.gameObject);
    }

    private static void AddStair(Map map, Stair s, string name)
    {
        var k = s.Level;
        var color = Color(map.Ground[k].GetTile(s.Inner));
        map.Cliff[k].SetTile(s.Top, Tile(color, s.West ? TinySwordsMapGenerator.StairWestTop : TinySwordsMapGenerator.StairEastTop));
        map.Cliff[k].SetTile(s.Bottom, Tile(color, s.West ? TinySwordsMapGenerator.StairWestBottom : TinySwordsMapGenerator.StairEastBottom));
        RepaintEdge(map, k, s.Inner);
        AddTrigger(map, s, name);   // va chạm dựng lại 1 lần ở cuối (RebuildCollision)
    }

    private static void AddTrigger(Map map, Stair s, string name)
    {
        if (!map.Triggers)
        {
            map.Triggers = new GameObject("ElevationTriggers").transform;
            if (map.UseUndo) Undo.RegisterCreatedObjectUndo(map.Triggers.gameObject, "Fix Tiny Swords Map");
            map.Triggers.SetParent(map.Root.transform, false);
        }
        var go = new GameObject(name);
        if (map.UseUndo) Undo.RegisterCreatedObjectUndo(go, "Fix Tiny Swords Map");
        go.transform.SetParent(map.Triggers, false);
        go.transform.position = map.World(s.Top);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = ElevationTrigger.StairSize;
        box.offset = ElevationTrigger.StairOffset;
        go.AddComponent<ElevationTrigger>().Configure(s.Level, s.West ? 1 : -1, map.Manager);
    }

    private static (int created, int deleted, int fixedCount) SyncTriggers(Map map)
    {
        var stairs = AllStairs(map);
        var triggers = AllTriggers(map);
        int created = 0, deleted = 0, fixedCount = 0;

        foreach (var t in triggers.Where(t => !stairs.Any(s => Vector2.Distance(t.transform.position, map.World(s.Top)) < 0.1f)).ToList())
        {
            if (map.UseUndo) Undo.DestroyObjectImmediate(t.gameObject);
            else Object.DestroyImmediate(t.gameObject);
            deleted++;
        }

        triggers = AllTriggers(map);
        foreach (var s in stairs)
        {
            var t = TriggerAt(triggers, map, s.Top);
            if (!t)
            {
                AddTrigger(map, s, $"Stair_L{s.Level}_auto{created}");
                created++;
                continue;
            }
            if (TriggerOk(t, map, s)) continue;

            var box = t.GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = ElevationTrigger.StairSize;
            box.offset = ElevationTrigger.StairOffset;
            t.Configure(s.Level, s.West ? 1 : -1, map.Manager);
            EditorUtility.SetDirty(t);
            fixedCount++;
        }
        return (created, deleted, fixedCount);
    }

    private static bool TriggerOk(ElevationTrigger t, Map map, Stair s)
    {
        var so = new SerializedObject(t);
        var box = t.GetComponent<BoxCollider2D>();
        return so.FindProperty("level").intValue == s.Level
               && so.FindProperty("plateauSide").intValue == (s.West ? 1 : -1)
               && so.FindProperty("manager").objectReferenceValue == map.Manager
               && box && box.isTrigger && box.size == ElevationTrigger.StairSize && box.offset == ElevationTrigger.StairOffset;
    }

    // vị trí đỉnh dốc của các cầu thang tầng k (cầu thang tầng khác đứng trên cao nguyên này không tính khoảng cách)
    private static List<Vector2> StairPositions(Map map, int k) =>
        AllStairs(map).Where(s => s.Level == k).Select(s => (Vector2)map.World(s.Top)).ToList();

    private static List<ElevationTrigger> AllTriggers(Map map) =>
        map.Triggers ? map.Triggers.GetComponentsInChildren<ElevationTrigger>(true).ToList() : new List<ElevationTrigger>();

    private static ElevationTrigger TriggerAt(List<ElevationTrigger> triggers, Map map, Vector3Int top)
    {
        var pos = map.World(top);
        return triggers.FirstOrDefault(t => t && Vector2.Distance(t.transform.position, pos) < 0.1f);
    }

    // vẽ lại ô cỏ cạnh đỉnh dốc và ô vách cạnh chân dốc
    private static void RepaintEdge(Map map, int k, Vector3Int inner)
    {
        RepaintGround(map, k, inner);
        RepaintCliff(map, k, inner + Down);
    }

    // giống Mask của TinySwordsMapGenerator: 4 hướng, đỉnh dốc tính là liền cạnh -> mảnh cỏ
    private static void RepaintGround(Map map, int k, Vector3Int c)
    {
        var ground = map.Ground[k];
        if (!Has(ground, c)) return;
        bool Side(Vector3Int n) => Has(ground, n) || StairTops.Contains(Index(map.Cliff[k], n));
        var mask = (Has(ground, c + Up) ? 1 : 0) | (Side(c + Right) ? 2 : 0) | (Has(ground, c + Down) ? 4 : 0) | (Side(c + Left) ? 8 : 0);
        ground.SetTile(c, Tile(Color(ground.GetTile(c)), TinySwordsMapGenerator.ElevIndex[TinySwordsMapGenerator.MaskToPiece[mask]]));
    }

    // giống CliffIndex của generator: mảnh vách theo vách 2 bên (chân dốc tính là vách), tầng 1 trên nước dùng bản chân nước
    private static void RepaintCliff(Map map, int k, Vector3Int c)
    {
        var cliff = map.Cliff[k];
        var current = Index(cliff, c);
        if (current < 0 || StairTops.Contains(current) || StairBottoms.Contains(current)) return;

        bool Wall(Vector3Int n) { var i = Index(cliff, n); return i >= 0 && !StairTops.Contains(i); }
        var l = Wall(c + Left);
        var r = Wall(c + Right);
        var piece = l && r ? 18 : r ? 17 : l ? 19 : 20;
        var overWater = k == 1 && !Has(map.Ground[0], c);
        cliff.SetTile(c, Tile(Color(cliff.GetTile(c)), TinySwordsMapGenerator.ElevIndex[overWater ? piece + 4 : piece]));
    }

    // khoét vịnh: bỏ mặt cỏ + vách cũ ở các ô `carve`, vẽ vách mới dưới hàng cỏ còn lại, rồi tô lại cỏ / vách / bóng quanh đó
    private static void Carve(Map map, int k, HashSet<Vector3Int> plateau, List<Vector3Int> carve)
    {
        var cliffTile = map.Cliff[k].GetTile(carve.Select(c => c + Down).First(c => Has(map.Cliff[k], c)));
        foreach (var c in carve)
        {
            map.Ground[k].SetTile(c, null);
            if (!plateau.Contains(c + Down)) map.Cliff[k].SetTile(c + Down, null);
        }
        plateau.ExceptWith(carve);
        foreach (var c in carve.Where(c => plateau.Contains(c + Up))) map.Cliff[k].SetTile(c, cliffTile);

        var shadowTile = map.Shadow[k] ? map.Shadow[k].GetTile(Cells(map.Shadow[k]).FirstOrDefault()) : null;
        for (var x = carve.Min(c => c.x) - 2; x <= carve.Max(c => c.x) + 2; x++)
        for (var y = carve.Min(c => c.y) - 2; y <= carve.Max(c => c.y) + 2; y++)
        {
            var c = new Vector3Int(x, y, 0);
            RepaintGround(map, k, c);
            RepaintCliff(map, k, c);
            if (shadowTile) map.Shadow[k].SetTile(c, Has(map.Ground[k], c + Up) ? shadowTile : null);
        }
    }

    // ---------------- tìm chỗ mới ----------------

    // giống PickStairs của generator: đỉnh dốc cạnh hàng cỏ cuối (dưới là vách), cột dốc + chân + ô trên đỉnh đều là đất trống tầng dưới
    private static IEnumerable<Stair> Candidates(Map map, int k, HashSet<Vector3Int> plateau, float spacing)
    {
        var cliff = map.Cliff[k];
        var triggers = StairPositions(map, k);
        foreach (var t in plateau)
        {
            var under = Index(cliff, t + Down);
            if (under < 0 || StairTops.Contains(under) || StairBottoms.Contains(under)) continue;

            foreach (var west in new[] { true, false })
            {
                var s = new Stair { Level = k, Top = t + (west ? Left : Right), West = west };
                var a = s.Away;
                var pos = (Vector2)map.World(s.Top);
                if (triggers.Any(p => Vector2.Distance(p, pos) < spacing)) continue;
                var check = new[] { s.Top, s.Bottom, s.Top + a, s.Bottom + a, s.Landing, s.Landing + a, s.Top + Up };
                // chân dốc kề chính cao nguyên (hình chữ U) thì tầng trên chặn ô đó -> kẹt trên dốc
                if (check.All(c => FreeBelow(map, k, c, plateau)) && !PropIn(map, s.Inner) && !Neighbors8(s.Landing).Any(plateau.Contains)) yield return s;
            }
        }
    }

    private const int BayWidth = 2, BayDepth = 3;

    // Mép dưới thẳng dài không có góc lồi để đặt dốc -> khoét vịnh rộng BayWidth, sâu BayDepth hàng cỏ (hàng trong cùng thành vách mới),
    // dốc nằm sát vách bên trái/phải của vịnh. Trả về cầu thang + các ô cỏ cần bỏ.
    private static IEnumerable<(Stair stair, List<Vector3Int> carve)> Bays(Map map, int k, HashSet<Vector3Int> plateau, float spacing)
    {
        var cliff = map.Cliff[k];
        var triggers = StairPositions(map, k);
        bool Edge(Vector3Int c) => plateau.Contains(c) && Has(cliff, c + Down) && !IsStair(cliff, c + Down);

        foreach (var inner in plateau.Where(Edge).ToList())
        foreach (var west in new[] { true, false })
        {
            var s = new Stair { Level = k, Top = inner + (west ? Left : Right), West = west };
            var a = s.Away;
            if (triggers.Any(p => Vector2.Distance(p, map.World(s.Top)) < spacing)) continue;

            // hàng mép kéo dài qua hết vịnh, sau vịnh là mép tiếp (vịnh kín 2 bên) hoặc hết cao nguyên; hàng trong cùng còn cỏ phía trên để làm vách mới
            var columns = Enumerable.Range(1, BayWidth).Select(j => inner + a * j).ToList();
            var beyond = inner + a * (BayWidth + 1);
            if (!columns.All(Edge) || (plateau.Contains(beyond) && !Edge(beyond))) continue;
            if (!columns.All(c => plateau.Contains(c + Up * BayDepth))) continue;
            var carve = columns.SelectMany(c => Enumerable.Range(0, BayDepth).Select(d => c + Up * d)).ToList();
            if (!carve.All(c => CarveOk(map, k, c)) || !columns.All(c => CarveOk(map, k, c + Down))) continue;
            if (!FreeBelow(map, k, s.Landing, plateau) || !FreeBelow(map, k, s.Landing + a, plateau) || PropIn(map, inner)) continue;
            if (Neighbors8(s.Landing).Any(n => plateau.Contains(n) && !carve.Contains(n))) continue;
            yield return (s, carve);
        }
    }

    // ô cỏ / vách tầng k được phép khoét: có nền tầng dưới, không prop, không đường, không dính tầng cao hơn hay cầu thang khác
    private static bool CarveOk(Map map, int k, Vector3Int c)
    {
        if (!Has(map.Ground[k - 1], c) || PropIn(map, c) || Has(map.Road[k], c)) return false;
        foreach (var n in Neighbors8(c).Append(c))
        {
            if (IsStair(map.Cliff[k], n)) return false;
            for (var j = k + 1; j <= MaxLevel; j++)
                if (Has(map.Ground[j], n) || Has(map.Cliff[j], n)) return false;
        }
        return true;
    }

    private static bool Connected(HashSet<Vector3Int> cells)
    {
        if (cells.Count == 0) return true;
        var seen = new HashSet<Vector3Int> { cells.First() };
        var stack = new Stack<Vector3Int>(seen);
        while (stack.Count > 0)
        {
            var c = stack.Pop();
            foreach (var n in new[] { c + Up, c + Down, c + Left, c + Right })
                if (cells.Contains(n) && seen.Add(n)) stack.Push(n);
        }
        return seen.Count == cells.Count;
    }

    // ô đất trống ở tầng k-1 (như Strict của generator): có nền, không bị chặn, không thuộc tầng >= k, cách cao nguyên khác >= 1 ô, không có prop
    private static bool FreeBelow(Map map, int k, Vector3Int c, HashSet<Vector3Int> plateau)
    {
        var baseGround = map.Ground[k - 1];
        if (!Has(baseGround, c)) return false;
        if (Has(map.Collision[k - 1], c)) return false;
        for (var j = k; j <= MaxLevel; j++)
            if (Has(map.Ground[j], c) || Has(map.Cliff[j], c)) return false;

        foreach (var n in Neighbors8(c))
        {
            if (Has(map.Ground[k], n) && !plateau.Contains(n)) return false;
            if (Has(map.Cliff[k], n) && !plateau.Contains(n + Up)) return false;   // vách của cao nguyên khác
            for (var j = k + 1; j <= MaxLevel; j++)
                if (Has(map.Ground[j], n) || Has(map.Cliff[j], n)) return false;
        }

        return !PropIn(map, c);
    }

    private static bool PropIn(Map map, Vector3Int c) => map.PropCells.Contains(c);

    private static List<HashSet<Vector3Int>> Plateaus(Tilemap ground)
    {
        var result = new List<HashSet<Vector3Int>>();
        var seen = new HashSet<Vector3Int>();
        foreach (var c in Cells(ground))
        {
            if (seen.Contains(c)) continue;
            var p = Plateau(ground, c);
            seen.UnionWith(p);
            result.Add(p);
        }
        return result;
    }

    private static HashSet<Vector3Int> Plateau(Tilemap ground, Vector3Int start)
    {
        var result = new HashSet<Vector3Int>();
        if (!Has(ground, start)) return result;
        var stack = new Stack<Vector3Int>();
        stack.Push(start);
        result.Add(start);
        while (stack.Count > 0)
        {
            var c = stack.Pop();
            foreach (var n in new[] { c + Up, c + Down, c + Left, c + Right })
                if (Has(ground, n) && result.Add(n)) stack.Push(n);
        }
        return result;
    }

    // ---------------- tiện ích ----------------

    private static List<Vector3Int> Cells(Tilemap map)
    {
        var result = new List<Vector3Int>();
        if (!map) return result;
        foreach (var c in map.cellBounds.allPositionsWithin)
            if (map.HasTile(c)) result.Add(c);
        return result;
    }

    private static bool Has(Tilemap map, Vector3Int c) => map && map.HasTile(c);

    private static bool IsStair(Tilemap map, Vector3Int c)
    {
        var i = Index(map, c);
        return StairTops.Contains(i) || StairBottoms.Contains(i);
    }

    // "Tilemap_color{màu}_{chỉ số}" -> chỉ số sprite, -1 nếu không có tile
    private static int Index(Tilemap map, Vector3Int c)
    {
        var tile = map ? map.GetTile(c) : null;
        if (!tile) return -1;
        var i = tile.name.LastIndexOf('_');
        return i >= 0 && int.TryParse(tile.name.Substring(i + 1), out var v) ? v : -1;
    }

    private static string Color(TileBase tile)
    {
        var name = tile ? tile.name : "Tilemap_color1_0";
        return name.Substring(0, name.LastIndexOf('_'));
    }

    private static TileBase Tile(string color, int index)
    {
        var path = $"{TinySwordsMapGenerator.TileDir}/Sliced Tiles/{color}_{index}.asset";
        var tile = AssetDatabase.LoadAssetAtPath<TileBase>(path);
        if (!tile) Debug.LogError($"[MapFixer] Không tìm thấy tile {path}");
        return tile;
    }

    // tự tính AABB vì prefab mở bằng LoadPrefabContents nằm trong preview scene, Collider2D.bounds có thể rỗng
    private static Bounds Bounds(Collider2D c)
    {
        var s = c.transform.lossyScale;
        var scale = new Vector2(Mathf.Abs(s.x), Mathf.Abs(s.y));
        var size = c switch
        {
            BoxCollider2D box => box.size,
            CapsuleCollider2D cap => cap.size,
            CircleCollider2D circle => Vector2.one * circle.radius * 2f,
            _ => (Vector2)c.bounds.size / scale
        } * scale;
        var center = (Vector2)c.transform.position + c.offset * scale;
        return new Bounds(new Vector3(center.x, center.y, 0f), new Vector3(size.x, size.y, 1000f));
    }

    private static IEnumerable<Vector3Int> Neighbors8(Vector3Int c)
    {
        for (var dx = -1; dx <= 1; dx++)
        for (var dy = -1; dy <= 1; dy++)
            if (dx != 0 || dy != 0) yield return c + new Vector3Int(dx, dy, 0);
    }
}
