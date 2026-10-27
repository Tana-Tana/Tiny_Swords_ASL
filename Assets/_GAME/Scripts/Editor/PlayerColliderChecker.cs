using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

// Kiểm tra Player với map rồi tự sửa:
//   - collider "bàn chân" nhỏ hơn 1x1 ô ở gốc nhân vật (lối hẹp nhất là cầu thang 1 ô), không ma sát để trượt êm dọc vách.
//   - che khuất: mọi ô đi được ở mọi tầng, thân Player không được nằm dưới tilemap / prop nào vẽ đè lên (vd. đầu bị cỏ tầng trên che).
//   - cầu thang, trigger, va chạm tầng, sorting: đọc thẳng từ tilemap (TinySwordsMapFixer) nên vẫn đúng sau khi tự vẽ thêm tile.
public class PlayerColliderChecker : EditorWindow
{
    private const float Step = 0.05f;
    private const float Eps = 0.01f;
    private const string ActorLayer = "Default";
    private const string FrictionlessPath = "Assets/_GAME/Physics/PlayerFeet.physicsMaterial2D";
    private const string StairCachePath = "Assets/_GAME/Prefabs/Map/TinySwordsMap.stairs.json";
    private const string DustPath ="Assets/Tiny Swords/Particle FX/Dust 1 Animation/Dust 1.controller";

    private float footWidth = 0.6f;    // đơn vị world (1 ô = 1)
    private float footHeight = 0.3f;
    private int cellsPerStair = 250;
    private int stairSpacing = 12;
    private readonly List<(string msg, Vector3 pos, Object ctx)> issues = new();
    private string summary = "";
    private Vector2 scroll;

    [MenuItem("Tools/Tiny Swords/Player Collider Checker")]
    public static void Open() => GetWindow<PlayerColliderChecker>("Player Collider");

    private void OnEnable() => SceneView.duringSceneGui += OnSceneGUI;
    private void OnDisable() => SceneView.duringSceneGui -= OnSceneGUI;

    private void OnGUI()
    {
        footWidth = EditorGUILayout.Slider("Bề ngang chân (ô)", footWidth, 0.2f, 0.8f);
        footHeight = EditorGUILayout.Slider("Bề cao chân (ô)", Mathf.Min(footHeight, footWidth), 0.1f, footWidth);

        if (GUILayout.Button("Tự động kiểm tra + sửa tất cả", GUILayout.Height(34))) AutoFix();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Kiểm tra", GUILayout.Height(24))) Check();
        if (GUILayout.Button("Fit collider Player", GUILayout.Height(24))) { Fit(); Check(); }
        if (GUILayout.Button("Sửa map", GUILayout.Height(24))) { Report("Sửa map", EditMap(TinySwordsMapFixer.Fix)); Check(); }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Thêm cầu thang quanh map", EditorStyles.boldLabel);
        cellsPerStair = EditorGUILayout.IntSlider(new GUIContent("Số ô cỏ / cầu thang", "Mỗi cao nguyên có 1 + (số ô / giá trị này) cầu thang"), cellsPerStair, 60, 600);
        stairSpacing = EditorGUILayout.IntSlider(new GUIContent("Cách nhau tối thiểu (ô)"), stairSpacing, 4, 30);
        if (GUILayout.Button("Thêm cầu thang", GUILayout.Height(24)))
        {
            Report("Thêm cầu thang", EditMap((root, undo) => TinySwordsMapFixer.AddStairs(root, undo, cellsPerStair, stairSpacing)));
            Check();
        }

        EditorGUILayout.Space();
        var manager = FindInStage<ElevationManager>();
        var climb = manager && manager.ClimbWalls;
        EditorGUILayout.LabelField(climb ? "Chế độ: không cầu thang (đi vào vách để nhảy lên)" : "Chế độ: cầu thang", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Bỏ cầu thang (lưu lại)", GUILayout.Height(24)) &&
            EditorUtility.DisplayDialog("Bỏ cầu thang", $"Lưu mọi cầu thang vào {StairCachePath} rồi xoá khỏi map, bật nhảy lên vách?", "Bỏ", "Huỷ"))
        {
            Report("Bỏ cầu thang", EditMap((root, undo) => TinySwordsMapFixer.RemoveStairs(root, undo, StairCachePath)));
            Check();
        }
        using (new EditorGUI.DisabledScope(!System.IO.File.Exists(StairCachePath)))
            if (GUILayout.Button("Khôi phục cầu thang", GUILayout.Height(24)))
            {
                Report("Khôi phục cầu thang", EditMap((root, undo) => TinySwordsMapFixer.RestoreStairs(root, undo, StairCachePath)));
                Check();
            }
        EditorGUILayout.EndHorizontal();

        if (!string.IsNullOrEmpty(summary))
            EditorGUILayout.HelpBox(summary, issues.Count == 0 ? MessageType.Info : MessageType.Warning);

        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (var (msg, pos, ctx) in issues)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(msg, EditorStyles.wordWrappedLabel);
            if (GUILayout.Button("Xem", GUILayout.Width(44)))
            {
                if (ctx) EditorGUIUtility.PingObject(ctx);
                SceneView.lastActiveSceneView?.Frame(new Bounds(pos, Vector3.one * 5f), false);
            }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
    }

    private void OnSceneGUI(SceneView view)
    {
        Handles.color = new Color(1f, 0.2f, 0.2f, 0.9f);
        foreach (var (_, pos, _) in issues) Handles.DrawWireDisc(pos, Vector3.forward, 0.6f);
    }

    private void AutoFix()
    {
        Check();
        var before = issues.Count;
        Fit();
        var map = EditMap(TinySwordsMapFixer.Fix);
        Check();
        Report("Tự động sửa", $"Trước: {before} lỗi, sau: {issues.Count} lỗi.\n{map}");
    }

    private static void Report(string title, string msg)
    {
        Debug.Log($"[PlayerCollider] {msg}");
        EditorUtility.DisplayDialog(title, msg, "OK");
    }

    // ---------------- kiểm tra ----------------

    public void Check()
    {
        issues.Clear();
        var player = FindInStage<Player>();
        if (!player) { summary = "Không thấy Player trong scene."; return; }

        var body = player.GetComponent<Rigidbody2D>();
        var feet = SolidColliders(player.gameObject).ToList();
        var info = new List<string>();

        if (feet.Count == 0) Add("Player không có collider (non-trigger) ở gốc.", player.transform.position, player);
        if (feet.Count > 1) Add($"Player có {feet.Count} collider ở gốc, nên chỉ giữ 1 collider chân.", player.transform.position, player);
        foreach (var c in player.GetComponentsInChildren<Collider2D>().Where(c => c.gameObject != player.gameObject && !c.isTrigger && c.enabled))
            Add($"Collider ở object con \"{c.name}\" cũng va chạm với map.", c.transform.position, c);

        if (body)
        {
            if (body.bodyType != RigidbodyType2D.Dynamic) Add("Rigidbody2D không phải Dynamic -> không bị tường chặn đúng.", player.transform.position, body);
            if (body.gravityScale != 0f) Add("Rigidbody2D gravityScale khác 0.", player.transform.position, body);
            if ((body.constraints & RigidbodyConstraints2D.FreezeRotation) == 0) Add("Rigidbody2D chưa khoá xoay.", player.transform.position, body);
            if (body.collisionDetectionMode != CollisionDetectionMode2D.Continuous) info.Add("Collision Detection nên là Continuous để chạy nhanh không xuyên tường.");
        }

        CheckSorting(player);
        if (!player.GetComponent<PlayerElevation>())
            Add("Player thiếu PlayerElevation -> không nảy khi lên/xuống tầng, không nhảy khỏi mép vách, không tự đổi sorting theo tầng.", player.transform.position, player);

        var foot = feet.FirstOrDefault();
        if (foot)
        {
            var r = Footprint(foot, player.transform.position);
            info.Add($"Collider chân (world): {r.width:0.##} x {r.height:0.##}, đáy lệch gốc {r.yMin - player.transform.position.y:0.##}.");
            if (r.width >= 1f - Eps || r.height >= 1f - Eps)
                Add($"Collider {r.width:0.##} x {r.height:0.##} ô, lớn hơn lối 1 ô của cầu thang -> không lên/xuống tầng được.", player.transform.position, foot);
            if (Mathf.Abs(r.yMin - player.transform.position.y) > 0.25f)
                Add("Collider không nằm ở chân nhân vật (gốc object) -> va vào vách/nhà từ quá xa.", player.transform.position, foot);
            var material = foot.sharedMaterial ? foot.sharedMaterial : body ? body.sharedMaterial : null;
            if (!material || material.friction > 0f)
                Add("Collider chân có ma sát -> đi chéo vào vách / rẽ ở đỉnh cầu thang bị khựng, trượt chậm.", player.transform.position, foot);
        }

        var manager = FindInStage<ElevationManager>();
        var stairs = 0;
        if (!manager) info.Add("Không thấy map (ElevationManager) -> bỏ qua kiểm tra map.");
        else
        {
            foreach (var issue in TinySwordsMapFixer.Validate(manager.gameObject)) Add(issue.Message, issue.Position, manager);
            CheckOcclusion(player, manager);
            if (foot) stairs = CheckStairPaths(player, manager, foot);
        }

        summary = $"{(issues.Count == 0 ? "OK" : $"{issues.Count} lỗi")} - đã thử {stairs} cầu thang.\n" + string.Join("\n", info);
        foreach (var (msg, _, ctx) in issues) Debug.LogWarning($"[PlayerCollider] {msg}", ctx);
        SceneView.RepaintAll();
        Repaint();
    }

    private void CheckSorting(Player player)
    {
        var group = player.GetComponent<SortingGroup>();
        if (!group) Add("Player thiếu SortingGroup -> các mảnh nhân vật sắp lẫn với prop.", player.transform.position, player);
        else
        {
            if (group.sortingLayerName != ActorLayer)
                Add($"SortingGroup Player ở layer {group.sortingLayerName}, prop ở {ActorLayer} -> không sắp theo trục Y với cây/nhà.", player.transform.position, group);
            if (group.sortingOrder != 0)
                Add($"SortingGroup order = {group.sortingOrder} (prop = 0) -> Player luôn vẽ đè lên cây/nhà kể cả khi đứng sau.", player.transform.position, group);
        }

        var actor = SortingLayer.GetLayerValueFromName(ActorLayer);
        var above = Enumerable.Range(0, 5).Select(k => $"Level{k}").Where(l => SortingLayer.NameToID(l) != 0 && SortingLayer.GetLayerValueFromName(l) > actor).ToList();
        if (above.Count > 0)
            Add($"Sorting Layer {string.Join(", ", above)} nằm trên {ActorLayer} -> địa hình tầng đó vẽ đè nhân vật (đầu bị cỏ tầng trên che).", player.transform.position, player);
    }

    // Đặt Player lên mọi ô đi được của mọi tầng: phần thân (theo sprite thật) có trùng tile nào của tilemap vẽ trên Player không
    private void CheckOcclusion(Player player, ElevationManager manager)
    {
        var group = player.GetComponent<SortingGroup>();
        var layer = group ? group.sortingLayerName : ActorLayer;
        var order = group ? group.sortingOrder : 0;
        var value = SortingLayer.GetLayerValueFromName(layer);
        var collision = manager.transform.Find("Collision");

        var covering = manager.GetComponentsInChildren<TilemapRenderer>(true)
            .Where(r => r.enabled && (!collision || !r.transform.IsChildOf(collision)))
            .Where(r =>
            {
                var v = SortingLayer.GetLayerValueFromName(r.sortingLayerName);
                return v > value || (v == value && r.sortingOrder >= order);
            })
            .Select(r => r.GetComponent<Tilemap>()).Where(t => t).ToList();
        if (covering.Count == 0) return;

        var body = BodyRect(player);
        for (var k = 0; k <= 4; k++)
        {
            var cells = TinySwordsMapFixer.WalkableCells(manager.gameObject, k);
            foreach (var map in covering)
            {
                var hits = cells.Where(p => Overlaps(map, new Rect(body.position + (Vector2)p, body.size))).ToList();
                if (hits.Count == 0) continue;
                var c = map.WorldToCell(hits[0]);
                Add($"Đứng ở tầng {k}: \"{map.name}\" ({map.GetComponent<TilemapRenderer>().sortingLayerName}) vẽ đè lên Player ở {hits.Count} ô, ví dụ ô ({c.x}, {c.y}).", hits[0], map);
            }
        }
    }

    // khung thân Player so với gốc (chân), lấy từ các sprite đang hiện, bề ngang giới hạn trong 1 ô
    private static Rect BodyRect(Player player)
    {
        var root = (Vector2)player.transform.position;
        var renderers = player.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && r.sprite && r.bounds.size.sqrMagnitude > 0.0001f).ToList();
        if (renderers.Count == 0) return new Rect(-0.4f, 0f, 0.8f, 1.6f);
        var yMax = renderers.Max(r => r.bounds.max.y) - root.y;
        return Rect.MinMaxRect(-0.4f, 0.05f, 0.4f, Mathf.Max(yMax, 0.5f));
    }

    private static bool Overlaps(Tilemap map, Rect r)
    {
        var a = map.WorldToCell(r.min);
        var b = map.WorldToCell(r.max);
        for (var x = a.x; x <= b.x; x++)
        for (var y = a.y; y <= b.y; y++)
            if (map.HasTile(new Vector3Int(x, y, 0))) return true;
        return false;
    }

    // đường đi theo dải cỏ của dốc, (u, v) so với tâm ô đỉnh dốc, u dương = phía xa mặt cỏ (giống TinySwordsMapFixer.StairShapes):
    // tầng dưới đi lên tới mép trigger, tầng trên trượt chéo theo dốc (dưới mép chéo 45°, trên góc ô vách) vào ô mặt cỏ.
    // Thử lối vào chéo từ bên cạnh chân dốc trước, không được thì lối hẹp ngay dưới chân dốc.
    private static readonly Vector2[] UpperTail = { new(0f, -0.75f), new(-0.2f, -0.45f), new(-0.5f, -0.2f), new(-1f, 0f) };
    private static readonly (Vector2[] lower, Vector2[] upper)[] StairPaths =
    {
        (new[] { new Vector2(0.5f, -2.3f), new Vector2(0.5f, -1.75f) }, new[] { new Vector2(0.5f, -1.75f), new Vector2(0.45f, -1.3f) }.Concat(UpperTail).ToArray()),
        (new[] { new Vector2(0.15f, -2.3f), new Vector2(0.15f, -1.75f) }, new[] { new Vector2(0.15f, -1.75f), new Vector2(0.15f, -1.2f) }.Concat(UpperTail).ToArray()),
    };

    private int CheckStairPaths(Player player, ElevationManager manager, Collider2D foot)
    {
        var levels = CollisionLevels(manager);
        var props = manager.GetComponentsInChildren<Collider2D>(true)
            .Where(c => !c.isTrigger && c.enabled && c.gameObject.activeInHierarchy && !c.GetComponentInParent<Player>()
                        && !levels.Any(l => l && c.transform.IsChildOf(l.transform)))
            .ToList();

        var start = new SerializedObject(manager).FindProperty("startLevel").intValue;
        if (Hit(foot, player.transform.position, Level(levels, start), props, out var what))
            Add($"Player đang đứng đè lên {what} ngay lúc bắt đầu (tầng {start}).", player.transform.position, player);

        var count = 0;
        foreach (var trigger in manager.GetComponentsInChildren<ElevationTrigger>(true))
        {
            count++;
            var so = new SerializedObject(trigger);
            var level = so.FindProperty("level").intValue;
            var side = so.FindProperty("plateauSide").intValue;
            var top = trigger.transform.position;

            Vector3 World(Vector2 p) => top + new Vector3(-side * p.x, p.y, 0f);   // plateauSide là phía mặt cỏ, ngược với u
            string blocked = null;
            var at = top;
            foreach (var (lower, upper) in StairPaths)
            {
                if (SweepPath(foot, lower.Select(World).ToArray(), Level(levels, level - 1), props, out what, out at))
                    blocked = $"lên từ tầng {level - 1} bị chặn bởi {what}";
                else if (SweepPath(foot, upper.Select(World).ToArray(), Level(levels, level), props, out what, out at))
                    blocked = $"leo dốc vào mặt cỏ tầng {level} bị chặn bởi {what}";
                else { blocked = null; break; }
            }
            if (blocked != null) Add($"{trigger.name}: {blocked}.", at, trigger);
        }
        return count;
    }

    private void Add(string msg, Vector3 pos, Object ctx) => issues.Add((msg, pos, ctx));

    private static bool SweepPath(Collider2D foot, Vector3[] path, Tilemap level, List<Collider2D> props, out string what, out Vector3 at)
    {
        for (var i = 0; i + 1 < path.Length; i++)
            if (Sweep(foot, path[i], path[i + 1], level, props, out what, out at)) return true;
        at = path[path.Length - 1];
        what = null;
        return false;
    }

    private static bool Sweep(Collider2D foot, Vector3 from, Vector3 to, Tilemap level, List<Collider2D> props, out string what, out Vector3 at)
    {
        var steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to) / Step));
        for (var i = 0; i <= steps; i++)
        {
            at = Vector3.Lerp(from, to, i / (float)steps);
            if (Hit(foot, at, level, props, out what)) return true;
        }
        at = to;
        what = null;
        return false;
    }

    // collider chân khi gốc Player đặt ở `pos` có chạm ô va chạm của tầng hoặc collider prop nào không
    private static bool Hit(Collider2D foot, Vector3 pos, Tilemap level, List<Collider2D> props, out string what)
    {
        var r = Footprint(foot, pos);
        r.xMin += Eps; r.yMin += Eps; r.xMax -= Eps; r.yMax -= Eps;

        if (level && Overlaps(level, r))
        {
            what = $"ô va chạm {level.name} quanh ({pos.x:0.#}, {pos.y:0.#})";
            return true;
        }

        var shapes = level ? level.transform.Find(TinySwordsMapFixer.ShapesName) : null;
        if (shapes)
            foreach (var poly in shapes.GetComponentsInChildren<PolygonCollider2D>(true))
            for (var i = 0; i < poly.pathCount; i++)
            {
                if (!PolygonOverlaps(poly.GetPath(i).Select(p => (Vector2)poly.transform.TransformPoint(p + poly.offset)).ToArray(), r)) continue;
                what = $"collider dốc {poly.name}";
                return true;
            }

        var bounds = new Bounds(r.center, new Vector3(r.width, r.height, 1000f));
        var prop = props.FirstOrDefault(p => p.bounds.Intersects(bounds));
        what = prop ? $"prop \"{prop.name}\"" : null;
        return prop;
    }

    // đa giác lồi vs hình chữ nhật (định lý trục phân tách)
    private static bool PolygonOverlaps(Vector2[] poly, Rect r)
    {
        var corners = new[] { r.min, new Vector2(r.xMax, r.yMin), r.max, new Vector2(r.xMin, r.yMax) };
        var axes = new List<Vector2> { Vector2.right, Vector2.up };
        for (var i = 0; i < poly.Length; i++)
        {
            var e = poly[(i + 1) % poly.Length] - poly[i];
            axes.Add(new Vector2(-e.y, e.x));
        }
        foreach (var axis in axes)
        {
            var a = poly.Select(p => Vector2.Dot(p, axis)).ToList();
            var b = corners.Select(p => Vector2.Dot(p, axis)).ToList();
            if (a.Max() <= b.Min() || b.Max() <= a.Min()) return false;
        }
        return true;
    }

    // AABB của collider chân (world) khi gốc Player ở `pos`
    private static Rect Footprint(Collider2D c, Vector3 pos)
    {
        var s = c.transform.lossyScale;
        var scale = new Vector2(Mathf.Abs(s.x), Mathf.Abs(s.y));
        var size = c switch
        {
            CapsuleCollider2D cap => cap.size,
            BoxCollider2D box => box.size,
            CircleCollider2D circle => Vector2.one * circle.radius * 2f,
            _ => (Vector2)c.bounds.size / scale
        };
        size *= scale;
        var center = (Vector2)pos + c.offset * scale;
        return new Rect(center - size / 2f, size);
    }

    private static Tilemap Level(GameObject[] levels, int k) =>
        k >= 0 && k < levels.Length && levels[k] ? levels[k].GetComponent<Tilemap>() : null;

    private static GameObject[] CollisionLevels(ElevationManager manager)
    {
        var prop = new SerializedObject(manager).FindProperty("collisionLevels");
        var result = new GameObject[prop.arraySize];
        for (var i = 0; i < result.Length; i++) result[i] = prop.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
        return result;
    }

    // ---------------- sửa ----------------

    private void Fit()
    {
        var player = FindInStage<Player>();
        if (!player || EditorApplication.isPlayingOrWillChangePlaymode) return;

        // thứ tự layer: Default (nhân vật + prop) phải nằm trên mọi tầng địa hình
        TinySwordsMapGenerator.EnsureSortingLayers();

        var path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(player.gameObject);
        if (string.IsNullOrEmpty(path) || PrefabUtility.GetNearestPrefabInstanceRoot(player.gameObject) != player.gameObject)
        {
            FitObject(player.gameObject, true);
            EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            return;
        }

        // sửa thẳng prefab Player để mọi scene dùng chung, rồi bỏ override collider/rigidbody/sorting trên instance
        var contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            FitObject(contents, false);
            PrefabUtility.SaveAsPrefabAsset(contents, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }

        foreach (var c in player.GetComponents<Component>().Where(c => c is Collider2D || c is Rigidbody2D || c is SortingGroup))
            if (PrefabUtility.GetObjectOverrides(player.gameObject).Any(o => o.instanceObject == c))
                PrefabUtility.RevertObjectOverride(c, InteractionMode.UserAction);
        Debug.Log($"[PlayerCollider] Đã fit collider chân {footWidth} x {footHeight} ô cho {path}.");
    }

    private void FitObject(GameObject go, bool undo)
    {
        var solid = SolidColliders(go).ToList();
        var cap = solid.OfType<CapsuleCollider2D>().FirstOrDefault();
        foreach (var c in solid.Where(c => c != cap))
        {
            if (undo) Undo.DestroyObjectImmediate(c);
            else DestroyImmediate(c);
        }
        if (!cap) cap = undo ? Undo.AddComponent<CapsuleCollider2D>(go) : go.AddComponent<CapsuleCollider2D>();

        var s = go.transform.lossyScale;
        var sx = Mathf.Abs(s.x);
        var sy = Mathf.Abs(s.y);
        if (undo) Undo.RecordObject(cap, "Fit Player Collider");
        cap.direction = CapsuleDirection2D.Horizontal;
        cap.size = new Vector2(footWidth / sx, footHeight / sy);
        cap.offset = new Vector2(0f, footHeight / 2f / sy);
        cap.sharedMaterial = Frictionless();

        // cùng layer + order 0 như prop -> cùng sắp theo trục Y (Graphics: Transparency Sort Axis = Y)
        var group = go.GetComponent<SortingGroup>();
        if (!group) group = undo ? Undo.AddComponent<SortingGroup>(go) : go.AddComponent<SortingGroup>();
        if (undo) Undo.RecordObject(group, "Fit Player Sorting");
        group.sortingLayerName = ActorLayer;
        group.sortingOrder = 0;

        // nảy người khi lên/xuống tầng, nhảy khỏi mép vách, sorting theo tầng
        var elevation = go.GetComponent<PlayerElevation>();
        if (!elevation) elevation = undo ? Undo.AddComponent<PlayerElevation>(go) : go.AddComponent<PlayerElevation>();
        var so = new SerializedObject(elevation);
        var dust = so.FindProperty("landingDust");
        if (!dust.objectReferenceValue)
        {
            dust.objectReferenceValue = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(DustPath);
            if (undo) so.ApplyModifiedProperties();
            else so.ApplyModifiedPropertiesWithoutUndo();
        }

        var body = go.GetComponent<Rigidbody2D>();
        if (!body) return;
        if (undo) Undo.RecordObject(body, "Fit Player Rigidbody");
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.constraints |= RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    private static PhysicsMaterial2D Frictionless()
    {
        var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(FrictionlessPath);
        if (material) return material;
        var dir = System.IO.Path.GetDirectoryName(FrictionlessPath);
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_GAME", "Physics");
        material = new PhysicsMaterial2D("PlayerFeet") { friction = 0f, bounciness = 0f };
        AssetDatabase.CreateAsset(material, FrictionlessPath);
        return material;
    }

    // map trong scene là instance của prefab -> sửa thẳng prefab (tile tự vẽ trong scene thì apply vào prefab trước)
    private static string EditMap(System.Func<GameObject, bool, string> edit)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Đang ở Play mode: thoát Play rồi sửa map (sửa lúc Play sẽ mất khi thoát).";
        var manager = FindInStage<ElevationManager>();
        if (!manager) return "Không thấy map (ElevationManager).";

        var root = manager.gameObject;
        if (!PrefabUtility.IsAnyPrefabInstanceRoot(root))
        {
            var result = edit(root, true);
            EditorSceneManager.MarkSceneDirty(root.scene);
            return result;
        }

        var overrides = PrefabUtility.GetObjectOverrides(root).Count(o => o.instanceObject != root.transform)
                        + PrefabUtility.GetAddedGameObjects(root).Count + PrefabUtility.GetAddedComponents(root).Count
                        + PrefabUtility.GetRemovedGameObjects(root).Count;
        if (overrides > 0)
        {
            if (!EditorUtility.DisplayDialog("Map có thay đổi chưa apply",
                    $"Map trong scene có {overrides} thay đổi (vd. tile tự vẽ) chưa apply vào prefab. Apply vào prefab rồi sửa?", "Apply + sửa", "Huỷ"))
                return "Đã huỷ.";
            PrefabUtility.ApplyPrefabInstance(root, InteractionMode.UserAction);
        }

        var path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root);
        var contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var result = edit(contents, false);
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            return result;
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
    }

    private static IEnumerable<Collider2D> SolidColliders(GameObject go) => go.GetComponents<Collider2D>().Where(c => !c.isTrigger);

    private static T FindInStage<T>() where T : Component
    {
        var found = StageUtility.GetCurrentStageHandle().FindComponentOfType<T>();
        return found ? found : FindAnyObjectByType<T>(FindObjectsInactive.Include);
    }
}
