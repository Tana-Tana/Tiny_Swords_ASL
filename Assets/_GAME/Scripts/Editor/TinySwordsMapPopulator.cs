using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Kind = GeneratedDecoration.Kind;
using Random = System.Random;

// Lấp đầy map (scene hoặc Prefab Mode) kiểu game cốt truyện, 4 bước trong Tools > Tiny Swords > Populate:
//   1. Town & Buildings: thị trấn quanh chỗ Player xuất phát – công trình chính (Castle, Barracks, Monastery, Archery)
//      gần nhau, nhà dân + tháp canh; đường đi rộng 2 ô từ Player tới cửa từng công trình chính, sân trống trước cửa.
//      Lưu bố cục vào TownLayout trên map.
//   2. Decorations: ngoài thị trấn ~50% đất có trang trí (rừng, bụi, đá, tài nguyên), biển nhiều đá nước + vịt, mây;
//      trong thị trấn trang trí thưa, chừa đường + sân, viền đường bằng bụi/đá; đánh dấu MonsterSpawnArea ở bãi trống hoang dã.
//   3. Units: xếp gọn – lính gác hai bên cửa, hàng lính tập trước Barracks, hàng cung thủ trước Archery,
//      cặp lính tuần dọc đường, nhóm dân ở quảng trường. Chỉ trong thị trấn.
//   4. NPCs: mỗi NPC trong Environment/NPC đứng cạnh cửa một công trình chính khác nhau.
// Mỗi nút chạy lại chỉ thay prop cùng loại do nó sinh ra; prop đặt tay được giữ và được né.
public static class TinySwordsMapPopulator
{
    private const string Env = TinySwordsPropBuilder.PrefabRoot;
    private const string Menu = "Tools/Tiny Swords/Populate/";
    private static readonly string[] Factions = TinySwordsPropBuilder.Factions;
    private static readonly string[] Usable = Factions.Where(f => f != "Yellow").ToArray();   // không dùng màu vàng
    private static readonly string[] BuildingTypes = { "Castle", "Barracks", "Monastery", "Tower", "Archery", "House" };
    private static readonly string[] LandmarkTypes = { "Castle", "Barracks", "Monastery", "Archery" };

    private static Random rng;

    // ======================================================================
    // Menu
    // ======================================================================

    [MenuItem(Menu + "1. Town & Buildings")]
    private static void BuildingsMenu() => RunWithConfirm(Kind.Building, "thị trấn quanh Player: công trình chính, nhà dân, tháp canh, đường đi", PlaceBuildings);

    [MenuItem(Menu + "2. Decorations")]
    private static void DecorationsMenu() => RunWithConfirm(Kind.Decoration, "cây, bụi, đá, tài nguyên, đá nước, vịt, mây, vùng thả quái", Decorate);

    [MenuItem(Menu + "3. Units")]
    private static void UnitsMenu() => RunWithConfirm(Kind.Unit, "lính gác, lính tuần, dân làng trong thị trấn", PlaceUnits);

    [MenuItem(Menu + "4. NPCs")]
    private static void NpcMenu() => RunWithConfirm(Kind.Npc, "NPC trong " + Env + "/NPC (mỗi NPC một công trình chính)", PlaceNpcs);

    [MenuItem(Menu + "Clear/Buildings")] private static void ClearBuildings() => ClearKind(FindMap(), Kind.Building);
    [MenuItem(Menu + "Clear/Decorations")] private static void ClearDeco() => ClearKind(FindMap(), Kind.Decoration);
    [MenuItem(Menu + "Clear/Units")] private static void ClearUnits() => ClearKind(FindMap(), Kind.Unit);
    [MenuItem(Menu + "Clear/NPCs")] private static void ClearNpcs() => ClearKind(FindMap(), Kind.Npc);

    private static void RunWithConfirm(Kind kind, string what, System.Func<GameObject, int, string> run)
    {
        var map = FindMap();
        if (!map) { EditorUtility.DisplayDialog("Populate", "Không thấy map (object có ElevationManager).", "OK"); return; }
        var old = map.GetComponentsInChildren<GeneratedDecoration>(true).Count(g => g.kind == kind);
        if (!EditorUtility.DisplayDialog("Populate", $"Đặt ngẫu nhiên {what}.\n" +
                (old > 0 ? $"{old} object cùng loại do lần trước sinh ra sẽ được thay. " : "") + "Prop đặt tay được giữ nguyên.", "Đặt", "Hủy"))
            return;
        run(map, System.Environment.TickCount & 0x7fffffff);
    }

    // ======================================================================
    // 1. Thị trấn + công trình + đường đi
    // ======================================================================

    private class BuildingInfo
    {
        public string Type, Path;
        public Vector2 ColliderOffset, ColliderSize;
        public Rect Sprite;   // khung hình (toạ độ cục bộ so với gốc prefab)
    }

    private class PlacedBuilding
    {
        public string Type, Faction;
        public Vector3 Pos;
        public int Level;
        public BuildingInfo Info;
        public GameObject Go;
    }

    public static string PlaceBuildings(GameObject map, int seed)
    {
        var ctx = Begin(map, seed, Kind.Building, "Town & Buildings");
        var g = ctx.Grid;
        var placed = new List<PlacedBuilding>();
        var townFaction = Pick(Usable);

        // tâm thị trấn = chỗ Player xuất phát
        var start = g.NearestWalkable(g.WorldToCell(PlayerPosition(map) ?? g.CellToWorld(new Vector2Int(g.W / 2, g.H / 2))));
        var reach = g.Reachable(start, ctx.Blocked);
        var landCount = g.Cells().Count(c => g.Surface[c.x, c.y] >= 0);
        var byDist = g.Cells().Where(c => reach[c.x, c.y] && g.Surface[c.x, c.y] >= 0).Select(c => (c - start).magnitude).OrderBy(d => d).ToList();
        var radius = Mathf.Clamp(byDist.Count > 0 ? byDist[Mathf.Min(byDist.Count - 1, (int)(landCount * 0.10f))] : 24, 16, 30);
        bool InTown(Vector2Int c) => (c - start).magnitude <= radius;

        bool TryBuild(string type, string faction, Vector2Int c)
        {
            if (!g.In(c) || g.Surface[c.x, c.y] < 0) return false;
            var info = LoadBuilding(type, faction);
            var pos = g.Base(c);
            var level = g.Surface[c.x, c.y];
            if (info == null || !ctx.CanBuild(info, pos, level, out var cells)) return false;
            ctx.ClearDecorationsIn(cells);
            var go = ctx.Spawn(info.Path, pos, $"Props_L{level}", false);
            if (!go) return false;
            var tag = go.GetComponent<GeneratedDecoration>();
            tag.landmark = LandmarkTypes.Contains(type);
            tag.faction = faction;
            ctx.ClaimBuilding(info, pos);
            placed.Add(new PlacedBuilding { Type = type, Faction = faction, Pos = pos, Level = level, Info = info, Go = go });
            ctx.Count(tag.landmark ? type : type == "Tower" ? "tháp canh" : "nhà dân");
            return true;
        }

        List<Vector2Int> Sites(int minEdge) => g.Cells()
            .Where(c => reach[c.x, c.y] && InTown(c) && g.Surface[c.x, c.y] >= 0 && g.EdgeDist[c.x, c.y] >= minEdge && g.StairDist[c.x, c.y] >= 5)
            .ToList();

        // --- công trình chính, đặt gần nhau quanh Player ---
        var sites = Sites(4);
        var castleDone = sites.Where(c => (c - start).magnitude >= 6).OrderBy(c => Mathf.Abs((c - start).magnitude - 10)).Take(500)
            .Any(c => TryBuild("Castle", townFaction, c));
        if (!castleDone)
        {
            // không có chỗ đủ rộng: san phẳng ít nhất có thể quanh Player rồi đặt
            var info = LoadBuilding("Castle", townFaction);
            if (info != null && Flatten(ctx, info, start, out var spot))
            {
                g = ctx.Grid;
                reach = g.Reachable(start, ctx.Blocked);
                for (var t = 0; t < 60 && !castleDone; t++)
                    castleDone = TryBuild("Castle", townFaction, spot + new Vector2Int(rng.Next(-3, 4), rng.Next(-3, 4)));
                sites = Sites(4);
            }
        }

        var wideSites = g.Cells().Where(c => reach[c.x, c.y] && (c - start).magnitude <= radius * 1.5f && g.Surface[c.x, c.y] >= 0
                                             && g.EdgeDist[c.x, c.y] >= 3 && g.StairDist[c.x, c.y] >= 5).ToList();
        foreach (var type in new[] { "Barracks", "Monastery", "Archery", "Barracks", "Monastery", "Archery", "Barracks", "Monastery", "Archery", "Barracks", "Monastery" })
        {
            var landmarks = placed.Where(b => LandmarkTypes.Contains(b.Type)).ToList();
            // ưu tiên chỗ gần các công trình chính đã có (thị trấn liền khối)
            var candidates = wideSites
                .Where(c => (c - start).magnitude >= 5 && landmarks.All(b => (g.Base(c) - b.Pos).magnitude >= 8))
                .OrderBy(c => (c - start).magnitude + rng.Next(0, 4))
                .Take(400).ToList();
            foreach (var c in candidates)
                if (TryBuild(type, Pick(Usable), c)) break;
        }
        var farthest = placed.Select(b => (g.WorldToCell(b.Pos) - start).magnitude).DefaultIfEmpty(0).Max();
        radius = Mathf.Max(radius, farthest + 6);

        // --- sân trước cửa + đường đi từ Player tới cửa từng công trình chính ---
        var mains = placed.Where(b => LandmarkTypes.Contains(b.Type)).ToList();
        foreach (var b in mains)
            foreach (var c in ctx.FrontCells(b.Info, b.Pos, 1, 3))
                if (g.In(c) && g.Surface[c.x, c.y] == b.Level && !ctx.Blocked[c.x, c.y]) ctx.Plaza[c.x, c.y] = true;
        var parents = g.PathTree(start, ctx.Blocked);
        foreach (var b in mains)
        {
            var door = g.WorldToCell(b.Pos + new Vector3(0, -2.2f, 0));
            ctx.MarkPath(g.TracePath(parents, start, door));
        }
        ctx.ClearDecorationsIn(g.Cells().Where(c => ctx.Path[c.x, c.y] || ctx.Plaza[c.x, c.y]).ToList());

        // --- nhà dân xếp theo lưới cố định (cột cách 4 ô, hàng cách 5 ô) => ngay hàng thẳng lối; gần đường đặt trước ---
        var lattice = g.Cells().Where(c =>
            {
                var t = g.ToTile(c);
                return ((t.x % 4) + 4) % 4 == 0 && ((t.y % 5) + 5) % 5 == 0 && reach[c.x, c.y] && g.Surface[c.x, c.y] >= 0
                       && (c - start).magnitude <= radius * 1.2f;
            })
            .OrderBy(c => ctx.PathDist[c.x, c.y]).ThenBy(_ => rng.Next()).ToList();
        foreach (var c in lattice)
        {
            var near = placed.Where(b => LandmarkTypes.Contains(b.Type)).OrderBy(b => (b.Pos - g.CellToWorld(c)).sqrMagnitude).FirstOrDefault();
            TryBuild(Roll(0.9) ? "House" : "Tower", near != null && Roll(0.6) ? near.Faction : Pick(Usable), c);
        }

        // tháp canh ở rìa thị trấn
        foreach (var c in Sites(3).Where(c => (c - start).magnitude > radius * 0.75f).OrderBy(_ => rng.Next()))
        {
            if (placed.Count(b => b.Type == "Tower") >= 12) break;
            if (placed.Any(b => b.Type == "Tower" && (b.Pos - g.Base(c)).magnitude < 10)) continue;
            TryBuild("Tower", Pick(Usable), c);
        }

        SaveLayout(ctx, g.CellToWorld(start), radius, mains.Select(b => b.Go.transform)
            .OrderBy(t => t.name.StartsWith("Castle") ? 0 : 1).ThenBy(t => (t.position - g.CellToWorld(start)).sqrMagnitude).ToList());
        ctx.Counts["bán kính thị trấn"] = Mathf.RoundToInt(radius);
        ctx.Counts["ô đường đi"] = g.Cells().Count(c => ctx.Path[c.x, c.y]);
        return End(ctx);
    }

    // đường mòn: tile bóng nhuộm nâu nhạt trên các ô đường, mỗi tầng một tilemap (vẽ ngay trên mặt cỏ tầng đó)
    private static void PaintRoads(Context ctx)
    {
        var g = ctx.Grid;
        var tile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tiny Swords/Terrain/Tileset/Tilemap Settings/Shadow.asset");
        if (!tile) return;
        var root = new GameObject("Roads");
        root.transform.SetParent(ctx.Map.transform, false);
        root.AddComponent<GeneratedDecoration>().kind = Kind.Building;
        Undo.RegisterCreatedObjectUndo(root, "Roads");
        foreach (var level in g.Cells().Where(c => ctx.Path[c.x, c.y] && g.Surface[c.x, c.y] >= 0).Select(c => g.Surface[c.x, c.y]).Distinct())
        {
            var go = new GameObject($"Road_L{level}", typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(root.transform, false);
            var r = go.GetComponent<TilemapRenderer>();
            r.sortingLayerName = $"Level{level}";
            r.sortingOrder = -9;
            var map = go.GetComponent<Tilemap>();
            map.color = new Color(0.78f, 0.62f, 0.42f, 0.5f);
            foreach (var c in g.Cells().Where(c => ctx.Path[c.x, c.y] && g.Surface[c.x, c.y] == level))
                map.SetTile(new Vector3Int(c.x + g.X0, c.y + g.Y0, 0), tile);
        }
    }

    private static void SaveLayout(Context ctx, Vector3 center, float radius, List<Transform> landmarks)
    {
        var layout = ctx.Map.GetComponent<TownLayout>();
        if (!layout) layout = Undo.AddComponent<TownLayout>(ctx.Map);
        Undo.RecordObject(layout, "Town Layout");
        var g = ctx.Grid;
        layout.center = center;
        layout.radius = radius;
        layout.pathCells = g.Cells().Where(c => ctx.Path[c.x, c.y]).Select(g.ToTile).ToList();
        layout.plazaCells = g.Cells().Where(c => ctx.Plaza[c.x, c.y]).Select(g.ToTile).ToList();
        layout.landmarks = landmarks;
        EditorUtility.SetDirty(layout);
    }

    private static BuildingInfo LoadBuilding(string type, string faction)
    {
        var path = type == "House" ? $"Houses/House{R(1, 3)}_{faction}" : $"{type}/{type}_{faction}";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Env}/{path}.prefab");
        if (!prefab) return null;
        var box = prefab.GetComponent<BoxCollider2D>();
        var sr = prefab.GetComponentInChildren<SpriteRenderer>();
        if (!box || !sr || !sr.sprite) return null;
        var b = sr.sprite.bounds;
        var off = sr.transform.localPosition;
        return new BuildingInfo
        {
            Type = type, Path = path, ColliderOffset = box.offset, ColliderSize = box.size,
            Sprite = new Rect(b.min.x + off.x, b.min.y + off.y, b.size.x, b.size.y),
        };
    }

    // ======================================================================
    // 2. Trang trí
    // ======================================================================

    public static string Decorate(GameObject map, int seed)
    {
        var ctx = Begin(map, seed, Kind.Decoration, "Decorations");
        var g = ctx.Grid;
        var layout = map.GetComponent<TownLayout>();
        var townCenter = layout ? g.WorldToCell(layout.center) : new Vector2Int(-9999, -9999);
        var townRadius = layout ? layout.radius : 0f;
        float TownDist(Vector2Int c) => layout ? (c - townCenter).magnitude : 9999f;

        // vùng noise: ~60% đất là vùng trang trí, trong đó ~60% là rừng
        float o1 = rng.Next(10000), o2 = rng.Next(10000), o3 = rng.Next(10000);
        var raw = new float[g.W, g.H];
        var forestRaw = new float[g.W, g.H];
        foreach (var c in g.Cells())
        {
            raw[c.x, c.y] = Fbm(c.x * 0.06f + o1, c.y * 0.06f + o1);
            forestRaw[c.x, c.y] = Fbm(c.x * 0.09f + o2, c.y * 0.09f + o2);
        }
        var landCells = g.Cells().Where(c => g.Surface[c.x, c.y] >= 0).ToList();
        var decoCut = Quantile(landCells.Select(c => raw[c.x, c.y]), 0.4f);
        var forestCut = Quantile(landCells.Where(c => raw[c.x, c.y] > decoCut).Select(c => forestRaw[c.x, c.y]), 0.4f);
        bool Deco(Vector2Int c) => raw[c.x, c.y] > decoCut;
        bool Forest(Vector2Int c) => Deco(c) && forestRaw[c.x, c.y] > forestCut;
        bool Pine(Vector2Int c) => Mathf.PerlinNoise(c.x * 0.04f + o3, c.y * 0.04f + o3) > 0.5f;

        string[] bushes = { "Bushes/Bush_1", "Bushes/Bush_2", "Bushes/Bush_3", "Bushes/Bush_4" };
        string[] rocks = { "Rocks/Rock_1", "Rocks/Rock_2", "Rocks/Rock_3", "Rocks/Rock_4" };
        string[] stumps = { "Resources/Stump_1", "Resources/Stump_2", "Resources/Stump_3", "Resources/Stump_4" };
        string[] gold = { "Resources/GoldStone_1", "Resources/GoldStone_2", "Resources/GoldStone_3", "Resources/GoldStone_4", "Resources/GoldStone_5", "Resources/GoldStone_6" };

        foreach (var c in landCells.OrderBy(_ => rng.Next()))
        {
            var level = g.Surface[c.x, c.y];
            if (ctx.Blocked[c.x, c.y] || ctx.Path[c.x, c.y] || ctx.Plaza[c.x, c.y] || !g.SmallOk(c)) continue;
            var pos = g.Jitter(c, rng);
            var pathDist = ctx.PathDist[c.x, c.y];

            // viền đường: bụi / đá lác đác cách đường 1 ô
            if (pathDist == 2) { if (Roll(0.45)) ctx.Place(Pick(Roll(0.7) ? bushes : rocks), pos, level, 1.2f, "viền đường"); continue; }
            if (pathDist < 2) continue;

            var inTown = TownDist(c) <= townRadius;
            if (inTown)
            {
                // trong thị trấn: thưa, chỉ cây rìa thị trấn
                if (TownDist(c) > townRadius * 0.7f && g.TreeOk(c) && Forest(c) && Roll(0.35)) ctx.Place(Pick("Trees/Tree_3", "Trees/Tree_4"), pos, level, 1.6f, "cây");
                else if (Roll(0.05)) ctx.Place(Pick(bushes), pos, level, 1.4f, "bụi");
                continue;
            }

            if (!Deco(c)) continue;
            var treeOk = g.TreeOk(c);
            if (Forest(c))
            {
                var edge = g.Neighbors(c).Any(n => g.In(n) && !Forest(n));
                if (treeOk && Roll(0.9)) ctx.Place(Pick(Pine(c) ? new[] { "Trees/Tree_1", "Trees/Tree_2" } : new[] { "Trees/Tree_3", "Trees/Tree_4" }), pos, level, 1.35f, "cây");
                else if ((edge || !treeOk) && Roll(0.6)) ctx.Place(Pick(bushes), pos, level, 1.1f, "bụi");
                else if (Roll(0.06)) ctx.Place(Pick(stumps), pos, level, 1.2f, "gốc cây");
            }
            else if (Roll(0.32)) ctx.Place(Pick(bushes), pos, level, 1.1f, "bụi");
            else if (Roll(0.05)) ctx.Place(Pick(rocks), pos, level, 1.3f, "đá");
            else if (level >= 1 && Roll(0.015)) ctx.Cluster(gold, pos, level, R(1, 3), 1.6f, 2.2f, "quặng vàng");
            else if (level <= 1 && Roll(0.014))
            {
                if (ctx.Cluster(new[] { "Resources/Sheep" }, pos, level, R(2, 4), 1.0f, 2.0f, "cừu") > 0 && Roll(0.3))
                    ctx.Place("Resources/MeatPile", pos + new Vector3(R(-2, 2), -1.5f, 0), level, 1.2f, "đống thịt");
            }
        }

        // biển: đá nhấp nhô và vịt, cả gần lẫn xa bờ
        string[] waterRocks = { "WaterRocks/WaterRock_1", "WaterRocks/WaterRock_2", "WaterRocks/WaterRock_3", "WaterRocks/WaterRock_4" };
        foreach (var c in g.Cells().Where(c => g.Surface[c.x, c.y] == -1).OrderBy(_ => rng.Next()))
        {
            var d = g.LandDist[c.x, c.y];
            if (d < 2 || d > 10) continue;
            var nearShore = d <= 5;
            if (Roll(nearShore ? 0.02 : 0.008)) ctx.Place(Pick(waterRocks), g.Jitter(c, rng), -1, 2.2f, "đá nước");
            else if (Roll(nearShore ? 0.003 : 0.0015)) ctx.Cluster(new[] { "Ducks/Duck_Right", "Ducks/Duck_Left" }, g.Jitter(c, rng), -1, R(2, 5), 0.9f, 2f, "vịt");
        }

        // mây khắp map; trên đất mờ đi (CloudDrift)
        var grounds = g.Tilemaps.Where(t => t.name.EndsWith("_Ground")).ToArray();
        var clouds = new List<Vector3>();
        for (var t = 0; t < 600 && clouds.Count < Mathf.Max(10, g.W * g.H / 1600); t++)
        {
            var p = g.CellToWorld(new Vector2Int(rng.Next(g.W), rng.Next(g.H)));
            if (clouds.Any(o => (o - p).magnitude < 12f)) continue;
            var go = ctx.Spawn("Clouds/Cloud_" + R(1, 8), p, "Clouds", false);
            if (!go) continue;
            var drift = go.GetComponent<CloudDrift>();
            if (drift)
            {
                drift.Configure(g.CellToWorld(Vector2Int.zero).x - 10, g.CellToWorld(new Vector2Int(g.W - 1, 0)).x + 10);
                drift.SnapAlpha(grounds);
            }
            clouds.Add(p);
        }
        ctx.Counts["mây"] = clouds.Count;

        // vùng thả quái: bãi trống ngoài thị trấn
        var areas = new List<Vector3>();
        foreach (var c in landCells.Where(c => TownDist(c) > townRadius + 6 && g.EdgeDist[c.x, c.y] >= 4 && g.StairDist[c.x, c.y] >= 4).OrderBy(_ => rng.Next()))
        {
            var p = g.CellToWorld(c);
            if (areas.Any(a => (a - p).magnitude < 16) || !ctx.Free(p, 2.5f)) continue;
            var r = 2.5f;
            while (r < 6f && ctx.Free(p, r + 0.5f) && g.EdgeDist[c.x, c.y] > r) r += 0.5f;
            var go = new GameObject($"MonsterArea_{areas.Count + 1}");
            go.transform.SetParent(Container(map, "MonsterAreas"), false);
            go.transform.position = p;
            var area = go.AddComponent<MonsterSpawnArea>();
            area.radius = r;
            area.level = g.Surface[c.x, c.y];
            go.AddComponent<GeneratedDecoration>().kind = Kind.Decoration;
            Undo.RegisterCreatedObjectUndo(go, "Decorations");
            areas.Add(p);
        }
        ctx.Counts["vùng thả quái"] = areas.Count;
        return End(ctx);
    }

    // ======================================================================
    // 3. Người – xếp gọn trong thị trấn
    // ======================================================================

    public static string PlaceUnits(GameObject map, int seed)
    {
        var ctx = Begin(map, seed, Kind.Unit, "Units");
        var g = ctx.Grid;
        var layout = map.GetComponent<TownLayout>();
        if (!layout) { Debug.LogWarning("[Populate] Chưa có thị trấn. Chạy \"1. Town & Buildings\" trước."); return End(ctx); }
        var townCenter = g.WorldToCell(layout.center);

        var buildings = ctx.Props.Where(p => BuildingType(p.name) != null && (g.WorldToCell(p.transform.position) - townCenter).magnitude <= layout.radius + 4)
            .Select(p => (tr: p.transform, type: BuildingType(p.name), faction: FactionOf(p), box: p.GetComponent<BoxCollider2D>()))
            .Where(b => b.box).ToList();

        string Unit(string kind, string faction) => kind == "Pawn" ? $"Workers/Pawn_{faction}" : $"Guards_{kind}/{kind}_{faction}";
        Vector3 Snap(Vector3 p) => new(Mathf.Round(p.x * 2) / 2f, Mathf.Round(p.y * 2) / 2f, 0);

        foreach (var b in buildings)
        {
            var pos = b.tr.position;
            var level = g.LevelAt(pos);
            if (level < 0) continue;
            var half = b.box.size.x / 2 + 0.7f;
            var door = pos + new Vector3(0, -1.5f, 0);   // ngay ngoài vòng sân 1 ô quanh chân nhà
            void Guards(string kind) // hai lính đối xứng hai bên cửa, quay vào giữa
            {
                ctx.PlaceUnit(Unit(kind, b.faction), Snap(door + new Vector3(-half, 0, 0)), level, door);
                ctx.PlaceUnit(Unit(kind, b.faction), Snap(door + new Vector3(half, 0, 0)), level, door);
            }
            void Row(string kind, int n, Vector3 from, float spacing, Vector3 look)   // hàng thẳng
            {
                for (var i = 0; i < n; i++) ctx.PlaceUnit(Unit(kind, b.faction), Snap(from + new Vector3(i * spacing, 0, 0)), level, look);
            }

            switch (b.type)
            {
                case "Castle":
                    Guards("Lancer");
                    Row("Warrior", 2, door + new Vector3(-half - 1.5f, -1.5f, 0), 1f, door);
                    Row("Warrior", 2, door + new Vector3(half + 0.5f, -1.5f, 0), 1f, door);
                    break;
                case "Barracks":
                    Guards("Warrior");
                    // hàng lính tập 2 x 3 bên cạnh sân, cùng quay về một hướng
                    var side = Roll(0.5) ? 1 : -1;
                    var drill = door + new Vector3(side * (half + 2.5f), -1f, 0);
                    for (var r = 0; r < 2; r++)
                        Row(Roll(0.5) ? "Warrior" : "Lancer", 3, drill + new Vector3(side < 0 ? -2f : 0, -r * 1.2f, 0), 1f, drill + new Vector3(-side * 5, 0, 0));
                    break;
                case "Monastery": Guards("Monk"); break;
                case "Archery":
                    var aside = Roll(0.5) ? 1 : -1;
                    Row("Archer", 3, door + new Vector3(aside > 0 ? half + 1f : -half - 3f, -1.3f, 0), 1.1f, door + new Vector3(aside * 10, -1.3f, 0));
                    break;
                case "Tower": ctx.PlaceUnit(Unit("Archer", b.faction), Snap(door + new Vector3(half, 0, 0)), level, door); break;
                case "House": if (Roll(0.5)) ctx.PlaceUnit(Unit("Pawn", b.faction), Snap(door + new Vector3(Roll(0.5) ? half : -half, -0.3f, 0)), level, door); break;
            }
        }

        // lính tuần: cặp lính đứng hai bên đường, cách nhau ~14 ô dọc đường
        var path = layout.pathCells.Select(t => t - new Vector2Int(g.X0, g.Y0)).Where(g.In).ToList();
        var posts = new List<Vector2Int>();
        foreach (var c in path.OrderBy(_ => rng.Next()))
        {
            if (posts.Any(p => (p - c).magnitude < 14) || ctx.PathDist[c.x, c.y] != 1) continue;
            var level = g.Surface[c.x, c.y];
            if (level < 0) continue;
            var sides = g.Neighbors(c).Concat(g.Neighbors(c).SelectMany(g.Neighbors)).Where(n => g.In(n) && !ctx.Path[n.x, n.y] && g.Surface[n.x, n.y] == level).Distinct().Take(2).ToList();
            if (sides.Count < 2) continue;
            var faction = buildings.Count > 0 ? buildings.OrderBy(b => (b.tr.position - g.CellToWorld(c)).sqrMagnitude).First().faction : Pick(Usable);
            var kind = Pick("Warrior", "Lancer");
            if (ctx.PlaceUnit(Unit(kind, faction), Snap(g.CellToWorld(sides[0])), level, g.CellToWorld(c), minEdge: 2) |
                ctx.PlaceUnit(Unit(kind, faction), Snap(g.CellToWorld(sides[1])), level, g.CellToWorld(c), minEdge: 2))
                posts.Add(c);
        }

        // dân làng: vài nhóm nhỏ đứng quây quanh một điểm ở quảng trường gần công trình chính
        foreach (var lm in layout.landmarks.Where(t => t).Take(4))
        {
            var level = g.LevelAt(lm.position);
            var centerPoint = Snap(lm.position + new Vector3(Roll(0.5) ? 4f : -4f, -3.5f, 0));
            var n = R(2, 3);
            for (var i = 0; i < n; i++)
            {
                var a = i * Mathf.PI * 2 / n;
                ctx.PlaceUnit(Unit("Pawn", FactionOf(lm.GetComponent<MapProp>())), Snap(centerPoint + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.7f, 0)), level, centerPoint);
            }
        }
        return End(ctx);
    }

    // ======================================================================
    // 4. NPC – mỗi NPC một công trình chính
    // ======================================================================

    public static string PlaceNpcs(GameObject map, int seed)
    {
        var ctx = Begin(map, seed, Kind.Npc, "NPCs");
        var g = ctx.Grid;
        var npcs = AssetDatabase.FindAssets("t:Prefab", new[] { $"{Env}/NPC" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToList();
        if (npcs.Count == 0) return End(ctx);

        var layout = map.GetComponent<TownLayout>();
        var center = layout ? layout.center : g.CellToWorld(new Vector2Int(g.W / 2, g.H / 2));
        var landmarks = (layout ? layout.landmarks.Where(t => t).ToList() : new List<Transform>())
            .Concat(ctx.Props.Where(p => BuildingType(p.name) is "Castle" or "Barracks" or "Monastery" or "Archery").Select(p => p.transform)
                .OrderBy(t => (t.position - center).sqrMagnitude))
            .Distinct().ToList();
        if (landmarks.Count == 0) { Debug.LogWarning("[Populate] Chưa có công trình chính. Chạy \"1. Town & Buildings\" trước."); return End(ctx); }

        var used = new HashSet<Transform>();
        foreach (var npc in npcs)
        {
            var assetPath = npc.Substring(Env.Length + 1).Replace(".prefab", "");
            var done = false;
            foreach (var lm in landmarks.Where(t => !used.Contains(t)))
            {
                var level = g.LevelAt(lm.position);
                var box = lm.GetComponent<BoxCollider2D>();
                var half = box ? box.size.x / 2 : 1f;
                // đứng sát cửa, lệch sang một bên để không chắn lối vào
                foreach (var offset in new[] { new Vector3(-1f, -1.6f), new Vector3(1f, -1.6f), new Vector3(-half, -1.8f), new Vector3(half, -1.8f), new Vector3(-1.5f, -2.6f), new Vector3(1.5f, -2.6f) })
                    if (ctx.PlaceUnit(assetPath, lm.position + offset, level, lm.position + new Vector3(0, -3, 0), flipVisual: false, allowPlaza: true)) { done = true; break; }
                if (done) { used.Add(lm); break; }
            }
            if (!done) Debug.LogWarning($"[Populate] Hết công trình chính trống cho NPC {assetPath}.");
        }
        return End(ctx);
    }

    // ======================================================================
    // San phẳng tối thiểu để đặt Castle
    // ======================================================================

    // Thử các vị trí trên tầng L (đã có mặt cỏ tầng L bên dưới), tính các khối tầng L+1 chắn chỗ,
    // chọn vị trí phải gỡ ít ô nhất rồi gỡ NGUYÊN các khối đó (kèm các tầng trên nó, vách, bóng, bậc thang,
    // collider tầng, trigger). Gỡ nguyên khối để không phải vẽ lại viền và không làm hỏng đường lên các tầng còn lại.
    private static bool Flatten(Context ctx, BuildingInfo info, Vector2Int around, out Vector2Int spot)
    {
        spot = default;
        var g = ctx.Grid;
        var maps = g.Tilemaps;
        Tilemap Get(string n) => maps.FirstOrDefault(t => t.name == n);
        const int top = 4;
        var ground = Enumerable.Range(0, top + 1).Select(k => Get($"L{k}_Ground")).ToArray();
        Vector3Int Cell(Vector2Int c) => new(c.x + g.X0, c.y + g.Y0, 0);
        bool Has(int k, Vector2Int c) => k <= top && ground[k] && ground[k].HasTile(Cell(c));

        var compOf = new Dictionary<(int, Vector2Int), int>();
        var comps = new List<(int level, List<Vector2Int> cells)>();
        for (var k = 1; k <= top; k++)
            foreach (var c in g.Cells())
            {
                if (!Has(k, c) || compOf.ContainsKey((k, c))) continue;
                var list = new List<Vector2Int>();
                var q = new Queue<Vector2Int>();
                q.Enqueue(c);
                compOf[(k, c)] = comps.Count;
                while (q.Count > 0)
                {
                    var x = q.Dequeue();
                    list.Add(x);
                    foreach (var n in g.Neighbors(x))
                        if (g.In(n) && Has(k, n) && !compOf.ContainsKey((k, n))) { compOf[(k, n)] = comps.Count; q.Enqueue(n); }
                }
                comps.Add((k, list));
            }

        var costCache = new Dictionary<int, int>();
        int Cost(int id)
        {
            if (costCache.TryGetValue(id, out var v)) return v;
            var cells = new HashSet<Vector2Int>(comps[id].cells);
            v = cells.Count + comps.Where(t => t.level > comps[id].level && cells.Contains(t.cells[0])).Sum(t => t.cells.Count);
            costCache[id] = v;
            return v;
        }

        var w = Mathf.CeilToInt(info.Sprite.width) + 2;
        var h = Mathf.CeilToInt(info.Sprite.height) + 2;
        var best = int.MaxValue;
        HashSet<int> bestSet = null;
        for (var dx = -30; dx <= 30; dx++)
        for (var dy = -30; dy <= 30; dy++)
        {
            var c = around + new Vector2Int(dx, dy);
            for (var L = 0; L < top; L++)
            {
                var need = new HashSet<int>();
                var ok = true;
                for (var x = c.x - w / 2; x <= c.x + w / 2 && ok; x++)
                for (var y = c.y - 1; y <= c.y + h && ok; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!g.In(cell) || !Has(L, cell)) { ok = false; break; }
                    var s0 = g.Surface[cell.x, cell.y];
                    if (s0 == L) continue;
                    if (s0 >= 0 && s0 < L) { ok = false; break; }
                    var id = -1;
                    for (var r = 0; r <= 1 && id < 0; r++)
                    for (var ax = -r; ax <= r && id < 0; ax++)
                    for (var ay = -r; ay <= r + 1 && id < 0; ay++)
                        if (compOf.TryGetValue((L + 1, cell + new Vector2Int(ax, ay)), out var found)) id = found;
                    if (id < 0) { ok = false; break; }
                    need.Add(id);
                }
                if (!ok || need.Count == 0) continue;
                var cost = need.Sum(Cost) + (int)(c - around).magnitude;
                // tránh xoá mất hẳn một tầng (vd. khối tầng 4 duy nhất của map)
                foreach (var lv in need.Select(i => comps[i].level).Distinct())
                    if (comps.Count(t => t.level == lv) <= need.Count(i => comps[i].level == lv)) cost += 100000;
                if (cost < best) { best = cost; bestSet = need; spot = c; }
            }
        }
        if (bestSet == null) return false;

        var removed = new HashSet<Vector2Int>(bestSet.SelectMany(i => comps[i].cells));
        var baseLevel = comps[bestSet.First()].level - 1;
        var area = new HashSet<Vector2Int>(removed.SelectMany(c => Around(c, 2)));
        Undo.RegisterCompleteObjectUndo(maps.Cast<Object>().ToArray(), "Flatten");
        var stairCells = new HashSet<Vector2Int>();
        for (var k = baseLevel + 1; k <= top; k++)
        {
            var gm = Get($"L{k}_Ground");
            var cm = Get($"L{k}_Cliff");
            var sm = Get($"L{k}_Shadow");
            foreach (var c in removed)
            {
                if (gm) gm.SetTile(Cell(c), null);
                if (sm) { sm.SetTile(Cell(c), null); sm.SetTile(Cell(c + Vector2Int.down), null); }
            }
            if (!cm) continue;
            foreach (var c in removed.SelectMany(c => Around(c, 1)).Distinct())
            {
                var tile = cm.GetTile(Cell(c));
                if (!tile) continue;
                if (IsStairName(tile.name)) stairCells.Add(c);
                cm.SetTile(Cell(c), null);
            }
        }

        var col = Get($"Collision_L{baseLevel}");
        if (col) foreach (var c in removed.SelectMany(c => Around(c, 1))) col.SetTile(Cell(c), null);
        for (var k = baseLevel + 1; k <= top; k++)
        {
            var ck = Get($"Collision_L{k}");
            if (ck) foreach (var c in area) ck.SetTile(Cell(c), null);
        }

        var triggers = ctx.Map.transform.Find("ElevationTriggers");
        if (triggers)
            foreach (var t in triggers.Cast<Transform>().ToList())
                if (stairCells.Contains(g.WorldToCell(t.position))) Undo.DestroyObjectImmediate(t.gameObject);

        var baseContainer = Container(ctx.Map, $"Props_L{baseLevel}");
        foreach (var p in ctx.Props.Where(p => p && area.Contains(g.WorldToCell(p.transform.position)) && p.transform.parent
                                               && p.transform.parent.name.StartsWith("Props_L")
                                               && int.TryParse(p.transform.parent.name.Substring(7), out var lv) && lv > baseLevel).ToList())
        {
            if (p.GetComponent<GeneratedDecoration>()) { Undo.DestroyObjectImmediate(p.gameObject); ctx.Props.Remove(p); }
            else { Undo.SetTransformParent(p.transform, baseContainer, "Flatten"); p.ApplySorting(); }
        }

        ctx.Grid = MapGrid.Read(ctx.Map);
        ctx.Counts["ô san phẳng"] = removed.Count;
        return true;
    }

    // ép san phẳng chỗ cho Castle quanh tâm map (dùng để kiểm tra / gọi tay)
    public static string FlattenForCastle(GameObject map)
    {
        var ctx = Begin(map, 1, Kind.Building, "Flatten");
        var info = LoadBuilding("Castle", Usable[1]);
        var ok = info != null && Flatten(ctx, info, new Vector2Int(ctx.Grid.W / 2, ctx.Grid.H / 2), out var spot)
                 && ctx.Grid.Surface[spot.x, spot.y] >= 0;
        return ok ? End(ctx) : "không san phẳng được";
    }

    private static IEnumerable<Vector2Int> Around(Vector2Int c, int r)
    {
        for (var dx = -r; dx <= r; dx++)
        for (var dy = -r; dy <= r; dy++)
            yield return new Vector2Int(c.x + dx, c.y + dy);
    }

    // ======================================================================
    // Bối cảnh chung của một lượt đặt
    // ======================================================================

    private class Context
    {
        public GameObject Map;
        public MapGrid Grid;
        public Kind Kind;
        public int UndoGroup;
        public bool[,] Blocked;          // chân công trình (+ 1 ô sân quanh chân)
        public bool[,] SpriteTaken;      // phần hình công trình
        public bool[,] Path, Plaza;      // đường đi và sân trước cửa công trình chính
        public int[,] PathDist;          // khoảng cách tới đường (1 = ô đường)
        public List<MapProp> Props;      // prop còn lại sau khi xoá loại đang làm
        public readonly Dictionary<string, int> Counts = new();
        private readonly Dictionary<Vector2Int, List<(Vector2 p, float r)>> hash = new();

        public void Count(string k) => Counts[k] = Counts.TryGetValue(k, out var n) ? n + 1 : 1;

        public bool Free(Vector3 pos, float r)
        {
            var key = Key(pos);
            for (var dx = -3; dx <= 3; dx++)
            for (var dy = -3; dy <= 3; dy++)
                if (hash.TryGetValue(key + new Vector2Int(dx, dy), out var list) &&
                    list.Any(o => (o.p - (Vector2)pos).sqrMagnitude < Mathf.Pow(Mathf.Max(r, o.r), 2)))
                    return false;
            return true;
        }

        public void Reserve(Vector3 pos, float r)
        {
            var key = Key(pos);
            if (!hash.TryGetValue(key, out var list)) hash[key] = list = new List<(Vector2, float)>();
            list.Add((pos, r));
        }

        private static Vector2Int Key(Vector3 p) => new(Mathf.FloorToInt(p.x / 2f), Mathf.FloorToInt(p.y / 2f));

        // ---- trang trí ----
        public bool Place(string prefab, Vector3 pos, int level, float minDist, string label)
        {
            var c = Grid.WorldToCell(pos);
            if (!Grid.In(c)) return false;
            if (level >= 0 && (Grid.Surface[c.x, c.y] != level || Blocked[c.x, c.y] || Path[c.x, c.y] || Plaza[c.x, c.y])) return false;
            if (level < 0 && Grid.Surface[c.x, c.y] != -1) return false;
            if (!Free(pos, minDist)) return false;
            if (!Spawn(prefab, pos, level < 0 ? "Props_Water" : $"Props_L{level}", true)) return false;
            Reserve(pos, minDist);
            Count(label);
            return true;
        }

        public int Cluster(string[] prefabs, Vector3 center, int level, int count, float minDist, float radius, string label)
        {
            var placed = 0;
            for (var t = 0; t < count * 6 && placed < count; t++)
            {
                var p = center + new Vector3((float)(rng.NextDouble() * 2 - 1) * radius, (float)(rng.NextDouble() * 2 - 1) * radius, 0);
                var c = Grid.WorldToCell(p);
                if (!Grid.In(c)) continue;
                var ok = level < 0 ? Grid.Surface[c.x, c.y] == -1 && Grid.LandDist[c.x, c.y] >= 2 : Grid.Surface[c.x, c.y] == level && Grid.SmallOk(c);
                if (ok && Place(prefabs[rng.Next(prefabs.Length)], p, level, minDist, label)) placed++;
            }
            return placed;
        }

        // ---- người: quay mặt về phía `look`; không đứng trên đường ----
        public bool PlaceUnit(string prefab, Vector3 pos, int level, Vector3 look, bool flipVisual = true, bool allowPlaza = true, int minEdge = 1)
        {
            foreach (var d in new[] { Vector2.zero, new(0.5f, 0), new(-0.5f, 0), new(0, -0.5f), new(0, 0.5f), new(1, 0), new(-1, 0), new(0, -1), new(0.5f, -0.5f), new(-0.5f, -0.5f) })
                if (PlaceUnitAt(prefab, pos + (Vector3)d, level, look, flipVisual, allowPlaza, minEdge)) return true;
            return false;
        }

        private bool PlaceUnitAt(string prefab, Vector3 pos, int level, Vector3 look, bool flipVisual, bool allowPlaza, int minEdge)
        {
            var c = Grid.WorldToCell(pos);
            if (!Grid.In(c) || Grid.Surface[c.x, c.y] != level || Blocked[c.x, c.y] || Path[c.x, c.y]) return false;
            if (!allowPlaza && Plaza[c.x, c.y]) return false;
            if (Grid.EdgeDist[c.x, c.y] < minEdge || Grid.StairDist[c.x, c.y] < 2 || !Free(pos, 0.75f)) return false;
            var go = Spawn(prefab, pos, $"Props_L{level}", false);
            if (!go) return false;
            if (flipVisual)
            {
                var sr = go.transform.Find("Visual")?.GetComponent<SpriteRenderer>();
                if (sr) sr.flipX = look.x < pos.x - 0.2f || (Mathf.Abs(look.x - pos.x) <= 0.2f && rng.NextDouble() < 0.5);
            }
            Reserve(pos, 0.75f);
            Count(prefab.StartsWith("NPC") ? "NPC" : prefab.Split('/')[1].Split('_')[0]);
            return true;
        }

        // ---- công trình ----
        public bool CanBuild(BuildingInfo info, Vector3 pos, int level, out List<Vector2Int> claim)
        {
            claim = null;
            var footRect = new Rect(pos.x + info.ColliderOffset.x - info.ColliderSize.x / 2, pos.y + info.ColliderOffset.y - info.ColliderSize.y / 2,
                info.ColliderSize.x, info.ColliderSize.y);
            var core = new HashSet<Vector2Int>(CellsIn(footRect));
            var foot = CellsIn(new Rect(footRect.x - 1, footRect.y - 1, footRect.width + 2, footRect.height + 2));
            foreach (var c in foot)
            {
                if (!Grid.In(c) || Blocked[c.x, c.y] || Path[c.x, c.y] || Plaza[c.x, c.y]) return false;
                // thân nhà: cùng tầng, cách mép >= 1, xa bậc thang; vòng sân quanh chỉ cần không trùng thứ khác
                if (core.Contains(c) && (Grid.Surface[c.x, c.y] != level || Grid.EdgeDist[c.x, c.y] < 1 || Grid.StairDist[c.x, c.y] < 3)) return false;
                if (!core.Contains(c) && Grid.IsStair(c)) return false;
            }

            // phần hình: không che tầng khác/nước, không chồng công trình khác, không đè đường
            var sprite = CellsIn(new Rect(pos.x + info.Sprite.xMin + 0.3f, pos.y + info.Sprite.yMin + 0.3f, info.Sprite.width - 0.6f, info.Sprite.height - 0.6f));
            // mái nhà được ló ra trên đất thấp hơn, không trùm tầng cao hơn / vách / nước
            foreach (var c in sprite)
                if (!Grid.In(c) || Grid.Surface[c.x, c.y] < 0 || Grid.Surface[c.x, c.y] > level || SpriteTaken[c.x, c.y] || Path[c.x, c.y] || Plaza[c.x, c.y]) return false;

            // trước cửa: 2 hàng ô cùng tầng, đi được (để người chơi vào được công trình)
            foreach (var c in FrontCells(info, pos, 1, 2))
                if (!Grid.In(c) || Grid.Surface[c.x, c.y] != level || Blocked[c.x, c.y] || SpriteTaken[c.x, c.y]) return false;

            var spriteRect = new Rect(pos.x + info.Sprite.xMin, pos.y + info.Sprite.yMin, info.Sprite.width, info.Sprite.height);
            if (Props.Any(p => p && !IsKind(p, Kind.Decoration) && spriteRect.Contains(p.transform.position))) return false;
            if (!KeepsPassable(foot, level)) return false;
            claim = foot.Concat(sprite).Distinct().ToList();
            return true;
        }

        public void ClaimBuilding(BuildingInfo info, Vector3 pos)
        {
            foreach (var c in CellsIn(new Rect(pos.x + info.ColliderOffset.x - info.ColliderSize.x / 2 - 1, pos.y + info.ColliderOffset.y - info.ColliderSize.y / 2 - 1,
                         info.ColliderSize.x + 2, info.ColliderSize.y + 2)))
                if (Grid.In(c)) Blocked[c.x, c.y] = true;
            foreach (var c in CellsIn(new Rect(pos.x + info.Sprite.xMin, pos.y + info.Sprite.yMin, info.Sprite.width, info.Sprite.height)))
                if (Grid.In(c)) SpriteTaken[c.x, c.y] = true;
            Reserve(pos, 0.5f);   // chân nhà đã chặn bằng Blocked
        }

        // các ô phía trước cửa (dưới chân công trình) từ `near` tới `far` ô
        public List<Vector2Int> FrontCells(BuildingInfo info, Vector3 pos, int near, int far)
        {
            var w = info.ColliderSize.x;
            var x0 = pos.x + info.ColliderOffset.x - w / 2;
            var yBottom = pos.y + info.ColliderOffset.y - info.ColliderSize.y / 2;
            return CellsIn(new Rect(x0, yBottom - 1 - far, w, far - near + 1));
        }

        public void MarkPath(List<Vector2Int> cells)
        {
            foreach (var c in cells)
            {
                Path[c.x, c.y] = true;
                // nới rộng thành 2 ô: thêm ô bên phải / bên dưới nếu cùng tầng và đi được
                foreach (var n in new[] { c + Vector2Int.right, c + Vector2Int.down })
                    if (Grid.In(n) && !Blocked[n.x, n.y] && (Grid.Surface[n.x, n.y] == Grid.Surface[c.x, c.y] || Grid.IsStair(n)) && Grid.Surface[n.x, n.y] != -1)
                    {
                        Path[n.x, n.y] = true;
                        break;
                    }
            }
            PathDist = Grid.Distance(c => Path[c.x, c.y]);
        }

        public void ClearDecorationsIn(List<Vector2Int> cells)
        {
            var set = new HashSet<Vector2Int>(cells);
            foreach (var p in Props.Where(p => p && IsKind(p, Kind.Decoration) && set.Contains(Grid.WorldToCell(p.transform.position))).ToList())
            {
                Undo.DestroyObjectImmediate(p.gameObject);
                Props.Remove(p);
            }
        }

        private bool KeepsPassable(List<Vector2Int> foot, int level)
        {
            var footSet = new HashSet<Vector2Int>(foot);
            bool Walk(Vector2Int c) => Grid.In(c) && Grid.Surface[c.x, c.y] == level && !Blocked[c.x, c.y] && !footSet.Contains(c);
            var ring = foot.SelectMany(c => Grid.Neighbors(c)).Where(Walk).Distinct().ToList();
            if (ring.Count == 0) return true;

            var minX = foot.Min(c => c.x) - 14; var maxX = foot.Max(c => c.x) + 14;
            var minY = foot.Min(c => c.y) - 14; var maxY = foot.Max(c => c.y) + 14;
            var seen = new HashSet<Vector2Int> { ring[0] };
            var q = new Queue<Vector2Int>();
            q.Enqueue(ring[0]);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var n in Grid.Neighbors(c))
                    if (n.x >= minX && n.x <= maxX && n.y >= minY && n.y <= maxY && Walk(n) && seen.Add(n)) q.Enqueue(n);
            }
            return ring.All(seen.Contains);
        }

        public GameObject Spawn(string prefabPath, Vector3 pos, string containerName, bool randomFlip)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Env}/{prefabPath}.prefab");
            if (!prefab) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Container(Map, containerName));
            go.transform.position = pos;
            var tag = go.AddComponent<GeneratedDecoration>();
            tag.kind = Kind;
            tag.faction = Factions.FirstOrDefault(f => prefab.name.EndsWith("_" + f));
            if (randomFlip && rng.NextDouble() < 0.5)
            {
                var sr = go.transform.Find("Visual")?.GetComponent<SpriteRenderer>();
                if (sr) sr.flipX = !sr.flipX;
            }
            go.GetComponent<MapProp>()?.ApplySorting();
            Undo.RegisterCreatedObjectUndo(go, "Populate");
            return go;
        }

        public List<Vector2Int> CellsIn(Rect r)
        {
            var list = new List<Vector2Int>();
            for (var x = Mathf.FloorToInt(r.xMin); x <= Mathf.FloorToInt(r.xMax - 0.001f); x++)
            for (var y = Mathf.FloorToInt(r.yMin); y <= Mathf.FloorToInt(r.yMax - 0.001f); y++)
                list.Add(new Vector2Int(x - Grid.X0, y - Grid.Y0));
            return list;
        }
    }

    private static Context Begin(GameObject map, int seed, Kind kind, string undoName)
    {
        rng = new Random(seed);
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(undoName);
        var ctx = new Context { Map = map, Kind = kind, UndoGroup = Undo.GetCurrentGroup() };
        ClearKind(map, kind);

        var g = ctx.Grid = MapGrid.Read(map);
        ctx.Blocked = new bool[g.W, g.H];
        ctx.SpriteTaken = new bool[g.W, g.H];
        ctx.Path = new bool[g.W, g.H];
        ctx.Plaza = new bool[g.W, g.H];
        ctx.Props = map.GetComponentsInChildren<MapProp>(true).ToList();

        // bố cục thị trấn cũ (đường + sân) – trừ khi đang làm lại thị trấn
        var layout = map.GetComponent<TownLayout>();
        if (layout && kind != Kind.Building)
        {
            foreach (var t in layout.pathCells) { var c = t - new Vector2Int(g.X0, g.Y0); if (g.In(c)) ctx.Path[c.x, c.y] = true; }
            foreach (var t in layout.plazaCells) { var c = t - new Vector2Int(g.X0, g.Y0); if (g.In(c)) ctx.Plaza[c.x, c.y] = true; }
        }
        ctx.PathDist = g.Distance(c => ctx.Path[c.x, c.y]);

        // prop còn lại: công trình chặn chân + phần hình; vật khác giữ khoảng cách
        foreach (var p in ctx.Props)
        {
            var type = BuildingType(p.name);
            var box = p.GetComponent<BoxCollider2D>();
            if (type != null && box)
            {
                var b = box.bounds;
                foreach (var c in ctx.CellsIn(new Rect(b.min.x - 1, b.min.y - 1, b.size.x + 2, b.size.y + 2)))
                    if (g.In(c)) ctx.Blocked[c.x, c.y] = true;
                var sr = p.GetComponentInChildren<SpriteRenderer>();
                if (sr)
                    foreach (var c in ctx.CellsIn(new Rect(sr.bounds.min.x, sr.bounds.min.y, sr.bounds.size.x, sr.bounds.size.y)))
                        if (g.In(c)) ctx.SpriteTaken[c.x, c.y] = true;
                ctx.Reserve(p.transform.position, 0.5f);
            }
            else if (!(kind == Kind.Building && IsKind(p, Kind.Decoration)))   // thị trấn được phép dẹp trang trí do tool sinh
                ctx.Reserve(p.transform.position, 0.9f);
        }
        return ctx;
    }

    private static string End(Context ctx)
    {
        Undo.CollapseUndoOperations(ctx.UndoGroup);
        EditorSceneManager.MarkSceneDirty(ctx.Map.scene);
        var summary = $"[Populate:{ctx.Kind}] " + string.Join(", ", ctx.Counts.Select(kv => $"{kv.Key} {kv.Value}"));
        Debug.Log(summary);
        return summary;
    }

    private static void ClearKind(GameObject map, Kind kind)
    {
        if (!map) return;
        foreach (var g in map.GetComponentsInChildren<GeneratedDecoration>(true).Where(g => g.kind == kind).ToList())
            Undo.DestroyObjectImmediate(g.gameObject);
    }

    // ======================================================================
    // Đọc map từ tilemap
    // ======================================================================

    private class MapGrid
    {
        public int X0, Y0, W, H;
        public int[,] Surface;   // -1 nước, -2 vách/bậc thang, 0..4 tầng
        public int[,] EdgeDist, LandDist, StairDist;
        public HashSet<Vector2Int> Stairs = new();
        public List<Tilemap> Tilemaps;
        private const int MaxLevel = 4, WaterMargin = 14;

        public static MapGrid Read(GameObject map)
        {
            var g = new MapGrid { Tilemaps = map.GetComponentsInChildren<Tilemap>(true).ToList() };
            Tilemap Get(string n) => g.Tilemaps.FirstOrDefault(t => t.name == n);
            var b = Get("L0_Ground").cellBounds;
            g.X0 = b.xMin - WaterMargin; g.Y0 = b.yMin - WaterMargin;
            g.W = b.size.x + WaterMargin * 2; g.H = b.size.y + WaterMargin * 2;
            g.Surface = new int[g.W, g.H];

            var ground = Enumerable.Range(0, MaxLevel + 1).Select(k => Get($"L{k}_Ground")).ToArray();
            var cliff = Enumerable.Range(0, MaxLevel + 1).Select(k => k == 0 ? null : Get($"L{k}_Cliff")).ToArray();
            for (var x = 0; x < g.W; x++)
            for (var y = 0; y < g.H; y++)
            {
                var cell = new Vector3Int(x + g.X0, y + g.Y0, 0);
                var level = -1;
                for (var k = MaxLevel; k >= 0 && level < 0; k--)
                    if (ground[k] && ground[k].HasTile(cell)) level = k;
                for (var k = 1; k <= MaxLevel; k++)
                {
                    if (!cliff[k] || !cliff[k].HasTile(cell)) continue;
                    if (IsStairName(cliff[k].GetTile(cell).name)) g.Stairs.Add(new Vector2Int(x, y));
                    if (k > level) level = -2;
                }
                g.Surface[x, y] = level;
            }

            g.EdgeDist = g.Bfs(c => g.Neighbors(c).Any(n => !g.In(n) || g.Surface[n.x, n.y] != g.Surface[c.x, c.y]), (a, n) => g.Surface[n.x, n.y] == g.Surface[a.x, a.y]);
            g.LandDist = g.Bfs(c => g.Surface[c.x, c.y] != -1, (a, n) => g.Surface[n.x, n.y] == -1);
            g.StairDist = g.Bfs(g.Stairs.Contains, (a, n) => true);
            return g;
        }

        public bool IsStair(Vector2Int c) => Stairs.Contains(c);

        // đi bộ được giữa a và b (cùng tầng, hoặc qua ô bậc thang)
        private bool Passable(Vector2Int c, bool[,] blocked) => In(c) && !blocked[c.x, c.y] && (Surface[c.x, c.y] >= 0 || Stairs.Contains(c));
        private bool Step(Vector2Int a, Vector2Int b, bool[,] blocked) =>
            Passable(b, blocked) && (Surface[a.x, a.y] == Surface[b.x, b.y] || Stairs.Contains(a) || Stairs.Contains(b));

        public bool[,] Reachable(Vector2Int start, bool[,] blocked)
        {
            var seen = new bool[W, H];
            if (!In(start)) return seen;
            var q = new Queue<Vector2Int>();
            q.Enqueue(start);
            seen[start.x, start.y] = true;
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var n in Neighbors(c))
                    if (In(n) && !seen[n.x, n.y] && Step(c, n, blocked)) { seen[n.x, n.y] = true; q.Enqueue(n); }
            }
            return seen;
        }

        // cây đường đi ngắn nhất từ start (ưu tiên đi giữa, tránh sát mép): Dijkstra với chi phí 1..4
        public Vector2Int[,] PathTree(Vector2Int start, bool[,] blocked)
        {
            var parent = new Vector2Int[W, H];
            var dist = new int[W, H];
            foreach (var c in Cells()) { dist[c.x, c.y] = int.MaxValue; parent[c.x, c.y] = new Vector2Int(-1, -1); }
            var buckets = new List<List<Vector2Int>> { new() { start } };
            dist[start.x, start.y] = 0;
            for (var d = 0; d < buckets.Count; d++)
                foreach (var c in buckets[d])
                {
                    if (dist[c.x, c.y] != d) continue;
                    foreach (var n in Neighbors(c))
                    {
                        if (!Step(c, n, blocked)) continue;
                        var cost = 1 + (Stairs.Contains(n) ? 0 : EdgeDist[n.x, n.y] < 2 ? 3 : EdgeDist[n.x, n.y] < 3 ? 1 : 0);
                        var nd = d + cost;
                        if (nd >= dist[n.x, n.y]) continue;
                        dist[n.x, n.y] = nd;
                        parent[n.x, n.y] = c;
                        while (buckets.Count <= nd) buckets.Add(new List<Vector2Int>());
                        buckets[nd].Add(n);
                    }
                }
            return parent;
        }

        public List<Vector2Int> TracePath(Vector2Int[,] parent, Vector2Int start, Vector2Int goal)
        {
            var path = new List<Vector2Int>();
            if (!In(goal)) return path;
            // đích có thể rơi vào ô không đi được: lấy ô đã tới gần nhất
            if (goal != start && parent[goal.x, goal.y].x < 0)
                goal = Cells().Where(c => parent[c.x, c.y].x >= 0).OrderBy(c => (c - goal).sqrMagnitude).FirstOrDefault();
            for (var c = goal; In(c) && path.Count < 2000; c = parent[c.x, c.y])
            {
                path.Add(c);
                if (c == start) break;
            }
            return path;
        }

        public Vector2Int NearestWalkable(Vector2Int c) =>
            In(c) && Surface[c.x, c.y] >= 0 ? c : Cells().Where(x => Surface[x.x, x.y] >= 0 && EdgeDist[x.x, x.y] >= 2).OrderBy(x => (x - c).sqrMagnitude).First();

        public int[,] Distance(System.Func<Vector2Int, bool> source) => Bfs(source, (a, n) => true);

        // vật nhỏ: cách mép >= 2 ô và ở vùng rộng (gần đó có ô cách mép >= 3); cây: cách mép >= 3
        public bool SmallOk(Vector2Int c)
        {
            if (StairDist[c.x, c.y] < 4) return false;
            var e = EdgeDist[c.x, c.y];
            if (e >= 3) return true;
            if (e < 2) return false;
            var level = Surface[c.x, c.y];
            for (var dx = -2; dx <= 2; dx++)
            for (var dy = -2; dy <= 2; dy++)
            {
                var n = new Vector2Int(c.x + dx, c.y + dy);
                if (In(n) && Surface[n.x, n.y] == level && EdgeDist[n.x, n.y] >= 3) return true;
            }
            return false;
        }

        public bool TreeOk(Vector2Int c) => StairDist[c.x, c.y] >= 4 && EdgeDist[c.x, c.y] >= 3;

        public int LevelAt(Vector3 world)
        {
            var c = WorldToCell(world);
            return In(c) ? Surface[c.x, c.y] : -1;
        }

        public IEnumerable<Vector2Int> Cells()
        {
            for (var x = 0; x < W; x++)
            for (var y = 0; y < H; y++)
                yield return new Vector2Int(x, y);
        }

        public IEnumerable<Vector2Int> Neighbors(Vector2Int c)
        {
            yield return c + Vector2Int.up;
            yield return c + Vector2Int.down;
            yield return c + Vector2Int.left;
            yield return c + Vector2Int.right;
        }

        public bool In(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < W && c.y < H;
        public Vector2Int ToTile(Vector2Int c) => new(c.x + X0, c.y + Y0);
        public Vector3 CellToWorld(Vector2Int c) => new(c.x + X0 + 0.5f, c.y + Y0 + 0.5f, 0);
        public Vector3 Base(Vector2Int c) => new(c.x + X0 + 0.5f, c.y + Y0 + 0.15f, 0);   // gốc công trình: sát mép dưới ô
        public Vector2Int WorldToCell(Vector3 p) => new(Mathf.FloorToInt(p.x) - X0, Mathf.FloorToInt(p.y) - Y0);

        public Vector3 Jitter(Vector2Int c, Random r) =>
            CellToWorld(c) + new Vector3((float)(r.NextDouble() - 0.5) * 0.6f, (float)(r.NextDouble() - 0.5) * 0.6f, 0);

        private int[,] Bfs(System.Func<Vector2Int, bool> source, System.Func<Vector2Int, Vector2Int, bool> canStep)
        {
            var d = new int[W, H];
            var q = new Queue<Vector2Int>();
            foreach (var c in Cells())
            {
                if (source(c)) { d[c.x, c.y] = 1; q.Enqueue(c); }
                else d[c.x, c.y] = int.MaxValue;
            }
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var n in Neighbors(c))
                    if (In(n) && d[n.x, n.y] > d[c.x, c.y] + 1 && canStep(c, n)) { d[n.x, n.y] = d[c.x, c.y] + 1; q.Enqueue(n); }
            }
            return d;
        }
    }

    // ======================================================================
    // Tiện ích
    // ======================================================================

    private static GameObject FindMap()
    {
        var manager = StageUtility.GetCurrentStageHandle().FindComponentOfType<ElevationManager>();
        return manager ? manager.gameObject : null;
    }

    private static Vector3? PlayerPosition(GameObject map)
    {
        var player = StageUtility.GetStageHandle(map).FindComponentOfType<Player>();
        if (!player) player = Object.FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        return player ? player.transform.position : null;
    }

    private static Transform Container(GameObject map, string name)
    {
        var props = map.transform.Find("Props");
        if (!props)
        {
            props = new GameObject("Props").transform;
            props.SetParent(map.transform, false);
            Undo.RegisterCreatedObjectUndo(props.gameObject, "Populate");
        }
        var c = props.Find(name);
        if (c) return c;
        c = new GameObject(name).transform;
        c.SetParent(props, false);
        Undo.RegisterCreatedObjectUndo(c.gameObject, "Populate");
        return c;
    }

    private static bool IsStairName(string n) => n.EndsWith("_32") || n.EndsWith("_33") || n.EndsWith("_38") || n.EndsWith("_39");

    // loại công trình theo tên prefab: "House2_Blue" -> House
    private static string BuildingType(string name) => BuildingTypes.FirstOrDefault(name.StartsWith);

    private static bool IsKind(MapProp p, Kind kind)
    {
        var tag = p.GetComponent<GeneratedDecoration>();
        return tag && tag.kind == kind;
    }

    private static string FactionOf(MapProp p)
    {
        if (!p) return Factions[1];
        var tag = p.GetComponent<GeneratedDecoration>();
        if (tag && !string.IsNullOrEmpty(tag.faction)) return tag.faction;
        return Factions.FirstOrDefault(f => p.name.Contains("_" + f)) ?? Factions[1];
    }

    private static List<string> Repeat(int n, System.Func<string> f) => Enumerable.Range(0, n).Select(_ => f()).ToList();

    private static float Quantile(IEnumerable<float> values, float q)
    {
        var list = values.OrderBy(v => v).ToList();
        return list.Count == 0 ? 1f : list[Mathf.Clamp((int)(list.Count * q), 0, list.Count - 1)];
    }

    private static bool Roll(double p) => rng.NextDouble() < p;
    private static int R(int a, int b) => rng.Next(a, b + 1);
    private static string Pick(params string[] items) => items[rng.Next(items.Length)];

    private static float Fbm(float x, float y)
    {
        float sum = 0, amp = 1, norm = 0, f = 1;
        for (var i = 0; i < 3; i++)
        {
            sum += Mathf.PerlinNoise(x * f, y * f) * amp;
            norm += amp;
            amp *= 0.5f;
            f *= 2f;
        }
        return sum / norm;
    }
}
