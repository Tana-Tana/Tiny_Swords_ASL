using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using L = SignQuest.Game.Editor.Chapter01Layout;

namespace SignQuest.Game.Editor
{
    /// <summary>
    /// Tools/SignQuest/Map/Place Chapter Content On Map: moves every interactable of the content scene to a sensible cell
    /// of Map.unity with <see cref="SpotPlanner"/> (standable ground with room around, chests apart, everything reachable
    /// from Pim's spawn), applies the in-pack visuals (<see cref="Chapter01Visuals"/>) and writes a report with the new
    /// positions, to copy into <see cref="Chapter01Layout"/>.
    /// </summary>
    public static class Chapter01MapLayout
    {
        public const string MapPath = "Assets/_GAME/Scenes/Map.unity";
        public const string ReportPath = "Temp/SignQuest_MapLayout.txt";

        /// <summary>Where the dungeon's own walks start (it is reached by teleport).</summary>
        private const int DungeonLevel = L.DungeonArrivalLevel;

        [MenuItem("Tools/SignQuest/Map/Place Chapter Content On Map")]
        public static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var content = EditorSceneManager.OpenScene(Chapter01ContentBuilder.ScenePath, OpenSceneMode.Single);
            var map = EditorSceneManager.OpenScene(MapPath, OpenSceneMode.Additive);
            try
            {
                Physics2D.SyncTransforms();
                MoveSpawn(map);
                var grid = MapWalkGrid.Load(map);
                var world = content.GetRootGameObjects().First(g => g.name == "Chapter01").transform;
                var planner = new SpotPlanner(grid);
                planner.Reserve(SpawnClearing());
                // Buildings last, off the walks to everything else (the dungeon tower once stood across the M02 way).
                var requests = Requests(grid.Spawn);
                var antechamber = requests.First(r => r.Name == "CuaRuneTienSanh");
                var results = planner.PlanAll(requests.Where(r => r.Shape != SpotShape.Building && r != antechamber));
                planner.MarkRoutes();
                results.AddRange(planner.PlanAll(requests.Where(r => r.Shape == SpotShape.Building)));
                // The rune door is the dungeon's antechamber: beside the tower, wherever the tower ended up.
                var tower = results.FirstOrDefault(r => r.Request.Name == "CuaHam" && r.Found);
                if (tower != null) antechamber.Anchor = tower.Position + new Vector2(2.5f, -1f);
                results.Add(planner.Place(antechamber));
                foreach (var r in results.Where(r => r.Found && r.Request.Shape != SpotShape.Fixed))
                {
                    var t = world.Find(r.Request.Name);
                    if (t == null) continue;
                    Undo.RecordObject(t, "Place on map");
                    t.position = new Vector3(r.Position.x, r.Position.y, 0f);
                }
                Chapter01Visuals.Apply(world);
                File.WriteAllText(ReportPath, Report(results));
                EditorSceneManager.MarkSceneDirty(content);
                EditorSceneManager.SaveScene(content);
                int bad = results.Count(r => !r.Found);
                Debug.Log($"[Game] Map layout: {results.Count - bad}/{results.Count} spots placed" +
                          (bad > 0 ? $", {bad} need a hand: " + string.Join(", ", results.Where(r => !r.Found).Select(r => r.Request.Name)) : "") +
                          $". Report: {ReportPath}");
            }
            finally
            {
                EditorSceneManager.CloseScene(map, true);
            }
        }

        /// <summary>Puts Map.unity's Player (where a new game starts) on <see cref="Chapter01Layout.Spawn"/> and saves the map.</summary>
        private static void MoveSpawn(Scene map)
        {
            var player = map.GetRootGameObjects().FirstOrDefault(g => g.name == "Player");
            if (player == null || Vector2.Distance(player.transform.position, L.Spawn) < 0.01f) return;
            Undo.RecordObject(player.transform, "Move spawn");
            player.transform.position = new Vector3(L.Spawn.x, L.Spawn.y, player.transform.position.z);
            EditorSceneManager.MarkSceneDirty(map);
            EditorSceneManager.SaveScene(map);
            Debug.Log($"[Game] Pim's spawn moved to {L.Spawn} (Map.unity saved)");
        }

        /// <summary>The square around the spawn that no spot may take.</summary>
        public static IEnumerable<Vector2Int> SpawnClearing()
        {
            var c = new Vector2Int(Mathf.FloorToInt(L.Spawn.x), Mathf.FloorToInt(L.Spawn.y));
            for (int dy = -L.SpawnClearRadius; dy <= L.SpawnClearRadius; dy++)
            for (int dx = -L.SpawnClearRadius; dx <= L.SpawnClearRadius; dx++)
                yield return new Vector2Int(c.x + dx, c.y + dy);
        }

        /// <summary>The chapter's spots in placement order: map-bound doors first, then the story, nearest to Bà Vú first.</summary>
        public static List<SpotRequest> Requests(Vector2 spawn)
        {
            var list = new List<SpotRequest>();
            void Add(string name, Vector3 anchor, SpotShape shape = SpotShape.Character, int w = 1, int h = 1, int baseRows = 0)
                => list.Add(new SpotRequest(name, anchor, shape)
                {
                    From = spawn, FromLevel = 0, Footprint = new Vector2Int(w, h), BaseRows = baseRows,
                });

            // Doors of buildings drawn on the map: checked, never moved.
            Add("TramLuyenTap", L.Station, SpotShape.Fixed);
            Add("HocVien", L.Academy, SpotShape.Fixed);
            // Chương 0, village.
            Add("BaVu", L.Nanny);
            Add("BangChu", L.AlphabetBoard, SpotShape.Prop);
            Add("RuongTapSu", L.TrainingChest, SpotShape.Chest);
            Add("DanLang1", L.Villager1);
            Add("DanLang2", L.Villager2);
            Add("DanLang3", L.Villager3);
            Add("OngLao", L.OldMan);
            Add("DenGhiNho", L.Shrine, SpotShape.Building, 3, 5, 2); // Monastery: drawn 3 × 5, base 2 rows
            Add("RuongChu", L.LetterChest, SpotShape.Chest);
            Add("TruongLang", L.Chief);
            Add("GoblinLac", L.StrayGoblin);
            Add("CuaHam", L.DungeonDoor, SpotShape.Building, 3, 4, 1); // Tower: drawn 2 × 4, base 1 row
            Add("CuaRuneTienSanh", L.AntechamberDoor, SpotShape.Prop);
            for (int i = 0; i < L.ReviewChests.Length; i++) Add("RuongOn" + (i + 1), L.ReviewChests[i], SpotShape.Chest);
            // Castle.
            Add("LinhGac", L.Guard);
            Add("QuanChuLe", L.Herald);
            Add("PhapSuLam", L.Mage);
            // Outskirts.
            Add("BaVuBiVay", L.NannyBesieged);
            Add("Goblin1", L.Goblin1);
            Add("Goblin2", L.Goblin2);
            Add("GoblinLangThang", L.WanderingGoblin);
            // Đảo Nhỏ: no way there on foot yet.
            list.Add(new SpotRequest("RuongAn", L.HiddenChest, SpotShape.Chest) { SkipReach = true });
            // Hầm D1: walks start where the dungeon door puts Pim.
            void Dungeon(string name, Vector3 anchor, SpotShape shape = SpotShape.Character) =>
                list.Add(new SpotRequest(name, anchor, shape) { From = L.DungeonArrival, FromLevel = DungeonLevel });
            Dungeon("CongVeLang", L.WayBack, SpotShape.Prop);
            Dungeon("CuaRune", L.RuneDoor, SpotShape.Prop);
            Dungeon("PhongCapAT", L.PairRoom, SpotShape.Prop);
            Dungeon("AnDat", L.EarthSeal, SpotShape.Chest);
            Dungeon("BoRe", L.RootBug);
            return list;
        }

        private static string Report(List<SpotResult> results)
        {
            var sb = new StringBuilder("name | found | position | level | moved | problem\n");
            foreach (var r in results)
                sb.AppendLine($"{r.Request.Name} | {r.Found} | ({r.Position.x:0.0#}, {r.Position.y:0.0#}) | {r.Level} | {r.Moved:0.0} | {r.Problem}");
            return sb.ToString();
        }
    }

    /// <summary>
    /// The chapter's in-pack visuals (Tiny Swords): the shrine is a Monastery, the dungeon entrance a black Tower, Bà Vú's
    /// letter board a wood panel; HeroEditor humans scaled like the other NPCs; world labels over their object. Idempotent.
    /// </summary>
    public static class Chapter01Visuals
    {
        public const string ShrineBuilding = "Assets/_GAME/Prefabs/Environment/Monastery/Monastery_Blue.prefab";
        public const string DungeonBuilding = "Assets/_GAME/Prefabs/Environment/Tower/Tower_Black.prefab";
        public const string BoardSprite = "Assets/Tiny Swords/UI Elements/Wood Table/WoodTable.png";
        /// <summary>The scale of the NPC prefabs (Gwen, Maokai, Ryze) and goblins.</summary>
        public const float CharacterScale = 0.75f;
        private static readonly string[] Humans = { "LinhGac", "OngLao", "TruongLang" };

        public static void Apply(Transform world)
        {
            Building(world, "DenGhiNho", ShrineBuilding);
            Building(world, "CuaHam", DungeonBuilding);
            Board(world, "BangChu");
            foreach (var name in Humans)
            {
                var t = world.Find(name);
                if (t != null) t.localScale = Vector3.one * CharacterScale;
            }
            var shrine = world.Find("DenGhiNho");
            var respawn = shrine != null ? shrine.Find("Respawn") : null;
            if (respawn != null) respawn.localPosition = new Vector3(0f, -1.5f, 0f); // in front of the door
            // Coming back from the dungeon lands in front of its door.
            var door = world.Find("CuaHam");
            var back = world.Find("Points/VeLang_Arrival");
            if (door != null && back != null) back.position = door.position + Vector3.down * 1.5f;
            Label(world, "ShrineSign", "DenGhiNho");
            Label(world, "DungeonSign", "CuaHam");
            Label(world, "BoardSign", "BangChu");
        }

        // The interaction point stays at the door (the object's position); the building stands just north of it.
        private static void Building(Transform world, string name, string prefabPath)
        {
            var spot = world.Find(name);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (spot == null || prefab == null) return;
            spot.localScale = Vector3.one;
            if (spot.TryGetComponent<SpriteRenderer>(out var old)) Object.DestroyImmediate(old);
            var building = spot.Find("Building");
            if (building == null)
            {
                building = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, spot)).transform;
                building.name = "Building";
            }
            building.localPosition = new Vector3(0f, 0.5f, 0f);
        }

        private static void Board(Transform world, string name)
        {
            var spot = world.Find(name);
            var sprite = AssetDatabase.LoadAllAssetsAtPath(BoardSprite).OfType<Sprite>().FirstOrDefault();
            if (spot == null || sprite == null || !spot.TryGetComponent<SpriteRenderer>(out var renderer)) return;
            renderer.sprite = sprite;
            spot.localScale = Vector3.one * 0.3f; // 5 units of wood panel → 1.5
        }

        /// <summary>Gap between the top of the art and the label's bottom edge (world units).</summary>
        private const float LabelGap = 0.15f;

        // The label sits just above the drawn art: its top is read from the sprites' tight meshes (the opaque pixels),
        // not from the sprite rects, whose transparent margins left the label floating high above the tower.
        private static void Label(Transform world, string label, string over)
        {
            var target = world.Find(over);
            var labels = world.Find("Labels");
            var t = labels != null ? labels.Find(label) : null;
            var wl = t != null ? t.GetComponent<WorldLabel>() : null;
            if (target == null || wl == null) return;
            float top = float.MinValue;
            foreach (var r in target.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (r.sprite == null) continue;
                foreach (var v in r.sprite.vertices) top = Mathf.Max(top, r.transform.TransformPoint(v).y);
            }
            if (top == float.MinValue) top = target.position.y + 1f;
            var so = new SerializedObject(wl);
            so.FindProperty("worldPosition").vector3Value = new Vector3(target.position.x, top + LabelGap, 0f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
