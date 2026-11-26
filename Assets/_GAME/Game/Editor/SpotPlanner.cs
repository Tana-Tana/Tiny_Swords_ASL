using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SignQuest.Game.Editor
{
    /// <summary>What the planner needs to know about the map: which cells a character can stand on, per height level.</summary>
    public interface IWalkGrid
    {
        /// <summary>Highest level with ground at <paramref name="cell"/>; -1 is water.</summary>
        int TopLevel(Vector2Int cell);

        /// <summary>A character on <paramref name="level"/> can stand here (ground on top, no wall, no house or tree).</summary>
        bool Standable(Vector2Int cell, int level);

        /// <summary>A walker on <paramref name="level"/> can pass through (also true on stairs, which join two levels).</summary>
        bool Walkable(Vector2Int cell, int level);

        /// <summary>Where a jump from <paramref name="cell"/> on <paramref name="level"/> lands (up or down a cliff), if anywhere.</summary>
        IEnumerable<(Vector2Int cell, int level)> Jumps(Vector2Int cell, int level);
    }

    public enum SpotShape
    {
        /// <summary>A character: one cell, room to walk around it.</summary>
        Character,
        /// <summary>A chest or a small prop: one cell, room around it, chests kept apart.</summary>
        Chest,
        /// <summary>A small prop (board, rune stone).</summary>
        Prop,
        /// <summary>A building: <see cref="SpotRequest.Footprint"/> cells north of the spot, the spot is its door.</summary>
        Building,
        /// <summary>Already tied to the map (a door of a map building): only checked, never moved.</summary>
        Fixed,
    }

    public sealed class SpotRequest
    {
        public string Name;
        public Vector2 Anchor;
        public SpotShape Shape = SpotShape.Character;
        /// <summary>Buildings: width × height in cells, standing north of the door cell.</summary>
        public Vector2Int Footprint = Vector2Int.one;
        /// <summary>
        /// Buildings: how many of the <see cref="Footprint"/> rows are the base, which must stand on grass and blocks
        /// walking; the rows above are only drawn (they may cover a cliff) but must still keep off the walking routes.
        /// 0 = every row is base.
        /// </summary>
        public int BaseRows;
        /// <summary>Where the walk starts (Pim's spawn, a dungeon's arrival point) and on which level.</summary>
        public Vector2 From;
        public int FromLevel;
        /// <summary>Do not check that the spot can be walked to (an island reached by boat later).</summary>
        public bool SkipReach;

        public SpotRequest(string name, Vector2 anchor, SpotShape shape = SpotShape.Character)
        {
            Name = name;
            Anchor = anchor;
            Shape = shape;
        }
    }

    public sealed class SpotResult
    {
        public SpotRequest Request;
        public bool Found;
        public Vector2Int Cell;
        public int Level;
        /// <summary>The spot's world position: the cell center.</summary>
        public Vector2 Position => new Vector2(Cell.x + 0.5f, Cell.y + 0.5f);
        public float Moved => Found ? Vector2.Distance(Position, Request.Anchor) : 0f;
        public string Problem;
    }

    /// <summary>
    /// Places interactables on the map near where the story wants them: on standable ground with room around (no water,
    /// no cliff, no house), chests apart from each other, everything apart from everything, and each one reachable on
    /// foot from its start without cutting off the ones placed before it. Spots are placed in the order given, each at the
    /// nearest valid cell to its anchor.
    /// </summary>
    public sealed class SpotPlanner
    {
        public const float MinGap = 2.5f;
        public const float ChestGap = 4f;
        public const float BuildingGap = 3f;
        public const int SearchRadius = 12;

        private readonly IWalkGrid _grid;
        private readonly HashSet<Vector2Int> _occupied = new HashSet<Vector2Int>();
        private readonly List<SpotResult> _placed = new List<SpotResult>();

        public SpotPlanner(IWalkGrid grid) => _grid = grid;

        private readonly HashSet<Vector2Int> _reserved = new HashSet<Vector2Int>();

        public IReadOnlyList<SpotResult> Placed => _placed;

        /// <summary>Keeps cells free of spots (still walkable): Pim's spawn clearing.</summary>
        public void Reserve(IEnumerable<Vector2Int> cells)
        {
            foreach (var c in cells) _reserved.Add(c);
        }

        private readonly HashSet<Vector2Int> _routes = new HashSet<Vector2Int>();

        /// <summary>Cells on the walking routes: buildings placed after <see cref="MarkRoutes"/> keep off them.</summary>
        public IReadOnlyCollection<Vector2Int> Routes => _routes;

        /// <summary>
        /// Remembers the shortest walk from each placed spot's start to it (the way a player follows the quest arrow), so
        /// a building placed afterwards never stands across it, even where a detour would still exist.
        /// </summary>
        public void MarkRoutes()
        {
            foreach (var p in _placed.Where(p => !p.Request.SkipReach))
                foreach (var c in Path(p.Request.From, p.Request.FromLevel, p.Cell, p.Level))
                    _routes.Add(c);
        }

        /// <summary>The cells of a shortest walk to a cell next to <paramref name="target"/> (empty when there is none).</summary>
        public List<Vector2Int> Path(Vector2 from, int fromLevel, Vector2Int target, int targetLevel)
        {
            var start = (new Vector2Int(Mathf.FloorToInt(from.x), Mathf.FloorToInt(from.y)), fromLevel);
            var goals = new HashSet<(Vector2Int, int)>();
            foreach (var d in Dirs)
                if (_grid.Walkable(target + d, targetLevel)) goals.Add((target + d, targetLevel));
            var parent = new Dictionary<(Vector2Int, int), (Vector2Int, int)> { [start] = start };
            var queue = new Queue<(Vector2Int cell, int level)>();
            queue.Enqueue(start);
            while (queue.Count > 0 && parent.Count < 200000)
            {
                var node = queue.Dequeue();
                if (goals.Contains(node))
                {
                    var path = new List<Vector2Int>();
                    for (var n = node; ; n = parent[n])
                    {
                        path.Add(n.Item1);
                        if (n.Equals(start)) break;
                    }
                    path.Reverse();
                    return path;
                }
                var next = Dirs.Select(d => (node.cell + d, node.level)).Where(n => !_occupied.Contains(n.Item1) && _grid.Walkable(n.Item1, n.level))
                    .Concat(_grid.Jumps(node.cell, node.level).Where(j => !_occupied.Contains(j.cell)));
                foreach (var n in next)
                    if (!parent.ContainsKey(n))
                    {
                        parent[n] = node;
                        queue.Enqueue(n);
                    }
            }
            return new List<Vector2Int>();
        }

        public List<SpotResult> PlanAll(IEnumerable<SpotRequest> requests) => requests.Select(Place).ToList();

        public SpotResult Place(SpotRequest request)
        {
            var anchor = new Vector2Int(Mathf.FloorToInt(request.Anchor.x), Mathf.FloorToInt(request.Anchor.y));
            var result = new SpotResult { Request = request };
            int radius = request.Shape == SpotShape.Fixed ? 0 : SearchRadius;
            foreach (var cell in Ring(anchor, radius))
            {
                int level = _grid.TopLevel(cell);
                if (level < 0 || !Fits(request, cell, level)) continue;
                if (request.Shape != SpotShape.Fixed && !FarEnough(request, cell)) continue;
                var cells = Footprint(request, cell).ToList();
                foreach (var c in cells) _occupied.Add(c);
                if (request.SkipReach || (Reachable(request.From, request.FromLevel, cell, level) && StillReachable()))
                {
                    result.Found = true;
                    result.Cell = cell;
                    result.Level = level;
                    _placed.Add(result);
                    return result;
                }
                foreach (var c in cells) _occupied.Remove(c);
            }
            result.Problem = request.Shape == SpotShape.Fixed
                ? "chỗ cố định không đứng được hoặc không đi tới được"
                : $"không có ô hợp lệ trong bán kính {SearchRadius}";
            if (request.Shape == SpotShape.Fixed)
            {
                // Still record it, so later spots keep away from it.
                result.Cell = anchor;
                result.Level = Math.Max(0, _grid.TopLevel(anchor));
                foreach (var c in Footprint(request, anchor)) _occupied.Add(c);
            }
            return result;
        }

        /// <summary>Cells around <paramref name="center"/>, nearest first (ties broken south-first: in front of houses).</summary>
        public static IEnumerable<Vector2Int> Ring(Vector2Int center, int radius)
        {
            var cells = new List<Vector2Int>();
            for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
                cells.Add(new Vector2Int(center.x + dx, center.y + dy));
            return cells.OrderBy(c => (c - center).sqrMagnitude).ThenBy(c => c.y).ThenBy(c => c.x);
        }

        /// <summary>
        /// The cells a spot takes: its own, plus a building's base north of the door (<paramref name="drawn"/>: every row
        /// the building is drawn over, base and roof).
        /// </summary>
        public static IEnumerable<Vector2Int> Footprint(SpotRequest r, Vector2Int cell, bool drawn = false)
        {
            yield return cell;
            if (r.Shape != SpotShape.Building) yield break;
            int half = r.Footprint.x / 2;
            int rows = drawn || r.BaseRows <= 0 ? r.Footprint.y : Math.Min(r.BaseRows, r.Footprint.y);
            for (int y = 1; y <= rows; y++)
            for (int x = -half; x <= half; x++)
                yield return new Vector2Int(cell.x + x, cell.y + y);
        }

        private bool Fits(SpotRequest r, Vector2Int cell, int level)
        {
            // A door of a map building sits against its walls: one free side to stand on is enough.
            if (r.Shape == SpotShape.Fixed) return Dirs.Any(d => _grid.Walkable(cell + d, level));
            if (Footprint(r, cell).Any(_reserved.Contains)) return false;
            // Room around: every neighbour standable too, so the spot never sits against water, a cliff or a wall.
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                var c = new Vector2Int(cell.x + dx, cell.y + dy);
                if (!_grid.Standable(c, level) || (c != cell && _occupied.Contains(c))) return false;
            }
            if (r.Shape != SpotShape.Building) return true;
            // A building: its walls on standable ground, and two free cells in front of the door.
            foreach (var c in Footprint(r, cell))
                if (!_grid.Standable(c, level) || _occupied.Contains(c)) return false;
            // Off the walking routes, roof included, with one cell of grass between it and the way (the door may face one).
            foreach (var c in Footprint(r, cell, drawn: true).Where(c => c != cell))
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (_routes.Contains(new Vector2Int(c.x + dx, c.y + dy))) return false;
            var front = new Vector2Int(cell.x, cell.y - 2);
            return _grid.Standable(front, level) && !_occupied.Contains(front);
        }

        private bool FarEnough(SpotRequest r, Vector2Int cell)
        {
            var at = new Vector2(cell.x + 0.5f, cell.y + 0.5f);
            foreach (var p in _placed)
            {
                float gap = MinGap;
                if (r.Shape == SpotShape.Chest && p.Request.Shape == SpotShape.Chest) gap = ChestGap;
                if (r.Shape == SpotShape.Building || p.Request.Shape == SpotShape.Building) gap = BuildingGap;
                if (Vector2.Distance(at, p.Position) < gap) return false;
            }
            return true;
        }

        /// <summary>Every spot placed so far can still be walked to from its own start.</summary>
        private bool StillReachable() =>
            _placed.Where(p => !p.Request.SkipReach).All(p => Reachable(p.Request.From, p.Request.FromLevel, p.Cell, p.Level));

        /// <summary>A walk from (<paramref name="from"/>, level) ends next to <paramref name="target"/> (any of its 4 sides).</summary>
        public bool Reachable(Vector2 from, int fromLevel, Vector2Int target, int targetLevel)
        {
            var start = new Vector2Int(Mathf.FloorToInt(from.x), Mathf.FloorToInt(from.y));
            var goals = new HashSet<(Vector2Int, int)>();
            foreach (var d in Dirs)
            {
                var c = target + d;
                if (!_occupied.Contains(c) && _grid.Walkable(c, targetLevel)) goals.Add((c, targetLevel));
            }
            if (goals.Count == 0) return false;
            var seen = new HashSet<(Vector2Int, int)> { (start, fromLevel) };
            var queue = new Queue<(Vector2Int cell, int level)>();
            queue.Enqueue((start, fromLevel));
            const int limit = 200000;
            while (queue.Count > 0 && seen.Count < limit)
            {
                var (cell, level) = queue.Dequeue();
                if (goals.Contains((cell, level))) return true;
                foreach (var d in Dirs)
                {
                    var next = (cell + d, level);
                    if (!_occupied.Contains(next.Item1) && _grid.Walkable(next.Item1, level) && seen.Add(next)) queue.Enqueue(next);
                }
                foreach (var jump in _grid.Jumps(cell, level))
                    if (!_occupied.Contains(jump.cell) && seen.Add(jump)) queue.Enqueue(jump);
            }
            return false;
        }

        private static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
    }
}
