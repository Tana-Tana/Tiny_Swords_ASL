using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Random = System.Random;

// Sinh đảo Tiny Swords ~300x300 ô vào scene đang mở:
// nước, bọt sóng, đất thấp, 4 tầng cao (bóng + vách + mặt cỏ + cầu thang), va chạm theo tầng.
public static class TinySwordsMapGenerator
{
    private const int N = 190;
    private const int MaxLevel = 4;
    private const string RootName = "TinySwordsMap";
    internal const string TileDir = "Assets/Tiny Swords/Terrain/Tileset/Tilemap Settings";
    private const string WaterSprite = "Assets/Tiny Swords/Terrain/Tileset/Water Background color.png";
    private const string SeedPref = "TinySwordsMapGenerator.Seed";

    // màu cỏ theo tầng (Tilemap_color1..5)
    // bảng phối màu theo vùng (Tilemap_color1..5 cho tầng 0..4), hai tầng liền nhau luôn tương phản
    // 1 vàng-xanh, 2 xanh non, 3 xanh đậm, 4 ô-liu, 5 ngọc lam
    private static readonly int[][] Palettes =
    {
        new[] { 1, 3, 2, 4, 3 },   // đồng cỏ
        new[] { 2, 3, 5, 1, 3 },   // xuân
        new[] { 3, 5, 2, 4, 5 },   // ngọc lam
        new[] { 1, 5, 3, 2, 5 },   // đầm phá
    };

    // mask N=1 E=2 S=4 W=8 -> số mảnh 1..16 (theo Unity Tile Guide)
    internal static readonly int[] MaskToPiece = { 16, 15, 10, 7, 13, 14, 1, 4, 12, 9, 11, 8, 3, 6, 2, 5 };
    // số mảnh -> chỉ số sprite trong sheet 576x384
    private static readonly int[] FlatIndex = { -1, 0, 1, 2, 8, 9, 10, 16, 17, 18, 24, 25, 26, 3, 11, 19, 27 };
    internal static readonly int[] ElevIndex = { -1, 4, 5, 6, 12, 13, 14, 20, 21, 22, 28, 29, 30, 7, 15, 23, 31, 34, 35, 36, 37, 40, 41, 42, 43 };
    internal const int StairWestTop = 32, StairWestBottom = 38, StairEastTop = 33, StairEastBottom = 39;

    // "Default" (nhân vật + prop, sắp theo Y) nằm trên mọi tầng địa hình
    private static readonly string[] SortingOrder = { "Background", "Level0", "Level1", "Level2", "Level3", "Level4", "Default", "Sky" };

    private static readonly Vector2Int Up = Vector2Int.up, Down = Vector2Int.down, Left = Vector2Int.left, Right = Vector2Int.right;

    private enum Shape { Block, Round, Ridge, Rect }

    private class Stair
    {
        public Vector2Int Top, Bottom, Inner;
        public bool West;   // cầu thang nằm bên trái mặt cỏ
        public Vector2Int Landing => Bottom + Down;
    }

    private class Plateau
    {
        public int Id, Level, Parent = -1, Biome;
        public bool Removed;
        public HashSet<Vector2Int> Top, Cliff;
        public readonly List<Stair> Stairs = new();
        public readonly List<int> Children = new();
        public bool[,] Mask;   // mặt cỏ, dùng làm nền cho tầng con
    }

    private static Random rng;
    private static bool[,] land;
    private static int[,] distSea, distLand;
    private static bool[][,] top, cliff, stairTop, stairBot, reserved;
    private static List<Plateau> plateaus;
    private static int removedPlateaus;
    private static IEnumerable<Plateau> Alive => plateaus.Where(p => !p.Removed);

    // mỗi lần bấm ra một quần đảo mới; seed ghi vào log (gọi Generate(seed) để dựng lại đúng map đó)
    [MenuItem("Tools/Tiny Swords/Generate Island Map")]
    public static void GenerateMenu()
    {
        if (GameObject.Find(RootName) && !EditorUtility.DisplayDialog("Generate Island Map",
                $"Sinh map mới sẽ XÓA \"{RootName}\" hiện tại, kể cả mọi chỉnh sửa tay và prop đã đặt.\nTiếp tục?",
                "Sinh map mới", "Hủy"))
            return;

        // thử tối đa 10 seed, lấy seed đầu tiên đạt đủ 4 tầng
        var seed = System.Environment.TickCount & 0x7fffffff;
        for (var i = 0; i < 10 && !Plan(seed); i++) seed = (seed * 1103515245 + 12345) & 0x7fffffff;
        EditorPrefs.SetInt(SeedPref, seed);
        Generate(seed);
    }

    // chỉ tính toán (không đụng scene); trả về true nếu đủ cả 4 tầng
    private static bool Plan(int seed)
    {
        rng = new Random(seed);
        top = NewLevels(); cliff = NewLevels(); stairTop = NewLevels(); stairBot = NewLevels(); reserved = NewLevels();
        plateaus = new List<Plateau>();

        GenerateArchipelago();
        PlaceZoneElevations();
        EnsureAllLevels();
        removedPlateaus = RemoveUnreachable();
        return Alive.Any(p => p.Level == MaxLevel);
    }

    public static string Generate(int seed)
    {
        Plan(seed);

        var summary = BuildScene(seed);
        SavePreview();
        Debug.Log(summary);
        return summary;
    }

    // ---------------- quần đảo: các cụm nhỏ nối bằng dải đất ----------------

    private class Zone
    {
        public Vector2Int Center;
        public HashSet<Vector2Int> Cells;
        public bool Big, Main;
        public int Comp, Biome;
    }

    private static List<Zone> zones;
    private static bool[,] bridge;
    private static int[,] comp, nearComp, distBridge, zoneOf;
    private static int[][,] owner;
    private static List<Vector2Int> bridgeEnds;

    private static void GenerateArchipelago()
    {
        land = new bool[N, N];
        bridge = new bool[N, N];
        zones = new List<Zone>();
        bridgeEnds = new List<Vector2Int>();

        var mainCenter = new Vector2Int(N / 2, N / 2);
        var main = MakeMainIsland(mainCenter);
        foreach (var p in main) land[p.x, p.y] = true;
        zones.Add(new Zone { Center = mainCenter, Cells = main, Big = true, Main = true });

        // tâm cụm: vài cụm lớn (núi cao) trước, rồi lấp các cụm thường
        var bigCenters = new List<Vector2Int>();
        for (var t = 0; t < 3000 && bigCenters.Count < 2; t++)
        {
            var c = new Vector2Int(rng.Next(40, N - 40), rng.Next(40, N - 40));
            if ((c - mainCenter).magnitude >= 56 && bigCenters.All(o => (o - c).magnitude >= 70)) bigCenters.Add(c);
        }
        var centers = new List<Vector2Int>();
        for (var t = 0; t < 8000; t++)
        {
            var c = new Vector2Int(rng.Next(28, N - 28), rng.Next(28, N - 28));
            if (bigCenters.All(o => (o - c).magnitude >= 40) && centers.All(o => (o - c).magnitude >= 22)) centers.Add(c);
        }

        foreach (var (c, big) in bigCenters.Select(c => (c, true)).Concat(centers.Select(c => (c, false))))
        {
            for (var t = 0; t < 25; t++)
            {
                var s = big
                    ? MakeShape(c, R(30, 36), R(24, 28), Shape.Block)
                    : MakeShape(c, R(16, 28), R(12, 20), rng.NextDouble() < 0.75 ? Shape.Block : Shape.Round);
                if (s.Count < (big ? 450 : 100)) continue;
                if (s.Any(p => Edge(p) < 10 || NearLand(p, 3, null))) continue;
                foreach (var p in s) land[p.x, p.y] = true;
                zones.Add(new Zone { Center = c, Cells = s, Big = big });
                break;
            }
        }

        // lấp chỗ trống 2 lượt: cụm vừa rồi cụm nhỏ, để biển giữa các cụm hẹp lại
        foreach (var (clear, minW, maxW, minH, maxH, minCells) in new[] { (7, 12, 24, 10, 18, 70), (5, 8, 16, 7, 12, 40) })
        {
            for (var t = 0; t < 8000; t++)
            {
                var c = new Vector2Int(rng.Next(20, N - 20), rng.Next(20, N - 20));
                if (NearLand(c, clear, null)) continue;
                var s = MakeShape(c, R(minW, maxW), R(minH, maxH), rng.NextDouble() < 0.75 ? Shape.Block : Shape.Round);
                if (s.Count < minCells || s.Any(p => Edge(p) < 10 || NearLand(p, 3, null))) continue;
                foreach (var p in s) land[p.x, p.y] = true;
                zones.Add(new Zone { Center = c, Cells = s });
            }
        }

        ConnectZones();

        // đảo tí hon trang trí giữa biển (không nối, chỉ để ngắm): 1x1, dải hẹp, cụm nhỏ
        distLand = Distance(land, false);
        var islets = 0;
        for (var tries = 0; tries < 12000 && islets < 70; tries++)
        {
            int x = rng.Next(10, N - 10), y = rng.Next(10, N - 10);
            if (land[x, y] || distLand[x, y] < 3) continue;

            var cells = new List<Vector2Int>();
            switch (rng.Next(6))
            {
                case 0: cells.Add(new Vector2Int(x, y)); break;                                               // 1x1
                case 1: cells.AddRange(new[] { new Vector2Int(x, y), new Vector2Int(x + 1, y) }); break;        // 1x2
                case 2: cells.AddRange(new[] { new Vector2Int(x, y), new Vector2Int(x, y + 1) }); break;
                case 3:                                                                                        // 2x2
                    cells.AddRange(new[] { new Vector2Int(x, y), new Vector2Int(x + 1, y), new Vector2Int(x, y + 1), new Vector2Int(x + 1, y + 1) });
                    break;
                case 4: for (var i = 0; i < R(3, 4); i++) cells.Add(new Vector2Int(x + i, y)); break;          // dải
                default:                                                                                       // chữ L
                    cells.AddRange(new[] { new Vector2Int(x, y), new Vector2Int(x + 1, y), new Vector2Int(x, y + 1) });
                    if (rng.NextDouble() < 0.5) cells.Add(new Vector2Int(x + 2, y));
                    break;
            }

            var ok = cells.All(c => In(c.x, c.y) && Edge(c) > 7 && !NearLand(c, 2, null));
            if (!ok) continue;
            foreach (var c in cells) land[c.x, c.y] = true;
            islets++;
        }

        distLand = Distance(land, false);
        distSea = Distance(land, true);
        distBridge = Distance(bridge, false);
        LabelComponents();
        AssignBiomes();
        foreach (var z in zones) z.Comp = comp[z.Cells.First().x, z.Cells.First().y];
    }

    // đảo chính: khối lớn, có 2–3 hồ bên trong và một kênh nước ăn từ biển vào hồ
    private static HashSet<Vector2Int> MakeMainIsland(Vector2Int c)
    {
        int w = R(50, 56), h = R(40, 44);
        var s = MakeShape(c, w, h, Shape.Block);
        var lakes = new List<Vector2Int>();
        for (var t = 0; t < 200 && lakes.Count < R(2, 3); t++)
        {
            var lc = new Vector2Int(c.x + R(-w / 2 + 9, w / 2 - 9), c.y + R(-h / 2 + 8, h / 2 - 8));
            if (Mathf.Abs(lc.x - c.x) < 13 && Mathf.Abs(lc.y - c.y) < 10) continue;   // chừa lõi giữa cho đỉnh núi
            if (lakes.Any(o => (o - lc).magnitude < 14)) continue;
            foreach (var cell in MakeShape(lc, R(5, 8), R(4, 6), Shape.Round)) s.Remove(cell);
            lakes.Add(lc);
        }

        if (lakes.Count > 0)
        {
            // kênh rộng 3 ô từ một hồ ra bờ biển gần nhất
            var lake = lakes[rng.Next(lakes.Count)];
            var b = Bounds(s);
            var exits = new[]
            {
                new Vector2Int(lake.x, b.yMin), new Vector2Int(lake.x, b.yMax),
                new Vector2Int(b.xMin, lake.y), new Vector2Int(b.xMax, lake.y),
            };
            var exit = exits.OrderBy(e => (e - lake).sqrMagnitude).First();
            foreach (var cell in CarvePath(lake, exit, exit.y == lake.y))
                for (var dx = -1; dx <= 1; dx++)
                for (var dy = -1; dy <= 1; dy++)
                    s.Remove(new Vector2Int(cell.x + dx, cell.y + dy));
        }
        return Clean(s);
    }

    // nối mọi cụm: cây khung theo dải đất dựng được thật; còn cụm lẻ thì nới khoảng hở và thử lại; thêm vài cạnh vòng
    private static void ConnectZones()
    {
        var edges = new List<(int a, int b, float d)>();
        for (var i = 0; i < zones.Count; i++)
        for (var j = i + 1; j < zones.Count; j++)
        {
            if ((zones[i].Center - zones[j].Center).magnitude > 90) continue;
            edges.Add((i, j, Gap(zones[i], zones[j])));
        }
        edges.Sort((x, y) => x.d.CompareTo(y.d));

        var parent = Enumerable.Range(0, zones.Count).ToArray();
        int Find(int x) => parent[x] == x ? x : parent[x] = Find(parent[x]);

        foreach (var clearance in new[] { 3, 2, 1 })
            foreach (var (a, b, _) in edges)
                if (Find(a) != Find(b) && TryBridge(zones[a], zones[b], clearance))
                    parent[Find(a)] = Find(b);

        foreach (var (a, b, d) in edges)
            if (d <= 8 && rng.NextDouble() < 0.15) TryBridge(zones[a], zones[b], 3);

        var groups = Enumerable.Range(0, zones.Count).Select(Find).Distinct().Count();
        if (groups > 1) Debug.LogWarning($"[TinySwordsMap] Còn {groups} nhóm đảo chưa nối được.");
    }

    private static float Gap(Zone za, Zone zb)
    {
        var best = float.MaxValue;
        foreach (var a in za.Cells)
        {
            if (OrthCount(za.Cells, a) == 4) continue;
            foreach (var b in zb.Cells)
            {
                if (OrthCount(zb.Cells, b) == 4) continue;
                var d = Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
                if (d < best) best = d;
            }
        }
        return best;
    }

    private static bool TryBridge(Zone za, Zone zb, int clearance)
    {
        var aEdge = za.Cells.Where(c => OrthCount(za.Cells, c) < 4).ToList();
        var bEdge = zb.Cells.Where(c => OrthCount(zb.Cells, c) < 4).ToList();
        Vector2Int pa = default, pb = default;
        var best = float.MaxValue;
        foreach (var a in aEdge)
        foreach (var b in bEdge)
        {
            var d = (a - b).sqrMagnitude;
            if (d < best) { best = d; pa = a; pb = b; }
        }

        for (var variant = 0; variant < 6; variant++)
        {
            var path = CarvePath(pa, pb, variant % 2 == 0);
            var thick = rng.NextDouble() < 0.3 ? 3 : 2;
            var offset = thick == 3 ? -1 : 0;
            var cells = new HashSet<Vector2Int>();
            foreach (var pc in path)
                for (var dx = 0; dx < thick; dx++)
                for (var dy = 0; dy < thick; dy++)
                    cells.Add(new Vector2Int(pc.x + dx + offset, pc.y + dy + offset));

            bool Own(Vector2Int p) => za.Cells.Contains(p) || zb.Cells.Contains(p) || cells.Contains(p);
            var ok = cells.All(c => In(c.x, c.y) && Edge(c) > 6 && (za.Cells.Contains(c) || zb.Cells.Contains(c) || !NearLand(c, clearance, Own)));
            if (!ok) continue;

            foreach (var c in cells) { land[c.x, c.y] = true; bridge[c.x, c.y] = true; }
            bridgeEnds.Add(pa);
            bridgeEnds.Add(pb);
            return true;
        }
        return false;
    }

    // đường ziczac theo trục, mỗi đoạn thẳng dài 3–9 ô
    private static List<Vector2Int> CarvePath(Vector2Int from, Vector2Int to, bool horizontal)
    {
        var path = new List<Vector2Int> { from };
        var cur = from;
        while (cur != to && path.Count < 500)
        {
            int dx = System.Math.Sign(to.x - cur.x), dy = System.Math.Sign(to.y - cur.y);
            if (dx == 0) horizontal = false;
            if (dy == 0) horizontal = true;
            var run = R(3, 9);
            for (var k = 0; k < run && cur != to; k++)
            {
                if (horizontal ? cur.x == to.x : cur.y == to.y) break;
                cur += horizontal ? new Vector2Int(dx, 0) : new Vector2Int(0, dy);
                path.Add(cur);
            }
            horizontal = !horizontal;
        }
        return path;
    }

    private static bool NearLand(Vector2Int c, int r, System.Func<Vector2Int, bool> ignore)
    {
        for (var dx = -r; dx <= r; dx++)
        for (var dy = -r; dy <= r; dy++)
        {
            var p = new Vector2Int(c.x + dx, c.y + dy);
            if (Get(land, p) && (ignore == null || !ignore(p))) return true;
        }
        return false;
    }

    // vùng màu: noise tần số thấp tại tâm cụm, chia đều 4 nhóm theo thứ hạng -> các cụm gần nhau cùng bảng màu
    private static void AssignBiomes()
    {
        float o = rng.Next(10000);
        var ranked = zones.Select((z, i) => (i, n: Mathf.PerlinNoise(z.Center.x * 0.009f + o, z.Center.y * 0.009f + o)))
            .OrderBy(t => t.n).ToList();
        for (var r = 0; r < ranked.Count; r++)
            zones[ranked[r].i].Biome = r * Palettes.Length / Mathf.Max(1, ranked.Count);

        foreach (var z in zones.Where(z => z.Main)) z.Biome = 1;

        // mọi ô (dải nối, đảo tí hon, nước) thuộc cụm gần nhất
        zoneOf = new int[N, N];
        var q = new Queue<Vector2Int>();
        for (var x = 0; x < N; x++)
        for (var y = 0; y < N; y++) zoneOf[x, y] = -1;
        for (var i = 0; i < zones.Count; i++)
            foreach (var c in zones[i].Cells) { zoneOf[c.x, c.y] = i; q.Enqueue(c); }
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            foreach (var n in new[] { c + Up, c + Down, c + Left, c + Right })
                if (In(n.x, n.y) && zoneOf[n.x, n.y] < 0) { zoneOf[n.x, n.y] = zoneOf[c.x, c.y]; q.Enqueue(n); }
        }

        owner = new int[MaxLevel + 2][,];
        for (var k = 0; k < owner.Length; k++) owner[k] = new int[N, N];
    }

    private static void LabelComponents()
    {
        comp = new int[N, N];
        nearComp = new int[N, N];
        var q = new Queue<Vector2Int>();
        for (var x = 0; x < N; x++)
        for (var y = 0; y < N; y++) { comp[x, y] = -1; nearComp[x, y] = -1; }

        var id = 0;
        for (var x = 0; x < N; x++)
        for (var y = 0; y < N; y++)
        {
            if (!land[x, y] || comp[x, y] >= 0) continue;
            var local = new Queue<Vector2Int>();
            local.Enqueue(new Vector2Int(x, y));
            comp[x, y] = id;
            while (local.Count > 0)
            {
                var c = local.Dequeue();
                nearComp[c.x, c.y] = id;
                q.Enqueue(c);
                foreach (var n in new[] { c + Up, c + Down, c + Left, c + Right })
                    if (Get(land, n) && comp[n.x, n.y] < 0) { comp[n.x, n.y] = id; local.Enqueue(n); }
            }
            id++;
        }
        // nước thuộc về cụm đất gần nhất
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            foreach (var n in new[] { c + Up, c + Down, c + Left, c + Right })
                if (In(n.x, n.y) && nearComp[n.x, n.y] < 0) { nearComp[n.x, n.y] = nearComp[c.x, c.y]; q.Enqueue(n); }
        }
    }

    // ---------------- các tầng cao trong từng cụm ----------------

    private static void PlaceZoneElevations()
    {
        foreach (var z in zones.OrderByDescending(z => z.Main).ThenByDescending(z => z.Big))
        {
            var roll = rng.NextDouble();
            var target = z.Big ? MaxLevel : roll < 0.12 ? 0 : roll < 0.45 ? 1 : roll < 0.8 ? 2 : 3;
            if (target == 0)
            {
                // cụm thấp: chỉ có thể có một gò nhỏ
                if (rng.NextDouble() < 0.5) PlaceLevel1In(z, z.Cells.ToList(), R(3, 6), R(2, 4), 1f, 1f);
                continue;
            }

            var plates = PlaceZonePlateaus(z, !z.Big && rng.NextDouble() < 0.4);
            if (plates.Count == 0)
            {
                // dự phòng: khối ngẫu nhiên nhỏ hơn trong cụm
                var zb = Bounds(z.Cells);
                var fallback = PlaceLevel1In(z, z.Cells.ToList(), zb.width - 5, zb.height - 5, 0.35f, 0.6f);
                if (fallback != null) plates.Add(fallback);
            }

            var firstPlate = true;
            foreach (var p1 in plates.OrderByDescending(p => p.Top.Count))
            {
                if (z.Main && !firstPlate)
                {
                    GrowChildren(p1, 2, 3);
                    continue;
                }
                firstPlate = false;
                if (z.Main)
                {
                    // đảo chính: đỉnh 4 tầng to, cộng thêm vài khối tầng 2 nhỏ quanh đó
                    if (!PeakChain(p1)) PeakChain(p1, 9, 8, 5, 4);
                    PlaceChildShrinking(p1, 2, 0.25f, 4, 3);
                    PlaceChildShrinking(p1, 2, 0.2f, 3, 2);
                }
                else if (z.Big)
                {
                    PeakChain(p1);
                    PlaceChildShrinking(p1, 2, 0.25f, 3, 2);
                }
                else if (target >= 2) GrowChildren(p1, 2, target);
            }
        }
    }

    // tầng 1 lấy theo hình của cụm, thu vào 0–3 ô theo noise; có thể cắt hành lang đất thấp chia làm 2 khối
    private static List<Plateau> PlaceZonePlateaus(Zone z, bool corridor)
    {
        var result = new List<Plateau>();
        float o = rng.Next(10000);
        var b = Bounds(z.Cells);
        var horizontal = rng.NextDouble() < 0.5;
        var cut = horizontal ? b.yMin + b.height / 2 + R(-2, 2) : b.xMin + b.width / 2 + R(-2, 2);
        var cutWidth = R(2, 3);

        for (var extra = 0; extra < 4 && result.Count == 0; extra++)
        {
            var t = new HashSet<Vector2Int>();
            foreach (var c in z.Cells)
            {
                var n = Mathf.PerlinNoise(c.x * 0.09f + o, c.y * 0.09f + o);
                var baseMargin = n < 0.45f ? 0 : n < 0.65f ? 2 : 3;
                if (z.Main && baseMargin == 0) baseMargin = 2;   // đảo chính: luôn có vòng đất thấp quanh bờ nối mọi dải nối với bậc thang
                var margin = baseMargin == 0 && extra == 0 ? 0 : Mathf.Max(2, baseMargin + extra);
                if (distSea[c.x, c.y] > margin && distBridge[c.x, c.y] >= 4) t.Add(c);
            }
            if (corridor)
                t.RemoveWhere(c => (horizontal ? c.y : c.x) >= cut && (horizontal ? c.y : c.x) < cut + cutWidth);

            // gom theo khối 2x2 để vách thành đoạn dài, không bậc thang từng ô
            var blocks = new HashSet<Vector2Int>();
            foreach (var c in t)
            {
                var b0 = new Vector2Int(c.x & ~1, c.y & ~1);
                if (!blocks.Add(b0)) continue;
            }
            var quantized = new HashSet<Vector2Int>();
            foreach (var b0 in blocks)
            {
                var cellsIn = new[] { b0, b0 + Right, b0 + Up, b0 + Right + Up };
                if (cellsIn.Count(t.Contains) < 3) continue;
                foreach (var c in cellsIn)
                    if (z.Cells.Contains(c) && distBridge[c.x, c.y] >= 4) quantized.Add(c);
            }
            t = quantized;
            EnforceWalkways(t, c => z.Cells.Contains(c) && distBridge[c.x, c.y] >= 4);

            foreach (var part in Components(t).Where(p => p.Count >= 12).OrderByDescending(p => p.Count))
            {
                // làm mượt nhưng không được lấn ra ngoài vùng cho phép (sát dải nối, mép nước)
                var shape = Clean(new HashSet<Vector2Int>(part));
                shape.IntersectWith(part);
                shape = LargestComponent(shape);
                if (shape.Count < 12) continue;
                var p = TryPlaceLevel1(shape, true, z.Comp);
                if (p != null) result.Add(p);
            }
        }
        return result;
    }

    // dải đất thấp giữa mép cỏ/vách và nước không được rộng đúng 1 ô
    private static bool WaterNarrow(HashSet<Vector2Int> t, Vector2Int c)
    {
        bool L(Vector2Int x) => Get(land, x);
        foreach (var d in new[] { Up, Left, Right })
            if (!t.Contains(c + d) && L(c + d) && !L(c + d * 2)) return true;
        // phía nam: ô ngay dưới là vách, đường đi bắt đầu từ ô thứ 2
        return !t.Contains(c + Down) && L(c + Down) && L(c + Down * 2) && !L(c + Down * 3);
    }

    // khe hẹp giữa hai phần mặt cỏ (1 ô; phía nam 2 ô vì vách chiếm 1)
    private static IEnumerable<Vector2Int> GapCells(HashSet<Vector2Int> t, Vector2Int c)
    {
        foreach (var d in new[] { Up, Left, Right, Down })
            if (!t.Contains(c + d) && t.Contains(c + d * 2)) yield return c + d;
        if (!t.Contains(c + Down) && !t.Contains(c + Down * 2) && t.Contains(c + Down * 3))
        {
            yield return c + Down;
            yield return c + Down * 2;
        }
    }

    // gỡ ô cỏ sát dải đất 1 ô (không lan dây chuyền), rồi lấp các khe hẹp bằng ô được phép
    private static void EnforceWalkways(HashSet<Vector2Int> t, System.Func<Vector2Int, bool> allowed)
    {
        for (var iter = 0; iter < 6; iter++)
        {
            var bad = t.Where(c => WaterNarrow(t, c)).ToList();
            if (bad.Count == 0) break;
            foreach (var c in bad) t.Remove(c);
        }
        for (var iter = 0; iter < 4; iter++)
        {
            var fill = t.SelectMany(c => GapCells(t, c)).Where(allowed).Distinct().ToList();
            if (fill.Count == 0) break;
            foreach (var c in fill) t.Add(c);
        }
    }

    private static bool WalkwaysOk(HashSet<Vector2Int> shape) => !shape.Any(c => WaterNarrow(shape, c));

    private static List<HashSet<Vector2Int>> Components(HashSet<Vector2Int> s)
    {
        var result = new List<HashSet<Vector2Int>>();
        var seen = new HashSet<Vector2Int>();
        foreach (var start in s)
        {
            if (!seen.Add(start)) continue;
            var part = new HashSet<Vector2Int> { start };
            var q = new Queue<Vector2Int>();
            q.Enqueue(start);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var n in new[] { c + Up, c + Down, c + Left, c + Right })
                    if (s.Contains(n) && seen.Add(n)) { part.Add(n); q.Enqueue(n); }
            }
            result.Add(part);
        }
        return result;
    }

    // đi bộ + leo bậc thang từ đảo chính; khối nào không tới được (và tầng con của nó) bị gỡ
    private static int RemoveUnreachable()
    {
        bool Walk(int k, Vector2Int c)
        {
            if (!In(c.x, c.y)) return false;
            var upper = k < MaxLevel && (top[k + 1][c.x, c.y] || cliff[k + 1][c.x, c.y]);
            if (upper) return false;
            return k == 0 ? land[c.x, c.y] : top[k][c.x, c.y] || stairTop[k][c.x, c.y] || stairBot[k][c.x, c.y];
        }

        // xuất phát: ô đất thấp gần tâm đảo chính, trong khối đất liền chính (có thể là dải nối nếu đảo chính phủ kín tầng cao)
        var main = zones.FirstOrDefault(z => z.Main) ?? zones[0];
        var mainComp = main.Comp;
        var candidates = Cells(land).Where(c => comp[c.x, c.y] == mainComp && Walk(0, c)).ToList();
        var onBridge = candidates.Where(c => bridge[c.x, c.y]).ToList();   // dải nối luôn thông với mạng đường đi chính
        var start = (onBridge.Count > 0 ? onBridge : candidates).OrderBy(c => (c - main.Center).sqrMagnitude).FirstOrDefault();
        var seen = new bool[MaxLevel + 1][,];
        for (var k = 0; k <= MaxLevel; k++) seen[k] = new bool[N, N];
        var q = new Queue<(Vector2Int c, int k)>();
        seen[0][start.x, start.y] = true;
        q.Enqueue((start, 0));

        while (q.Count > 0)
        {
            var (c, k) = q.Dequeue();
            var next = new List<(Vector2Int, int)>();
            foreach (var n in new[] { c + Up, c + Down, c + Left, c + Right }) next.Add((n, k));
            if (k < MaxLevel && (stairTop[k + 1][c.x, c.y] || stairBot[k + 1][c.x, c.y])) next.Add((c, k + 1));   // lên
            if (k > 0 && (stairTop[k][c.x, c.y] || stairBot[k][c.x, c.y])) next.Add((c, k - 1));                  // xuống
            foreach (var (n, nk) in next)
            {
                if (!Walk(nk, n) || seen[nk][n.x, n.y]) continue;
                seen[nk][n.x, n.y] = true;
                q.Enqueue((n, nk));
            }
        }

        var removed = 0;
        foreach (var p in plateaus.OrderByDescending(p => p.Level))
        {
            if (p.Top.Any(c => seen[p.Level][c.x, c.y])) continue;
            foreach (var c in p.Top) top[p.Level][c.x, c.y] = false;
            foreach (var c in p.Cliff) cliff[p.Level][c.x, c.y] = false;
            foreach (var st in p.Stairs) { stairTop[p.Level][st.Top.x, st.Top.y] = false; stairBot[p.Level][st.Bottom.x, st.Bottom.y] = false; }
            p.Removed = true;
            removed++;
        }
        return removed;
    }

    // chuỗi đỉnh núi: tầng 2 và 3 đủ rộng để tầng 4 xếp vừa
    private static bool PeakChain(Plateau l1, int l2W = 12, int l2H = 10, int l3W = 7, int l3H = 6)
    {
        var l2 = TryPlaceTerrace(l1, 2) ?? PlaceChildShrinking(l1, 2, 0.75f, l2W, l2H, Shape.Rect);
        if (l2 == null) return false;
        var l3 = TryPlaceTerrace(l2, 3) ?? PlaceChildShrinking(l2, 3, 0.7f, l3W, l3H, Shape.Rect) ?? PlaceChildShrinking(l2, 3, 0.5f, 3, 2);
        return l3 != null && (TryPlaceTerrace(l3, 4) ?? PlaceChildShrinking(l3, 4, 0.55f, 3, 2, Shape.Rect)) != null;
    }

    private static Plateau PlaceChildShrinking(Plateau parent, int level, float startFactor, int minW, int minH, Shape? style = null)
    {
        var b = Bounds(parent.Top);
        for (var f = startFactor; f >= 0.2f; f -= 0.08f)
        {
            var w = Mathf.Max(minW, (int)((b.width - 5) * f));
            var h = Mathf.Max(minH, (int)((b.height - 5) * f));
            var child = TryPlaceChild(parent, level, w, h, style == Shape.Rect ? 160 : 60, style);
            if (child != null) return child;
        }
        return null;
    }

    private static Plateau PlaceLevel1In(Zone z, List<Vector2Int> centers, int w, int h, float fMin, float fMax)
    {
        for (var t = 0; t < 220; t++)
        {
            var f = Rf(fMin, fMax);
            var shape = MakeShape(centers[rng.Next(centers.Count)], Mathf.Max(2, (int)(w * f)), Mathf.Max(2, (int)(h * f)),
                rng.NextDouble() < 0.75 ? Shape.Block : Shape.Round);
            var p = TryPlaceLevel1(shape, rng.NextDouble() < 0.6, z.Comp);
            if (p != null) return p;
        }
        return null;
    }

    // tầng con mọc lệch, rải rác trên tầng cha (không xếp đồng tâm)
    private static void GrowChildren(Plateau parent, int level, int maxLevel)
    {
        if (level > maxLevel) return;
        var b = Bounds(parent.Top);
        int pw = b.width - 5, ph = b.height - 5;
        var count = level == 2 ? R(1, 2) : 1;

        for (var i = 0; i < count; i++)
        {
            var f = count > 1 ? Rf(0.3f, 0.45f) : Rf(0.4f, 0.6f);
            var child = TryPlaceChild(parent, level, Mathf.Max(3, (int)(pw * f)), Mathf.Max(2, (int)(ph * f)), 150);
            if (child != null) GrowChildren(child, level + 1, maxLevel);
        }
    }

    // bảo đảm có đủ tầng cao: dựng chuỗi 2 -> 3 -> 4 trên các khối lớn nhất cho tới khi đủ số lượng
    private static void EnsureAllLevels()
    {
        int Count(int level) => plateaus.Count(p => p.Level == level);

        foreach (var l1 in plateaus.Where(p => p.Level == 1 && p.Children.Count == 0).OrderByDescending(p => p.Top.Count).Take(30).ToList())
        {
            if (Count(4) >= 3) break;
            PeakChain(l1);
        }

        foreach (var l3 in plateaus.Where(p => p.Level == 3).OrderByDescending(p => p.Top.Count).ToList())
        {
            if (Count(4) >= 3) break;
            if (l3.Children.Count == 0) PlaceChildShrinking(l3, 4, 0.55f, 3, 2);
        }
        foreach (var l2 in plateaus.Where(p => p.Level == 2).OrderByDescending(p => p.Top.Count).ToList())
        {
            if (Count(3) >= 6 && Count(4) >= 3) break;
            if (l2.Children.Count > 0) continue;
            var l3 = PlaceChildShrinking(l2, 3, 0.65f, 3, 2);
            if (l3 != null && Count(4) < 3) PlaceChildShrinking(l3, 4, 0.55f, 3, 2);
        }
        foreach (var l1 in plateaus.Where(p => p.Level == 1).OrderByDescending(p => p.Top.Count).ToList())
        {
            if (Count(3) >= 6 && Count(4) >= 3) break;
            var l2 = TryPlaceTerrace(l1, 2) ?? PlaceChildShrinking(l1, 2, 0.7f, 10, 9);
            var l3 = l2 != null ? PlaceChildShrinking(l2, 3, 0.65f, 3, 2) : null;
            if (l3 != null && Count(4) < 3) PlaceChildShrinking(l3, 4, 0.55f, 3, 2);
        }
    }

    private static Plateau TryPlaceLevel1(HashSet<Vector2Int> shape, bool coastal, int compId)
    {
        if (shape.Count < 4) return null;
        var foot = Footprint(shape, out var cl);

        foreach (var c in foot)
        {
            if (!In(c.x, c.y) || Edge(c) < 6) return null;
            if (land[c.x, c.y])
            {
                if (comp[c.x, c.y] != compId || distBridge[c.x, c.y] < 3) return null;
                if (!coastal && distSea[c.x, c.y] < 2) return null;
            }
            else if (!coastal || distLand[c.x, c.y] > 2 || nearComp[c.x, c.y] != compId || distBridge[c.x, c.y] < 3) return null;
        }
        if (coastal)
        {
            var overWater = foot.Count(c => !land[c.x, c.y]);
            if (shape.Count(c => land[c.x, c.y]) < shape.Count * 0.5f) return null;
        }
        if (foot.Any(c => NearReserved(1, c, 3))) return null;
        if (!WalkwaysOk(shape)) return null;

        bool Strict(Vector2Int c) => In(c.x, c.y) && land[c.x, c.y] && comp[c.x, c.y] == compId && distSea[c.x, c.y] >= 1 && distBridge[c.x, c.y] >= 2;
        var stairs = PickStairs(1, shape, cl, Strict);
        if (stairs.Count == 0) return null;

        // không được chặn đường đi trong cụm (tới bậc thang khác và đầu dải đất nối cụm)
        var mustReach = stairs.Select(s => s.Landing)
            .Concat(plateaus.Where(p => p.Level == 1).SelectMany(p => p.Stairs).Select(s => s.Landing))
            .Concat(bridgeEnds)
            .Where(c => comp[c.x, c.y] == compId).ToList();
        if (!KeepsConnected(land, 0, foot, mustReach, 0.6f, stairs)) return null;

        return Commit(1, -1, shape, cl, stairs);
    }

    // nền cho tầng con: mặt cỏ tầng cha thu vào 2 ô (lối đi >= 2 ô), tránh xa cầu thang của tầng cha
    private static bool[,] ChildSupport(Plateau parent, int margin = 2)
    {
        var support = Erode(parent.Mask, margin);
        var zone = parent.Top.Count < 400 ? 1 : 3;
        foreach (var s in parent.Stairs)
            for (var dx = -zone; dx <= zone; dx++)
            for (var dy = -zone; dy <= zone; dy++)
            {
                var c = s.Inner + new Vector2Int(dx, dy);
                if (In(c.x, c.y)) support[c.x, c.y] = false;
            }
        return support;
    }

    private static Plateau TryCommitChild(Plateau parent, int level, HashSet<Vector2Int> shape, bool[,] support, bool[,] stairSupport)
    {
        bool Strict(Vector2Int c) => In(c.x, c.y) && support[c.x, c.y];
        bool StairOk(Vector2Int c) => In(c.x, c.y) && stairSupport[c.x, c.y];
        var foot = Footprint(shape, out var cl);
        if (foot.Any(c => !Strict(c) || NearReserved(level, c, 2))) return null;

        var stairs = PickStairs(level, shape, cl, StairOk);
        if (stairs.Count == 0) return null;

        var mustReach = parent.Stairs.Select(s => s.Inner)
            .Concat(parent.Children.SelectMany(i => plateaus[i].Stairs).Select(s => s.Landing))
            .Concat(stairs.Select(s => s.Landing)).ToList();
        if (!KeepsConnected(parent.Mask, level - 1, foot, mustReach, 0.65f, stairs)) return null;

        var child = Commit(level, parent.Id, shape, cl, stairs);
        parent.Children.Add(child.Id);
        return child;
    }

    // tầng con cắt từ mặt cỏ tầng cha: thu vào 2–7 ô tùy chỗ theo noise (lệch, không đồng tâm), gom khối 2x2
    private static Plateau TryPlaceTerrace(Plateau parent, int level)
    {
        var support = ChildSupport(parent);
        var stairSupport = ChildSupport(parent, 1);
        var b = Bounds(parent.Top);
        int x0 = b.xMin, y0 = b.yMin, w = b.width, h = b.height;
        var dist = new int[w, h];
        var q = new Queue<Vector2Int>();
        foreach (var c in parent.Top)
        {
            var edge = new[] { Up, Down, Left, Right }.Any(d => !parent.Top.Contains(c + d));
            dist[c.x - x0, c.y - y0] = edge ? 1 : int.MaxValue;
            if (edge) q.Enqueue(c);
        }
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            foreach (var n in new[] { c + Up, c + Down, c + Left, c + Right })
                if (parent.Top.Contains(n) && dist[n.x - x0, n.y - y0] > dist[c.x - x0, c.y - y0] + 1)
                {
                    dist[n.x - x0, n.y - y0] = dist[c.x - x0, c.y - y0] + 1;
                    q.Enqueue(n);
                }
        }

        // tầng cha càng lớn thì thu vào càng nhiều; tầng cha nhỏ chỉ thu vừa đủ lề
        var range = parent.Top.Count < 250 ? 1.2f : parent.Top.Count < 900 ? 2f : 4.5f;
        for (var attempt = 0; attempt < 6; attempt++)
        {
            float o = rng.Next(10000);
            var t = new HashSet<Vector2Int>();
            foreach (var c in parent.Top)
            {
                var m = 3 + (int)(Mathf.PerlinNoise(c.x * 0.12f + o, c.y * 0.12f + o) * range) + (attempt >= 4 ? 1 : 0);
                // ô và ô vách ngay dưới phải nằm trong vùng cho phép (tránh vùng quanh bậc thang tầng cha)
                // phía dưới cần chỗ cho vách + ô đáp bậc thang
                var below = c + Down * 2;
                var belowDist = parent.Top.Contains(below) ? dist[below.x - x0, below.y - y0] : 0;
                if (dist[c.x - x0, c.y - y0] > m && belowDist >= 3 && support[c.x, c.y] && Get(support, c + Down)) t.Add(c);
            }
            var quantized = new HashSet<Vector2Int>();
            foreach (var c in t)
            {
                var b0 = new Vector2Int(c.x & ~1, c.y & ~1);
                var block = new[] { b0, b0 + Right, b0 + Up, b0 + Right + Up };
                if (block.Count(t.Contains) >= 3)
                    foreach (var bc in block)
                        if (parent.Top.Contains(bc)) quantized.Add(bc);
            }
            var shape = LargestComponent(quantized);
            if (shape.Count < 9) continue;
            var child = TryCommitChild(parent, level, shape, support, stairSupport);
            if (child != null) return child;
        }
        return null;
    }

    private static Plateau TryPlaceChild(Plateau parent, int level, int w, int h, int attempts, Shape? style = null)
    {
        var support = ChildSupport(parent);
        var stairSupport = ChildSupport(parent, 1);
        var cells = parent.Top.Where(c => support[c.x, c.y]).ToList();
        if (cells.Count == 0) return null;

        for (var t = 0; t < attempts; t++)
        {
            var center = cells[rng.Next(cells.Count)];
            var shape = MakeShape(center, w + R(-2, 2), h + R(-1, 1), style ?? (level == MaxLevel ? Shape.Block : RandomShape()));
            if (shape.Count < 4) continue;

            var child = TryCommitChild(parent, level, shape, support, stairSupport);
            if (child != null) return child;
        }
        return null;
    }

    private static List<Stair> PickStairs(int level, HashSet<Vector2Int> shape, HashSet<Vector2Int> cl, System.Func<Vector2Int, bool> strict)
    {
        var candidates = new List<Stair>();
        foreach (var t in shape)
        {
            if (!cl.Contains(t + Down)) continue;   // chỉ đặt ở hàng cỏ cuối, cạnh vách (Ví dụ 2 của tác giả)
            foreach (var west in new[] { true, false })
            {
                var away = west ? Left : Right;
                var s1 = t + away;
                if (shape.Contains(s1) || shape.Contains(s1 + Up)) continue;
                var s2 = s1 + Down;
                // s1 + Up: phía trên đỉnh dốc phải là đất trống, không thì dốc đâm thẳng vào vách
                var check = new[] { s1, s2, s1 + away, s2 + away, s2 + Down, s2 + Down + away, s1 + Up };
                if (check.All(c => strict(c) && !shape.Contains(c) && !cl.Contains(c) && !NearReserved(level, c, 1)))
                    candidates.Add(new Stair { Top = s1, Bottom = s2, Inner = t, West = west });
            }
        }
        if (candidates.Count == 0) return candidates;

        candidates = candidates.OrderBy(_ => rng.Next()).ToList();
        var result = new List<Stair> { candidates[0] };
        if (shape.Count > 140)
        {
            var second = candidates.FirstOrDefault(c => c.West != result[0].West && (c.Top - result[0].Top).magnitude > 8)
                         ?? candidates.FirstOrDefault(c => (c.Top - result[0].Top).magnitude > 14);
            if (second != null) result.Add(second);
        }
        var want = shape.Count > 900 ? 4 : shape.Count > 600 ? 3 : result.Count;
        while (result.Count < want)
        {
            var more = candidates.FirstOrDefault(c => result.All(r => (c.Top - r.Top).magnitude > 14));
            if (more == null) break;
            result.Add(more);
        }
        return result;
    }

    private static Plateau Commit(int level, int parent, HashSet<Vector2Int> shape, HashSet<Vector2Int> cl, List<Stair> stairs)
    {
        var p = new Plateau { Id = plateaus.Count, Level = level, Parent = parent, Top = shape, Cliff = cl, Mask = new bool[N, N] };
        p.Stairs.AddRange(stairs);
        plateaus.Add(p);

        var first = shape.First();
        p.Biome = zones.Count > 0 && zoneOf[first.x, first.y] >= 0 ? zones[zoneOf[first.x, first.y]].Biome : 0;
        foreach (var c in shape) { top[level][c.x, c.y] = true; p.Mask[c.x, c.y] = true; reserved[level][c.x, c.y] = true; owner[level][c.x, c.y] = p.Id; }
        foreach (var c in cl) { cliff[level][c.x, c.y] = true; reserved[level][c.x, c.y] = true; owner[level][c.x, c.y] = p.Id; }
        foreach (var s in stairs)
        {
            stairTop[level][s.Top.x, s.Top.y] = true;
            owner[level][s.Top.x, s.Top.y] = p.Id;
            owner[level][s.Bottom.x, s.Bottom.y] = p.Id;
            stairBot[level][s.Bottom.x, s.Bottom.y] = true;
            var away = s.West ? Left : Right;
            foreach (var c in new[] { s.Top, s.Bottom, s.Top + away, s.Bottom + away, s.Landing, s.Landing + away })
                reserved[level][c.x, c.y] = true;
        }
        return p;
    }

    // ---------------- hình dạng ----------------

    // dựng hình trên lưới thô rồi phóng to, để mép có các đoạn thẳng dài (vách liền, không lởm chởm từng ô)
    private static HashSet<Vector2Int> MakeShape(Vector2Int c, int w, int h, Shape style)
    {
        var minSide = Mathf.Min(w, h);
        var k = style == Shape.Ridge ? 1 : minSide >= 14 ? 3 : minSide >= 7 ? 2 : 1;
        if (k == 1) return MakeShapeRaw(c, w, h, style);

        var coarse = MakeShapeRaw(Vector2Int.zero, Mathf.Max(2, Mathf.RoundToInt(w / (float)k)), Mathf.Max(2, Mathf.RoundToInt(h / (float)k)), style);
        var s = new HashSet<Vector2Int>();
        foreach (var p in coarse)
            for (var dx = 0; dx < k; dx++)
            for (var dy = 0; dy < k; dy++)
                s.Add(new Vector2Int(c.x + p.x * k + dx, c.y + p.y * k + dy));
        return Clean(s);
    }

    private static HashSet<Vector2Int> MakeShapeRaw(Vector2Int c, int w, int h, Shape style)
    {
        w = Mathf.Max(2, w); h = Mathf.Max(2, h);
        var s = new HashSet<Vector2Int>();
        int left = c.x - w / 2, bottom = c.y - h / 2, right = left + w - 1, topY = bottom + h - 1;

        switch (style)
        {
            case Shape.Block:
            {
                AddRect(s, left, bottom, w, h, true);
                var extras = R(1, 3);
                for (var i = 0; i < extras; i++)
                {
                    int ew = Mathf.Max(2, (int)(w * Rf(0.3f, 0.75f))), eh = Mathf.Max(2, (int)(h * Rf(0.3f, 0.75f)));
                    switch (rng.Next(4))
                    {
                        case 0: AddRect(s, left + R(-ew / 3, w - ew + ew / 3), topY - 1, ew, eh, true); break;
                        case 1: AddRect(s, left + R(-ew / 3, w - ew + ew / 3), bottom - eh + 1, ew, eh, true); break;
                        case 2: AddRect(s, left - ew + 1, bottom + R(-eh / 3, h - eh + eh / 3), ew, eh, true); break;
                        default: AddRect(s, right - 1, bottom + R(-eh / 3, h - eh + eh / 3), ew, eh, true); break;
                    }
                }
                var notches = w > 6 && h > 5 ? R(0, 2) : 0;
                for (var i = 0; i < notches; i++)
                {
                    int nw = Mathf.Max(1, (int)(w * Rf(0.15f, 0.3f))), nh = Mathf.Max(1, (int)(h * Rf(0.15f, 0.3f)));
                    var nx = rng.Next(2) == 0 ? left : right - nw + 1;
                    var ny = rng.Next(2) == 0 ? bottom : topY - nh + 1;
                    AddRect(s, nx, ny, nw, nh, false);
                }
                if (Mathf.Min(w, h) >= 8) s = Roughen(s, Mathf.Min(4f, Mathf.Min(w, h) / 5f));
                break;
            }
            case Shape.Round:
            {
                float rx = w / 2f, ry = h / 2f, o = rng.Next(10000);
                for (var dx = -w; dx <= w; dx++)
                for (var dy = -h; dy <= h; dy++)
                {
                    var e = (dx / rx) * (dx / rx) + (dy / ry) * (dy / ry);
                    var n = Mathf.PerlinNoise((c.x + dx) * 0.12f + o, (c.y + dy) * 0.12f + o);
                    if (e < 0.7f + n * 0.55f) s.Add(new Vector2Int(c.x + dx, c.y + dy));
                }
                break;
            }
            case Shape.Rect:
            {
                AddRect(s, left, bottom, w, h, true);
                if (Mathf.Min(w, h) >= 8) s = Roughen(s, 1.5f);
                break;
            }
            case Shape.Ridge:
            {
                AddRect(s, left, bottom, w, h, true);
                if (rng.NextDouble() < 0.5)
                {
                    var horizontal = w > h;
                    var len = (int)((horizontal ? w : h) * Rf(0.3f, 0.6f));
                    var thick = horizontal ? h : w;
                    if (horizontal) AddRect(s, rng.Next(2) == 0 ? left : right - thick + 1, rng.Next(2) == 0 ? topY : bottom - len + 1, thick, len, true);
                    else AddRect(s, rng.Next(2) == 0 ? right : left - len + 1, rng.Next(2) == 0 ? topY - thick + 1 : bottom, len, thick, true);
                }
                break;
            }
        }
        return Clean(s);
    }

    // làm mép khối gồ ghề tự nhiên: dịch đường biên vào/ra theo noise, tối đa `amp` ô
    private static HashSet<Vector2Int> Roughen(HashSet<Vector2Int> s, float amp)
    {
        var pad = Mathf.CeilToInt(amp) + 1;
        var b = Bounds(s);
        int x0 = b.xMin - pad, y0 = b.yMin - pad, w = b.width + pad * 2, h = b.height + pad * 2;
        var dist = new int[w, h];
        var q = new Queue<Vector2Int>();
        for (var x = 0; x < w; x++)
        for (var y = 0; y < h; y++)
        {
            var inside = s.Contains(new Vector2Int(x0 + x, y0 + y));
            var boundary = false;
            foreach (var d in new[] { Up, Down, Left, Right })
                if (s.Contains(new Vector2Int(x0 + x + d.x, y0 + y + d.y)) != inside) boundary = true;
            dist[x, y] = boundary ? 1 : int.MaxValue;
            if (boundary) q.Enqueue(new Vector2Int(x, y));
        }
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            foreach (var d in new[] { Up, Down, Left, Right })
            {
                int nx = c.x + d.x, ny = c.y + d.y;
                if (nx < 0 || ny < 0 || nx >= w || ny >= h || dist[nx, ny] <= dist[c.x, c.y] + 1) continue;
                dist[nx, ny] = dist[c.x, c.y] + 1;
                q.Enqueue(new Vector2Int(nx, ny));
            }
        }

        float o = rng.Next(10000);
        var result = new HashSet<Vector2Int>();
        for (var x = 0; x < w; x++)
        for (var y = 0; y < h; y++)
        {
            var c = new Vector2Int(x0 + x, y0 + y);
            var signed = s.Contains(c) ? dist[x, y] : 1 - dist[x, y];
            var n = (Mathf.PerlinNoise(c.x * 0.11f + o, c.y * 0.11f + o) - 0.5f) * 2f * amp;
            if (signed + n > 0.5f) result.Add(c);
        }
        return result;
    }

    private static HashSet<Vector2Int> Clean(HashSet<Vector2Int> s)
    {
        for (var iter = 0; iter < 6; iter++)
        {
            var changed = false;
            var b = Bounds(s);
            // lấp khe hở 1-2 ô (để vách không kẹp giữa hai phần mặt cỏ)
            for (var x = b.xMin; x < b.xMax; x++)
            for (var y = b.yMin; y < b.yMax; y++)
            {
                var c = new Vector2Int(x, y);
                if (s.Contains(c)) continue;
                var vertical = s.Contains(c + Down) && (s.Contains(c + Up) || s.Contains(c + Up * 2));
                var horizontal = s.Contains(c + Left) && s.Contains(c + Right);
                if (vertical || horizontal) { s.Add(c); changed = true; }
            }
            // bỏ mấu nhô rộng 1 ô
            var spurs = s.Where(c => OrthCount(s, c) <= 1).ToList();
            foreach (var c in spurs) { s.Remove(c); changed = true; }
            if (!changed) break;
        }
        return LargestComponent(s);
    }

    // ---------------- dựng scene ----------------

    private static string BuildScene(int seed)
    {
        EnsureSortingLayers();
        var scene = SceneManager.GetActiveScene();

        var old = GameObject.Find(RootName);
        if (old) Undo.DestroyObjectImmediate(old);

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Generate Tiny Swords Map");
        root.AddComponent<Grid>();

        var water = new GameObject("Water_BG");
        water.transform.SetParent(root.transform, false);
        water.transform.localScale = new Vector3(N + 120, N + 120, 1);
        var sr = water.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(WaterSprite);
        sr.sortingLayerName = "Background";

        var maxLevel = !Alive.Any() ? 0 : Alive.Max(p => p.Level);

        // bọt sóng quanh mọi chỗ đất (kể cả chân tầng 1 sát biển) chạm nước
        var landish = new bool[N, N];
        for (var x = 0; x < N; x++)
        for (var y = 0; y < N; y++)
            landish[x, y] = land[x, y] || top[1][x, y] || cliff[1][x, y];
        var foamTile = Load($"{TileDir}/Water Tile animated.asset");
        var foam = NewTilemap(root, "Water_Foam", "Background", 1);
        Paint(foam, Cells(landish).Where(c => Neighbors8(c).Any(n => !Get(landish, n))), _ => foamTile);

        var l0 = NewTilemap(root, "L0_Ground", "Level0", -10);
        Paint(l0, Cells(land), c => GroundTile(0, c, FlatIndex[MaskToPiece[Mask(land, c, null)]]));

        var shadowTile = Load($"{TileDir}/Shadow.asset");
        for (var k = 1; k <= maxLevel; k++)
        {
            var lower = k == 1 ? "Level0" : $"Level{k - 1}";
            var shadow = NewTilemap(root, $"L{k}_Shadow", lower, -6);
            var cliffMap = NewTilemap(root, $"L{k}_Cliff", lower, -5);
            var ground = NewTilemap(root, $"L{k}_Ground", $"Level{k}", -10);

            var level = k;
            Paint(shadow, Cells(top[k]).Select(c => c + Down).Distinct(), _ => shadowTile);
            Paint(ground, Cells(top[k]), c => GroundTile(level, c, ElevIndex[MaskToPiece[Mask(top[level], c, stairTop[level])]]));
            Paint(cliffMap, Cells(cliff[k]), c => GroundTile(level, c, CliffIndex(level, c)));

            var stairs = Alive.Where(p => p.Level == k).SelectMany(p => p.Stairs).ToList();
            Paint(cliffMap, stairs.Select(s => s.Top), c => GroundTile(level, c, stairs.First(s => s.Top == c).West ? StairWestTop : StairEastTop));
            Paint(cliffMap, stairs.Select(s => s.Bottom), c => GroundTile(level, c, stairs.First(s => s.Bottom == c).West ? StairWestBottom : StairEastBottom));
        }

        // va chạm theo tầng
        var collisionTile = Load($"{TileDir}/Water Background color.asset");
        var collisionRoot = new GameObject("Collision");
        collisionRoot.transform.SetParent(root.transform, false);
        var levels = new GameObject[maxLevel + 1];
        for (var k = 0; k <= maxLevel; k++)
        {
            var walk = k == 0 ? land : top[k];
            var block = new bool[N, N];
            for (var x = 0; x < N; x++)
            for (var y = 0; y < N; y++)
            {
                var c = new Vector2Int(x, y);
                var ring = !walk[x, y] && Neighbors8(c).Any(n => Get(walk, n));
                if (k > 0 && (stairTop[k][x, y] || stairBot[k][x, y])) ring = false;
                var upper = k < MaxLevel && (top[k + 1][x, y] || cliff[k + 1][x, y]);
                block[x, y] = ring || upper;
            }

            var map = NewTilemap(collisionRoot, $"Collision_L{k}", "Default", 100);
            map.color = new Color(1f, 0.2f, 0.2f, 0.4f);
            map.GetComponent<TilemapRenderer>().enabled = false;
            Paint(map, Cells(block), _ => collisionTile);

            var body = map.gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            var composite = map.gameObject.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            var tc = map.gameObject.AddComponent<TilemapCollider2D>();
            tc.compositeOperation = Collider2D.CompositeOperation.Merge;

            levels[k] = map.gameObject;
            map.gameObject.SetActive(k == 0);
        }

        var manager = root.AddComponent<ElevationManager>();
        manager.Configure(levels);

        var triggers = new GameObject("ElevationTriggers");
        triggers.transform.SetParent(root.transform, false);
        foreach (var p in Alive)
        foreach (var s in p.Stairs)
        {
            var go = new GameObject($"Stair_L{p.Level}_{p.Id}");
            go.transform.SetParent(triggers.transform, false);
            go.transform.position = World(s.Top);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = ElevationTrigger.StairSize;
            box.offset = ElevationTrigger.StairOffset;
            go.AddComponent<ElevationTrigger>().Configure(p.Level, s.West ? 1 : -1, manager);
        }

        TinySwordsMapFixer.BuildStairShapes(root);   // collider bám theo hình dốc (không đứng trên đá vách)

        var playerNote = PreparePlayer();
        EditorSceneManager.MarkSceneDirty(scene);

        var perLevel = string.Join(", ", Enumerable.Range(1, MaxLevel).Select(k => $"L{k}: {Alive.Count(p => p.Level == k)}"));
        return $"[TinySwordsMap] seed={seed}, scene={scene.name}, land={Cells(land).Count()} ô, plateaus {perLevel}, " +
               $"stairs={Alive.Sum(p => p.Stairs.Count)}, zones={zones.Count}, removedUnreachable={removedPlateaus}, landmasses={comp.Cast<int>().Where(v => v >= 0).GroupBy(v => v).Count(g => g.Count() > 20)}, islets={comp.Cast<int>().Where(v => v >= 0).GroupBy(v => v).Count(g => g.Count() <= 20)}, flatZones={zones.Count(z => !z.Cells.Any(c => top[1][c.x, c.y]))}. {playerNote}";
    }

    private static string PreparePlayer()
    {
        var player = Object.FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        if (!player) return "Không thấy Player trong scene.";

        var group = player.GetComponent<SortingGroup>();
        if (!group) group = Undo.AddComponent<SortingGroup>(player.gameObject);
        group.sortingLayerName = "Default";

        var cell = new Vector2Int(Mathf.FloorToInt(player.transform.position.x) + N / 2, Mathf.FloorToInt(player.transform.position.y) + N / 2);
        if (Walkable0(cell) && zoneOf[cell.x, cell.y] == 0) return "Player giữ nguyên vị trí (đảo chính).";

        var start = Alive.Where(p => p.Level == 1).SelectMany(p => p.Stairs).Select(s => s.Landing + Down)
            .OrderBy(c => (c - new Vector2Int(N / 2, N / 2)).sqrMagnitude).FirstOrDefault(Walkable0);
        if (start == default) start = Cells(land).Where(Walkable0).OrderBy(c => (c - new Vector2Int(N / 2, N / 2)).sqrMagnitude).First();

        Undo.RecordObject(player.transform, "Move Player");
        var pos = World(start);
        player.transform.position = new Vector3(pos.x, pos.y, player.transform.position.z);
        return $"Đã đưa Player tới ô đất {pos} (đảo chính).";
    }

    private static bool Walkable0(Vector2Int c) =>
        In(c.x, c.y) && land[c.x, c.y] && distSea[c.x, c.y] >= 2 && !top[1][c.x, c.y] && !cliff[1][c.x, c.y];

    private static int CliffIndex(int level, Vector2Int c)
    {
        bool Has(Vector2Int n) => Get(cliff[level], n) || Get(stairBot[level], n);
        var l = Has(c + Left);
        var r = Has(c + Right);
        var piece = l && r ? 18 : r ? 17 : l ? 19 : 20;
        var overWater = level == 1 && !land[c.x, c.y];
        return ElevIndex[overWater ? piece + 4 : piece];
    }

    private static TileBase GroundTile(int level, Vector2Int c, int index)
    {
        var biome = level == 0
            ? (zoneOf[c.x, c.y] >= 0 ? zones[zoneOf[c.x, c.y]].Biome : 0)
            : plateaus[owner[level][c.x, c.y]].Biome;
        return Load($"{TileDir}/Sliced Tiles/Tilemap_color{Palettes[biome][level]}_{index}.asset");
    }

    private static readonly Dictionary<string, TileBase> TileCache = new();

    private static TileBase Load(string path)
    {
        if (TileCache.TryGetValue(path, out var t) && t) return t;
        t = AssetDatabase.LoadAssetAtPath<TileBase>(path);
        if (!t) Debug.LogError($"[TinySwordsMap] Không tìm thấy tile {path}");
        TileCache[path] = t;
        return t;
    }

    private static Tilemap NewTilemap(GameObject parent, string name, string layer, int order)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(parent.transform, false);
        var r = go.GetComponent<TilemapRenderer>();
        r.sortingLayerName = layer;
        r.sortingOrder = order;
        return go.GetComponent<Tilemap>();
    }

    private static void Paint(Tilemap map, IEnumerable<Vector2Int> cells, System.Func<Vector2Int, TileBase> tile)
    {
        var list = cells.ToList();
        var pos = list.Select(c => new Vector3Int(c.x - N / 2, c.y - N / 2, 0)).ToArray();
        var tiles = list.Select(tile).ToArray();
        map.SetTiles(pos, tiles);
    }

    private static Vector3 World(Vector2Int c) => new(c.x - N / 2 + 0.5f, c.y - N / 2 + 0.5f, 0);

    internal static void EnsureSortingLayers()
    {
        var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var prop = so.FindProperty("m_SortingLayers");
        var existing = new List<(string name, uint id, bool locked)>();
        for (var i = 0; i < prop.arraySize; i++)
        {
            var e = prop.GetArrayElementAtIndex(i);
            existing.Add((e.FindPropertyRelative("name").stringValue, e.FindPropertyRelative("uniqueID").uintValue, e.FindPropertyRelative("locked").boolValue));
        }

        var ordered = new List<(string name, uint id, bool locked)>();
        foreach (var name in SortingOrder)
        {
            var found = existing.FirstOrDefault(e => e.name == name);
            ordered.Add(found.name != null ? found : (name, (uint)System.Guid.NewGuid().GetHashCode() | 1u, false));
        }
        ordered.AddRange(existing.Where(e => !SortingOrder.Contains(e.name)));

        prop.arraySize = ordered.Count;
        for (var i = 0; i < ordered.Count; i++)
        {
            var e = prop.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("name").stringValue = ordered[i].name;
            e.FindPropertyRelative("uniqueID").uintValue = ordered[i].id;
            e.FindPropertyRelative("locked").boolValue = ordered[i].locked;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // chụp một vùng map bằng camera orthographic tạm, lưu PNG vào Docs/
    public static string Capture(float x, float y, float halfHeight, int width, int height, string file)
    {
        var go = new GameObject("~CaptureCam") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = halfHeight;
        cam.transform.position = new Vector3(x, y, -50);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        var rt = new RenderTexture(width, height, 24);
        cam.targetTexture = rt;
        SortingGroup.UpdateAllSortingGroups();   // prop vừa đổi Sorting Layer cần cập nhật trước khi render
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;

        var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs", file));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(go);
        return path;
    }

    private static void SavePreview()
    {
        const int s = 2;
        var tex = new Texture2D(N * s, N * s, TextureFormat.RGB24, false);
        var levelColors = new[]
        {
            new Color32(126, 186, 84, 255), new Color32(86, 150, 70, 255), new Color32(168, 176, 64, 255),
            new Color32(206, 150, 70, 255), new Color32(214, 96, 84, 255),
        };
        var px = new Color32[N * s * N * s];
        for (var x = 0; x < N; x++)
        for (var y = 0; y < N; y++)
        {
            Color32 col = new(64, 150, 160, 255);
            if (land[x, y]) col = levelColors[0];
            for (var k = 1; k <= MaxLevel; k++)
            {
                if (cliff[k][x, y]) col = new Color32(88, 92, 104, 255);
                if (top[k][x, y]) col = levelColors[k];
                if (stairTop[k][x, y] || stairBot[k][x, y]) col = new Color32(240, 240, 240, 255);
            }
            for (var i = 0; i < s; i++)
            for (var j = 0; j < s; j++)
                px[(y * s + j) * N * s + x * s + i] = col;
        }
        tex.SetPixels32(px);
        tex.Apply();
        var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/MapPreview.png"));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // ---------------- tiện ích lưới ----------------

    private static bool[][,] NewLevels()
    {
        var a = new bool[MaxLevel + 2][,];
        for (var i = 0; i < a.Length; i++) a[i] = new bool[N, N];
        return a;
    }

    private static bool In(int x, int y) => x >= 0 && y >= 0 && x < N && y < N;
    private static bool Get(bool[,] m, Vector2Int c) => In(c.x, c.y) && m[c.x, c.y];
    private static int Edge(Vector2Int c) => Mathf.Min(Mathf.Min(c.x, c.y), Mathf.Min(N - 1 - c.x, N - 1 - c.y));
    private static int R(int a, int b) => a > b ? a : rng.Next(a, b + 1);
    private static float Rf(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    private static Shape RandomShape() => rng.NextDouble() < 0.6 ? Shape.Block : Shape.Round;

    private static int Mask(bool[,] m, Vector2Int c, bool[,] sideConnect)
    {
        bool Side(Vector2Int n) => Get(m, n) || (sideConnect != null && Get(sideConnect, n));
        var mask = 0;
        if (Get(m, c + Up)) mask |= 1;
        if (Side(c + Right)) mask |= 2;
        if (Get(m, c + Down)) mask |= 4;
        if (Side(c + Left)) mask |= 8;
        return mask;
    }

    private static IEnumerable<Vector2Int> Cells(bool[,] m)
    {
        for (var x = 0; x < N; x++)
        for (var y = 0; y < N; y++)
            if (m[x, y]) yield return new Vector2Int(x, y);
    }

    private static IEnumerable<Vector2Int> Neighbors8(Vector2Int c)
    {
        for (var dx = -1; dx <= 1; dx++)
        for (var dy = -1; dy <= 1; dy++)
            if (dx != 0 || dy != 0) yield return new Vector2Int(c.x + dx, c.y + dy);
    }

    private static int OrthCount(HashSet<Vector2Int> s, Vector2Int c) =>
        (s.Contains(c + Up) ? 1 : 0) + (s.Contains(c + Down) ? 1 : 0) + (s.Contains(c + Left) ? 1 : 0) + (s.Contains(c + Right) ? 1 : 0);

    private static void AddRect(HashSet<Vector2Int> s, int x0, int y0, int w, int h, bool add)
    {
        for (var x = x0; x < x0 + w; x++)
        for (var y = y0; y < y0 + h; y++)
        {
            var c = new Vector2Int(x, y);
            if (add) s.Add(c); else s.Remove(c);
        }
    }

    private static RectInt Bounds(HashSet<Vector2Int> s)
    {
        if (s.Count == 0) return new RectInt();
        int x0 = s.Min(c => c.x), x1 = s.Max(c => c.x), y0 = s.Min(c => c.y), y1 = s.Max(c => c.y);
        return new RectInt(x0 - 2, y0 - 2, x1 - x0 + 5, y1 - y0 + 5);
    }

    private static HashSet<Vector2Int> Footprint(HashSet<Vector2Int> shape, out HashSet<Vector2Int> cl)
    {
        cl = new HashSet<Vector2Int>(shape.Select(c => c + Down).Where(c => !shape.Contains(c)));
        var foot = new HashSet<Vector2Int>(shape);
        foot.UnionWith(cl);
        return foot;
    }

    private static bool NearReserved(int level, Vector2Int c, int r)
    {
        for (var dx = -r; dx <= r; dx++)
        for (var dy = -r; dy <= r; dy++)
            if (Get(reserved[level], new Vector2Int(c.x + dx, c.y + dy))) return true;
        return false;
    }

    private static HashSet<Vector2Int> LargestComponent(HashSet<Vector2Int> s)
    {
        var best = new HashSet<Vector2Int>();
        var seen = new HashSet<Vector2Int>();
        foreach (var start in s)
        {
            if (!seen.Add(start)) continue;
            var comp = new HashSet<Vector2Int> { start };
            var q = new Queue<Vector2Int>();
            q.Enqueue(start);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var n in new[] { c + Up, c + Down, c + Left, c + Right })
                    if (s.Contains(n) && seen.Add(n)) { comp.Add(n); q.Enqueue(n); }
            }
            if (comp.Count > best.Count) best = comp;
        }
        return best;
    }

    // mặt đất tầng `level` trừ chân các tầng trên vẫn phải liền mạch
    private static bool KeepsConnected(bool[,] baseMask, int level, HashSet<Vector2Int> newFoot, List<Vector2Int> mustReach, float minFraction,
        List<Stair> newStairs = null)
    {
        if (mustReach.Count == 0) return true;
        bool Walk(Vector2Int c) =>
            Get(baseMask, c) && !newFoot.Contains(c) && !Get(top[level + 1], c) && !Get(cliff[level + 1], c)
            && (level > 0 || distSea[c.x, c.y] >= 1);

        var start = mustReach[0];
        if (!Walk(start)) return false;

        // cổng: mọi ô bậc thang của một khối tầng trên dẫn tới nhau (leo lên, đi qua mặt cỏ, xuống bậc khác)
        var portals = plateaus.Where(p => p.Level == level + 1 && !p.Removed)
            .Select(p => p.Stairs.SelectMany(st => new[] { st.Top, st.Bottom }).ToList()).ToList();
        if (newStairs != null) portals.Add(newStairs.SelectMany(st => new[] { st.Top, st.Bottom }).ToList());
        var portalOf = new Dictionary<Vector2Int, int>();
        for (var i = 0; i < portals.Count; i++)
            foreach (var c in portals[i]) portalOf[c] = i;
        var usedPortal = new bool[portals.Count];

        var seen = new bool[N, N];
        var q = new Queue<Vector2Int>();
        q.Enqueue(start);
        seen[start.x, start.y] = true;
        var reached = 0;
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            reached++;
            var next = new List<Vector2Int> { c + Up, c + Down, c + Left, c + Right };
            if (portalOf.TryGetValue(c, out var g) && !usedPortal[g]) { usedPortal[g] = true; next.AddRange(portals[g]); }
            foreach (var n in next)
                if (In(n.x, n.y) && !seen[n.x, n.y] && Walk(n)) { seen[n.x, n.y] = true; q.Enqueue(n); }
        }
        if (mustReach.Any(c => !In(c.x, c.y) || !seen[c.x, c.y])) return false;

        // so với cả vùng (tầng 0: chỉ trong cụm đất chứa điểm bắt đầu)
        var total = 0;
        var startComp = comp[start.x, start.y];
        for (var x = 0; x < N; x++)
        for (var y = 0; y < N; y++)
            if (Walk(new Vector2Int(x, y)) && (level > 0 || comp[x, y] == startComp)) total++;
        return reached >= total * minFraction;
    }

    private static bool[,] Erode(bool[,] m, int r)
    {
        var cur = m;
        for (var i = 0; i < r; i++)
        {
            var next = new bool[N, N];
            for (var x = 0; x < N; x++)
            for (var y = 0; y < N; y++)
                next[x, y] = cur[x, y] && Neighbors8(new Vector2Int(x, y)).All(n => Get(cur, n));
            cur = next;
        }
        return cur;
    }

    // khoảng cách 4 hướng tới ô có giá trị ngược lại
    private static int[,] Distance(bool[,] m, bool insideLand)
    {
        var d = new int[N, N];
        var q = new Queue<Vector2Int>();
        for (var x = 0; x < N; x++)
        for (var y = 0; y < N; y++)
        {
            var inside = m[x, y] == insideLand;
            d[x, y] = inside ? int.MaxValue : 0;
            if (!inside) q.Enqueue(new Vector2Int(x, y));
        }
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            foreach (var n in new[] { c + Up, c + Down, c + Left, c + Right })
                if (In(n.x, n.y) && d[n.x, n.y] > d[c.x, c.y] + 1) { d[n.x, n.y] = d[c.x, c.y] + 1; q.Enqueue(n); }
        }
        return d;
    }

}
