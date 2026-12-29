using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Bật bộ va chạm của tầng hiện tại khi lên/xuống cầu thang, và trả lời các câu hỏi về địa hình cho nhân vật:
//   - Sorting: nhân vật + prop nằm ở layer "Default" (trên mọi tầng địa hình), sắp theo trục Y.
//     Vách luôn chìa xuống dưới (phía Nam) mặt cỏ, nhân vật luôn vươn lên trên, nên địa hình chỉ cần che nhân vật
//     khi nhân vật đứng ngay phía trên (phía Bắc) mép một tầng cao hơn -> lúc đó hạ xuống dưới tilemap tầng đó.
//   - Nhảy: đi vào mép tầng hiện tại thì nhảy xuống tầng dưới; bật climbWalls thì đi vào vách / mép tầng trên cũng nhảy lên.
public class ElevationManager : MonoBehaviour
{
    public const string ActorLayer = "Default";
    public const int BehindOrder = 100;   // trên mặt cỏ / vách / bóng (order âm) của layer tầng dưới
    public const float EdgeInset = 0.3f;  // dải va chạm lùi vào trong mép cỏ phía Nam (mép có vách), tránh cảm giác đứng trên vách

    [SerializeField] private GameObject[] collisionLevels;
    [SerializeField] private int startLevel;
    [Tooltip("Không cần cầu thang: đi vào vách / mép tầng trên (giữ phím) thì tự nhảy lên.")]
    [SerializeField] private bool climbWalls;

    public bool ClimbWalls => climbWalls;

    private Tilemap[] ground, cliff, collision;
    private readonly Collider2D[] overlap = new Collider2D[8];

    public int CurrentLevel { get; private set; }
    public int LevelCount => collisionLevels.Length;

    // (tầng cũ, tầng mới)
    public event Action<int, int> LevelChanged;

    private void Awake()
    {
        ground = new Tilemap[collisionLevels.Length];
        cliff = new Tilemap[collisionLevels.Length];
        collision = new Tilemap[collisionLevels.Length];
        for (var k = 0; k < collisionLevels.Length; k++)
        {
            ground[k] = Find($"L{k}_Ground");
            cliff[k] = Find($"L{k}_Cliff");
            collision[k] = collisionLevels[k] ? collisionLevels[k].GetComponent<Tilemap>() : null;
        }
    }

    private void Start()
    {
        CurrentLevel = startLevel;
        ApplyCollision();
    }

    public void SetLevel(int level)
    {
        var previous = CurrentLevel;
        CurrentLevel = level;
        ApplyCollision();
        if (previous != level) LevelChanged?.Invoke(previous, level);
    }

    public void Configure(GameObject[] levels) => collisionLevels = levels;

    private void ApplyCollision()
    {
        for (var i = 0; i < collisionLevels.Length; i++)
        {
            if (collisionLevels[i]) collisionLevels[i].SetActive(i == CurrentLevel);
        }
    }

    /// <summary>
    /// Layer + order cho nhân vật đứng ở `feet` (gốc = chân) trên tầng `level`.
    /// Ngay dưới chân là mép tầng cao hơn (nhân vật đứng phía Bắc tầng đó) -> nằm dưới tilemap tầng đó, còn lại -> Default.
    /// </summary>
    public (string layer, int order) SortingFor(Vector2 feet, int level)
    {
        if (ground == null || ground.Length == 0 || !ground[0]) return (ActorLayer, 0);

        var row = ground[0].WorldToCell(feet).y;
        var below = ground[0].WorldToCell(feet + Vector2.down * 0.2f).y;
        if (below >= row) return (ActorLayer, 0);

        // chỉ xét ô ngay dưới tâm chân: đứng sát mép ngang của tầng cao (góc cao nguyên) thì bề ngang chân với sang cột
        // của tầng đó nhưng nhân vật vẫn đứng trước nó
        var c = new Vector3Int(ground[0].WorldToCell(feet).x, below, 0);
        for (var j = level + 1; j < ground.Length; j++)
            if (Has(ground[j], c) || Has(cliff[j], c)) return ($"Level{j - 1}", BehindOrder);
        return (ActorLayer, 0);
    }

    /// <summary>
    /// Đang bị chặn khi đi theo hướng `dir` (1 trong 4 hướng) -> tìm chỗ nhảy tới:
    ///   xuống: đứng trên mặt cỏ tầng hiện tại, phía trước là đất tầng thấp hơn
    ///          (hướng Nam: qua vách, đáp dưới chân vách; hướng khác: ô ngay cạnh mép);
    ///   lên (chỉ khi climbWalls): phía trước là mặt cỏ tầng trên (hướng Bắc: qua vách tầng trên, đáp lên mép cỏ phía trên vách).
    /// Mọi ô dưới chân phải cho cùng một tầng đáp; chỗ đáp phải đi được ở tầng đó và không có prop.
    /// </summary>
    public bool TryFindJump(Vector2 feet, Vector2Int dir, Vector2 footSize, out Vector2 landing, out int level)
    {
        landing = feet;
        level = CurrentLevel;
        if (ground == null || ground.Length == 0 || !ground[0] || dir == Vector2Int.zero) return false;

        var d = new Vector3Int(dir.x, dir.y, 0);
        var half = footSize.x / 2f;
        var cells = new List<Vector3Int>();
        if (dir.x == 0)
        {
            // đi dọc: các cột chân đang phủ, ở hàng sát mép phía trước
            var y = Cell(feet + Vector2.up * (dir.y > 0 ? footSize.y - 0.05f : 0.05f)).y;
            for (var x = Cell(feet + Vector2.left * (half - 0.05f)).x; x <= Cell(feet + Vector2.right * (half - 0.05f)).x; x++)
                cells.Add(new Vector3Int(x, y, 0));
        }
        else
        {
            // đi ngang: các hàng chân đang phủ, ở cột sát mép phía trước
            var x = Cell(feet + Vector2.right * dir.x * (half - 0.05f)).x;
            for (var y = Cell(feet + Vector2.up * 0.05f).y; y <= Cell(feet + Vector2.up * (footSize.y - 0.05f)).y; y++)
                cells.Add(new Vector3Int(x, y, 0));
        }

        var target = -1;
        var first = Vector3Int.zero;
        var from = Vector3Int.zero;
        foreach (var s in cells)
        {
            if (!Resolve(s, d, out var land, out var j) || (target >= 0 && j != target)) return false;
            if (target < 0) { first = land; from = s; }
            target = j;
        }

        var center = ground[0].GetCellCenterWorld(first);
        // chân đáp ở nửa dưới ô (trên dải lùi mép EdgeInset); đi ngang cùng hàng thì giữ độ cao, nhảy chéo thì vào giữa ô
        landing = dir.x == 0
            ? new Vector2(feet.x, center.y - footSize.y / 2f)
            : new Vector2(center.x, first.y == from.y ? feet.y : center.y - footSize.y / 2f);
        level = target;

        // prop (cây, nhà, đá...) ở chỗ đáp; bỏ qua va chạm tầng và trigger
        var filter = new ContactFilter2D { useTriggers = false };
        var count = Physics2D.OverlapBox(landing + Vector2.up * footSize.y / 2f, footSize * 0.9f, 0f, filter, overlap);
        for (var i = 0; i < count; i++)
        {
            if (Array.IndexOf(collisionLevels, overlap[i].gameObject) < 0 && !overlap[i].GetComponentInParent<Player>()) return false;
        }
        return true;
    }

    // một ô dưới chân `s`, đi theo hướng `d`: ô đáp + tầng đáp
    private bool Resolve(Vector3Int s, Vector3Int d, out Vector3Int land, out int level)
    {
        var k = CurrentLevel;
        land = s + d;
        level = -1;
        var south = d == Vector3Int.down;
        var north = d == Vector3Int.up;
        var sideways = d.x != 0;

        // xuống: đang đứng trên mặt cỏ tầng k, phía trước không còn mặt cỏ tầng k
        //   hướng Nam: qua ô vách, đáp dưới chân vách; đi ngang vào mặt vách (góc cao nguyên bậc thang): đáp chéo xuống trước chân vách đó
        if (k >= 1 && Has(ground[k], s) && !Has(ground[k], s + d))
        {
            var wall = Wall(k, s + d);
            if (south ? wall : sideways || !Has(cliff[k], s + d))
            {
                land = south ? s + d * 2 : wall ? s + d + Vector3Int.down : s + d;
                level = TopLevel(land);
                if (level >= 0 && level < k && Landable(land, level)) return true;
            }
        }

        // lên: phía trước là mặt cỏ tầng k + 1
        //   hướng Bắc: cách 1 ô vách; đi ngang vào đầu một dãy vách tầng trên: đáp chéo lên mặt cỏ phía trên ô vách đó
        if (!climbWalls || k + 1 >= ground.Length) return false;
        var upperWall = Wall(k + 1, s + d);
        if (north && !upperWall) return false;
        land = north ? s + d * 2 : sideways && upperWall ? s + d + Vector3Int.up : s + d;
        level = k + 1;
        return TopLevel(land) == level && Landable(land, level);
    }

    /// <summary>Tầng cao nhất có mặt cỏ tại điểm world (-1: nước / ngoài map). Quái dùng để biết mình đứng tầng nào.</summary>
    public int LevelAt(Vector2 world) => ground == null || ground.Length == 0 || !ground[0] ? 0 : TopLevel(Cell(world));

    /// <summary>
    /// Điểm world đi bộ được trên tầng `level` mà không phải nhảy: mặt cỏ cao nhất ở đó đúng là tầng này, không bị
    /// va chạm tầng này chặn (mép vách, nước), không có vách tầng cao hơn. Không xét prop (dùng physics).
    /// </summary>
    public bool IsWalkable(Vector2 world, int level)
    {
        if (ground == null || ground.Length == 0 || !ground[0]) return true;
        if (level < 0 || level >= ground.Length) return false;
        var c = Cell(world);
        return TopLevel(c) == level && Landable(c, level);
    }

    /// <summary>Collider của một tầng va chạm (không phải prop).</summary>
    public bool IsLevelCollider(Collider2D c) => c && collisionLevels != null && Array.IndexOf(collisionLevels, c.gameObject) >= 0;

    // ô vách (không phải dốc cầu thang) của tầng j
    private bool Wall(int j, Vector3Int c) => Has(cliff[j], c) && !IsStair(cliff[j], c);

    // tầng cao nhất có mặt cỏ ở ô c (-1: nước)
    private int TopLevel(Vector3Int c)
    {
        for (var j = ground.Length - 1; j >= 0; j--)
            if (Has(ground[j], c)) return j;
        return -1;
    }

    // ô c đi được ở tầng j: không bị va chạm tầng j chặn, không có vách tầng cao hơn
    private bool Landable(Vector3Int c, int j)
    {
        if (Has(collision[j], c)) return false;
        for (var m = j + 1; m < cliff.Length; m++)
            if (Has(cliff[m], c)) return false;
        return true;
    }

    private Vector3Int Cell(Vector2 world) => ground[0].WorldToCell(world);

    private Tilemap Find(string path)
    {
        var t = transform.Find(path);
        return t ? t.GetComponent<Tilemap>() : null;
    }

    private static bool Has(Tilemap map, Vector3Int c) => map && map.HasTile(c);

    // tile dốc cầu thang: "Tilemap_color{màu}_{32|33|38|39}"
    private static bool IsStair(Tilemap map, Vector3Int c)
    {
        var tile = map.GetTile(c);
        if (!tile) return false;
        var name = tile.name;
        return name.EndsWith("_32") || name.EndsWith("_33") || name.EndsWith("_38") || name.EndsWith("_39");
    }
}
