using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Cửa sổ chọn và đặt prefab trang trí lên TinySwordsMap.
// Chọn một prefab -> click trái vào Scene để đặt (giữ chuột kéo để rải), Esc / click phải để thôi chọn.
// Giữ Ctrl + click (hoặc kéo) lên prop để xoá.
// Tầng được tự nhận theo ô dưới con trỏ, prefab được gắn vào TinySwordsMap/Props/Props_L{k} | Props_Water | Clouds.
public class MapPropsWindow : EditorWindow
{
    private const int MaxLevel = 4;

    private readonly Dictionary<string, List<GameObject>> groups = new();
    private GameObject selected;
    private string selectedGroup;
    private bool randomVariant = true;
    private bool randomFlip = true;
    private int faction;   // 0 = tất cả màu
    private bool snapToCell;
    private float minSpacing = 0.8f;
    private Vector2 scroll;
    private Vector3 lastPlaced = Vector3.positiveInfinity;

    [MenuItem("Tools/Tiny Swords/Map Props")]
    public static void Open() => GetWindow<MapPropsWindow>("Map Props");

    private void OnEnable()
    {
        Reload();
        SceneView.duringSceneGui += OnSceneGUI;
        EditorApplication.projectChanged += OnProjectChanged;   // thêm/xóa/sửa prefab -> tự cập nhật danh sách
        EditorApplication.hierarchyChanged += Repaint;          // đặt / xoá / undo prop trên map -> cập nhật số lượng
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        EditorApplication.projectChanged -= OnProjectChanged;
        EditorApplication.hierarchyChanged -= Repaint;
    }

    private void OnProjectChanged()
    {
        Reload();
        if (selected == null) selectedGroup = null;
        Repaint();
    }

    private void Reload()
    {
        groups.Clear();
        if (!AssetDatabase.IsValidFolder(TinySwordsPropBuilder.PrefabRoot)) return;
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { TinySwordsPropBuilder.PrefabRoot }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab || !prefab.GetComponent<MapProp>()) continue;
            var group = Path.GetFileName(Path.GetDirectoryName(path));
            if (!groups.TryGetValue(group, out var list)) groups[group] = list = new List<GameObject>();
            list.Add(prefab);
        }
        foreach (var list in groups.Values) list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
    }

    private void OnGUI()
    {
        var factionNames = new[] { "Tất cả" }.Concat(TinySwordsPropBuilder.Factions).ToArray();
        faction = EditorGUILayout.Popup("Màu phe", faction, factionNames);
        randomVariant = EditorGUILayout.ToggleLeft("Biến thể ngẫu nhiên trong cùng nhóm (theo màu phe đang lọc)", randomVariant);
        randomFlip = EditorGUILayout.ToggleLeft("Lật trái/phải ngẫu nhiên", randomFlip);
        snapToCell = EditorGUILayout.ToggleLeft("Bám giữa ô lưới", snapToCell);
        minSpacing = EditorGUILayout.Slider("Khoảng cách khi kéo rải", minSpacing, 0.3f, 4f);

        EditorGUILayout.HelpBox(selected
            ? $"Đang đặt: {selected.name}. Click trái để đặt, kéo để rải. Ctrl + click để xoá. Esc / click phải để thôi."
            : "Chọn một prefab bên dưới rồi click vào Scene. Giữ Ctrl + click lên prop để xoá.", MessageType.Info);

        if (groups.Count == 0)
        {
            EditorGUILayout.HelpBox($"Chưa có prefab nào trong {TinySwordsPropBuilder.PrefabRoot}.", MessageType.Warning);
            return;
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        const float size = 72;
        var perRow = Mathf.Max(1, (int)((position.width - 20) / (size + 6)));
        var counts = CountInstances();
        foreach (var (group, all) in groups.OrderBy(g => g.Key))
        {
            var list = Filtered(all);
            if (list.Count == 0) continue;
            EditorGUILayout.LabelField(group, EditorStyles.boldLabel);
            for (var i = 0; i < list.Count; i += perRow)
            {
                EditorGUILayout.BeginHorizontal();
                foreach (var prefab in list.Skip(i).Take(perRow))
                {
                    var preview = AssetPreview.GetAssetPreview(prefab) ?? AssetPreview.GetMiniThumbnail(prefab);
                    var style = new GUIStyle(GUI.skin.button) { imagePosition = ImagePosition.ImageAbove, fontSize = 9 };
                    EditorGUILayout.BeginVertical(GUILayout.Width(size));
                    var bg = GUI.backgroundColor;
                    if (prefab == selected) GUI.backgroundColor = new Color(0.4f, 0.8f, 1f);
                    if (GUILayout.Button(new GUIContent(prefab.name, preview), style, GUILayout.Width(size), GUILayout.Height(size + 14)))
                    {
                        selected = prefab == selected ? null : prefab;
                        selectedGroup = group;
                        SceneView.RepaintAll();
                    }
                    GUI.backgroundColor = bg;
                    counts.TryGetValue(prefab, out var n);
                    using (new EditorGUI.DisabledScope(n == 0))
                        if (GUILayout.Button($"Xoá ({n})", EditorStyles.miniButton, GUILayout.Width(size)) &&
                            EditorUtility.DisplayDialog("Map Props", $"Xoá tất cả {n} \"{prefab.name}\" trên map?", "Xoá", "Hủy"))
                            DeleteAll(prefab);
                    EditorGUILayout.EndVertical();
                }
                EditorGUILayout.EndHorizontal();
            }
        }
        EditorGUILayout.EndScrollView();

        // ảnh xem trước tải bất đồng bộ
        if (AssetPreview.IsLoadingAssetPreviews()) Repaint();
    }

    private void OnSceneGUI(SceneView view)
    {
        var e = Event.current;
        if (e.control && HandleDelete(view, e)) return;
        if (!selected) return;
        HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));

        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape || e.type == EventType.MouseDown && e.button == 1)
        {
            selected = null;
            e.Use();
            Repaint();
            return;
        }

        var pos = MouseWorld(e.mousePosition);
        if (snapToCell) pos = new Vector3(Mathf.Floor(pos.x) + 0.5f, Mathf.Floor(pos.y) + 0.5f, 0);

        var map = FindMap();
        var target = ResolveContainerName(map, pos, selected.GetComponent<MapProp>().Kind, out var valid);

        Handles.color = valid ? new Color(0.3f, 1f, 0.5f, 0.9f) : new Color(1f, 0.3f, 0.3f, 0.9f);
        Handles.DrawWireDisc(pos, Vector3.forward, 0.4f);
        Handles.Label(pos + Vector3.up * 0.6f, valid ? target : "không đặt được ở đây");

        var place = e.button == 0 && !e.alt &&
                    (e.type == EventType.MouseDown || e.type == EventType.MouseDrag && Vector3.Distance(pos, lastPlaced) >= minSpacing);
        if (place)
        {
            if (valid && map) Place(map, target, pos);
            e.Use();
        }
        if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag) view.Repaint();
    }

    // giữ Ctrl: tô đỏ prop dưới con trỏ, Ctrl + click (hoặc kéo) để xoá
    private bool HandleDelete(SceneView view, Event e)
    {
        var map = FindMap();
        if (!map) return false;
        HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));

        var pos = MouseWorld(e.mousePosition);
        var target = PropAt(map, pos);
        if (target)
        {
            var b = PropBounds(target);
            Handles.color = new Color(1f, 0.25f, 0.25f, 0.9f);
            Handles.DrawWireCube(b.center, b.size);
            Handles.Label(b.max, "Ctrl + click: xoá " + target.name);
        }

        if (e.button == 0 && !e.alt && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
        {
            if (target) Undo.DestroyObjectImmediate(target.gameObject);
            e.Use();
        }
        if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag || e.type == EventType.KeyDown) view.Repaint();
        return true;
    }

    // prop có hình chứa điểm; nhiều cái chồng nhau thì lấy cái đứng trước (chân thấp nhất)
    private static MapProp PropAt(GameObject map, Vector3 pos)
    {
        return map.GetComponentsInChildren<MapProp>()
            .Where(p => { var b = PropBounds(p); b.extents += new Vector3(0, 0, 10); return b.Contains(new Vector3(pos.x, pos.y, b.center.z)); })
            .OrderBy(p => p.transform.position.y)
            .FirstOrDefault();
    }

    private static Bounds PropBounds(MapProp prop)
    {
        var renderers = prop.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && r.sprite).ToList();
        if (renderers.Count == 0) return new Bounds(prop.transform.position, Vector3.one * 0.6f);
        var b = renderers[0].bounds;
        foreach (var r in renderers.Skip(1)) b.Encapsulate(r.bounds);
        return b;
    }

    private void Place(GameObject map, string containerName, Vector3 pos)
    {
        var prefab = selected;
        if (randomVariant && groups.TryGetValue(selectedGroup, out var all))
        {
            var list = Filtered(all);
            if (list.Count > 1) prefab = list[Random.Range(0, list.Count)];
        }

        var container = EnsureContainer(map, containerName);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, container);
        go.transform.position = pos;
        // lật hướng: chỉ lật phần hình (Visual), collider ở gốc giữ nguyên
        var visual = go.transform.Find("Visual");
        if (randomFlip && visual && Random.value < 0.5f)
        {
            var sr = visual.GetComponent<SpriteRenderer>();
            if (sr) sr.flipX = !sr.flipX;
        }
        go.GetComponent<MapProp>().ApplySorting();
        Undo.RegisterCreatedObjectUndo(go, "Place Map Prop");
        lastPlaced = pos;
    }

    // số bản sao của mỗi prefab trên map hiện hành
    private Dictionary<GameObject, int> CountInstances()
    {
        var result = new Dictionary<GameObject, int>();
        var map = FindMap();
        if (!map) return result;
        var known = new HashSet<GameObject>(groups.Values.SelectMany(l => l));
        foreach (var p in map.GetComponentsInChildren<MapProp>(true))
        {
            var src = SourcePrefab(p.gameObject, known);
            if (!src) continue;
            result[src] = result.TryGetValue(src, out var n) ? n + 1 : 1;
        }
        return result;
    }

    // Map là prefab (TinySwordsMap.prefab) nên prop trong scene là prefab lồng nhau:
    // nguồn gần nhất là object bên trong prefab map, phải lần ngược tiếp tới prefab prop có trong danh sách
    // (không lấy nguồn gốc cuối cùng vì prop có thể là variant, vd. NPC variant thêm MapProp).
    private static GameObject SourcePrefab(GameObject go, HashSet<GameObject> known)
    {
        for (var o = PrefabUtility.GetCorrespondingObjectFromSource(go); o; o = PrefabUtility.GetCorrespondingObjectFromSource(o))
            if (known.Contains(o)) return o;
        return null;
    }

    // xoá mọi bản sao của prefab trên map hiện hành (một lần Ctrl+Z hoàn tác)
    private void DeleteAll(GameObject prefab)
    {
        var map = FindMap();
        if (!map) return;
        var known = new HashSet<GameObject>(groups.Values.SelectMany(l => l));
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Delete " + prefab.name);
        var group = Undo.GetCurrentGroup();
        foreach (var p in map.GetComponentsInChildren<MapProp>(true).ToList())
            if (SourcePrefab(p.gameObject, known) == prefab)
                Undo.DestroyObjectImmediate(p.gameObject);
        Undo.CollapseUndoOperations(group);
        SceneView.RepaintAll();
    }

    // lọc theo màu phe: prefab tên "<Loại>_<Màu>"; prefab không có màu luôn hiện
    private List<GameObject> Filtered(List<GameObject> list)
    {
        if (faction == 0) return list;
        var color = TinySwordsPropBuilder.Factions[faction - 1];
        return list.Where(p => p.name.EndsWith("_" + color) || !TinySwordsPropBuilder.Factions.Any(f => p.name.EndsWith("_" + f))).ToList();
    }

    // map hiện hành: trong scene hoặc trong Prefab Mode (mở prefab TinySwordsMap ra sửa)
    private static GameObject FindMap()
    {
        var manager = UnityEditor.SceneManagement.StageUtility.GetCurrentStageHandle().FindComponentOfType<ElevationManager>();
        return manager ? manager.gameObject : null;
    }

    private static Vector3 MouseWorld(Vector2 mouse)
    {
        var ray = HandleUtility.GUIPointToWorldRay(mouse);
        var plane = new Plane(Vector3.forward, Vector3.zero);
        return plane.Raycast(ray, out var d) ? ray.GetPoint(d) : ray.origin;
    }

    // tầng tại vị trí: tầng cao nhất có mặt cỏ ở ô đó; ô vách thuộc tầng dưới; không có đất -> nước
    private static string ResolveContainerName(GameObject map, Vector3 pos, MapProp.Placement kind, out bool valid)
    {
        valid = map;
        if (kind == MapProp.Placement.Sky) return "Clouds";
        if (!map) return "chưa có map (ElevationManager)";

        var level = -1;
        for (var k = MaxLevel; k >= 1 && level < 0; k--)
        {
            if (HasTile(map, $"L{k}_Ground", pos)) level = k;
            else if (HasTile(map, $"L{k}_Cliff", pos)) level = k - 1;
        }
        if (level < 0 && HasTile(map, "L0_Ground", pos)) level = 0;

        if (kind == MapProp.Placement.Water)
        {
            valid = level < 0;
            return "Props_Water";
        }
        valid = level >= 0;
        return valid ? $"Props_L{level}" : "Props_Water";
    }

    private static bool HasTile(GameObject map, string tilemapName, Vector3 pos)
    {
        var t = map.transform.Find(tilemapName);
        if (!t) return false;
        var tilemap = t.GetComponent<Tilemap>();
        return tilemap && tilemap.HasTile(tilemap.WorldToCell(pos));
    }

    private static Transform EnsureContainer(GameObject map, string name)
    {
        var props = map.transform.Find("Props");
        if (!props)
        {
            props = new GameObject("Props").transform;
            Undo.RegisterCreatedObjectUndo(props.gameObject, "Create Props");
            props.SetParent(map.transform, false);
        }
        var c = props.Find(name);
        if (c) return c;
        c = new GameObject(name).transform;
        Undo.RegisterCreatedObjectUndo(c.gameObject, "Create Props Container");
        c.SetParent(props, false);
        return c;
    }
}
