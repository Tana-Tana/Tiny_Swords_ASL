using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace SignQuest.Game.Editor
{
    /// <summary>
    /// <see cref="IWalkGrid"/> read from Map.unity with the game's own rules (ElevationManager): a cell is standable on
    /// level k when L{k}_Ground is the top ground there, Collision_L{k} has no tile and no higher cliff covers it; houses,
    /// trees and rocks (non-trigger colliders under Props_L{k}) block their cells on that level. Levels join where Pim
    /// can jump down a ledge or climb a wall (the map has no stairs: ElevationManager.climbWalls).
    /// </summary>
    public sealed class MapWalkGrid : IWalkGrid
    {
        public const int Levels = 5;

        private readonly Tilemap[] _ground = new Tilemap[Levels];
        private readonly Tilemap[] _cliff = new Tilemap[Levels];
        private readonly Tilemap[] _collision = new Tilemap[Levels];
        private readonly HashSet<(Vector2Int, int)> _props = new HashSet<(Vector2Int, int)>();

        /// <summary>Pim's start on the map and its level.</summary>
        public Vector2 Spawn { get; private set; }

        public static MapWalkGrid Load(Scene map)
        {
            var grid = new MapWalkGrid();
            Transform root = null;
            foreach (var go in map.GetRootGameObjects())
            {
                if (go.name == "TinySwordsMap") root = go.transform;
                if (go.name == "Player") grid.Spawn = go.transform.position;
            }
            if (root == null) throw new System.InvalidOperationException("Map.unity has no TinySwordsMap");
            for (int k = 0; k < Levels; k++)
            {
                grid._ground[k] = Tile(root, $"L{k}_Ground");
                grid._cliff[k] = Tile(root, $"L{k}_Cliff");
                grid._collision[k] = Tile(root, $"Collision/Collision_L{k}");
            }
            for (int k = 0; k < Levels; k++)
            {
                var props = root.Find($"Props_L{k}");
                if (props == null) continue;
                foreach (var col in props.GetComponentsInChildren<Collider2D>(true))
                    if (!col.isTrigger && col.enabled) grid.MarkProp(col, k);
            }
            return grid;
        }

        private static Tilemap Tile(Transform root, string path)
        {
            var t = root.Find(path);
            return t != null ? t.GetComponent<Tilemap>() : null;
        }

        // A cell is blocked when the collider covers its center or most of it (5 sample points, 3 or more inside).
        private void MarkProp(Collider2D col, int level)
        {
            var b = col.bounds;
            for (int y = Mathf.FloorToInt(b.min.y); y <= Mathf.FloorToInt(b.max.y); y++)
            for (int x = Mathf.FloorToInt(b.min.x); x <= Mathf.FloorToInt(b.max.x); x++)
            {
                var c = new Vector2(x + 0.5f, y + 0.5f);
                int inside = 0;
                foreach (var o in Samples)
                    if (col.OverlapPoint(c + o)) inside++;
                if (col.OverlapPoint(c) || inside >= 3) _props.Add((new Vector2Int(x, y), level));
            }
        }

        private static readonly Vector2[] Samples =
            { new Vector2(-0.3f, -0.3f), new Vector2(0.3f, -0.3f), new Vector2(-0.3f, 0.3f), new Vector2(0.3f, 0.3f) };

        private static bool Has(Tilemap map, Vector2Int c) => map != null && map.HasTile(new Vector3Int(c.x, c.y, 0));

        public int TopLevel(Vector2Int cell)
        {
            for (int k = Levels - 1; k >= 0; k--)
                if (Has(_ground[k], cell)) return k;
            return -1;
        }

        public bool Standable(Vector2Int cell, int level)
        {
            if (level < 0 || level >= Levels || TopLevel(cell) != level || Has(_collision[level], cell)) return false;
            for (int m = level + 1; m < Levels; m++)
                if (Has(_cliff[m], cell)) return false;
            return !_props.Contains((cell, level));
        }

        public bool Walkable(Vector2Int cell, int level) =>
            level >= 0 && level < Levels && TopLevel(cell) == level && !Has(_collision[level], cell) && !_props.Contains((cell, level));

        /// <summary>
        /// ElevationManager.Resolve for one cell (climbWalls on): down off a ledge (south: over the cliff cell, landing at its
        /// foot), up onto the next level (north: over one cliff cell). The landing must be landable and free of props.
        /// </summary>
        public IEnumerable<(Vector2Int cell, int level)> Jumps(Vector2Int s, int k)
        {
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                bool south = d == Vector2Int.down, north = d == Vector2Int.up, sideways = d.x != 0;
                if (k >= 1 && Has(_ground[k], s) && !Has(_ground[k], s + d))
                {
                    bool wall = Wall(k, s + d);
                    if (south ? wall : sideways || !Has(_cliff[k], s + d))
                    {
                        var land = south ? s + d * 2 : wall ? s + d + Vector2Int.down : s + d;
                        int level = TopLevel(land);
                        if (level >= 0 && level < k && Landable(land, level)) yield return (land, level);
                    }
                }
                if (k + 1 >= Levels) continue;
                bool upperWall = Wall(k + 1, s + d);
                if (north && !upperWall) continue;
                var up = north ? s + d * 2 : sideways && upperWall ? s + d + Vector2Int.up : s + d;
                if (TopLevel(up) == k + 1 && Landable(up, k + 1)) yield return (up, k + 1);
            }
        }

        private bool Wall(int j, Vector2Int c) => Has(_cliff[j], c) && !IsStair(_cliff[j], c);

        private bool Landable(Vector2Int c, int j)
        {
            if (Has(_collision[j], c) || _props.Contains((c, j))) return false;
            for (int m = j + 1; m < Levels; m++)
                if (Has(_cliff[m], c)) return false;
            return true;
        }

        // Stair slope tiles: "Tilemap_color{n}_{32|33|38|39}" (as ElevationManager.IsStair).
        private static bool IsStair(Tilemap map, Vector2Int c)
        {
            var tile = map != null ? map.GetTile(new Vector3Int(c.x, c.y, 0)) : null;
            if (tile == null) return false;
            var name = tile.name;
            return name.EndsWith("_32") || name.EndsWith("_33") || name.EndsWith("_38") || name.EndsWith("_39");
        }
    }
}
