using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SignQuest.Game.Editor;
using UnityEngine;

namespace SignQuest.Game.Tests
{
    public sealed class SpotPlannerTests
    {
        /// <summary>A one-level map from text rows (top row first, y counted from the bottom): '.' grass, '~' water, '#' wall.</summary>
        private sealed class TextGrid : IWalkGrid
        {
            private readonly string[] _rows;
            public TextGrid(params string[] rows) => _rows = rows;

            private char At(Vector2Int c)
            {
                int row = _rows.Length - 1 - c.y;
                return row < 0 || row >= _rows.Length || c.x < 0 || c.x >= _rows[row].Length ? '~' : _rows[row][c.x];
            }

            public int TopLevel(Vector2Int c) => At(c) == '~' ? -1 : 0;
            public bool Standable(Vector2Int c, int level) => level == 0 && At(c) == '.';
            public bool Walkable(Vector2Int c, int level) => Standable(c, level);
            public IEnumerable<(Vector2Int cell, int level)> Jumps(Vector2Int c, int level) => Enumerable.Empty<(Vector2Int, int)>();
        }

        private static SpotRequest Req(string name, float x, float y, SpotShape shape = SpotShape.Character) =>
            new SpotRequest(name, new Vector2(x, y), shape) { From = new Vector2(1.5f, 1.5f), FromLevel = 0 };

        [Test]
        public void AnchorInWater_MovesToNearestGrassWithRoomAround()
        {
            var grid = new TextGrid(
                "........~~",
                "........~~",
                "........~~",
                "........~~",
                "........~~");
            var r = new SpotPlanner(grid).Place(Req("npc", 9.5f, 2.5f));
            Assert.IsTrue(r.Found);
            Assert.AreEqual(new Vector2Int(6, 2), r.Cell); // the 3×3 around it must be grass: x 5..7
        }

        [Test]
        public void Chests_KeptApart()
        {
            var grid = new TextGrid(Enumerable.Repeat(new string('.', 20), 8).ToArray());
            var planner = new SpotPlanner(grid);
            var a = planner.Place(Req("a", 5.5f, 4.5f, SpotShape.Chest));
            var b = planner.Place(Req("b", 6.5f, 4.5f, SpotShape.Chest));
            Assert.IsTrue(a.Found && b.Found);
            Assert.GreaterOrEqual(Vector2.Distance(a.Position, b.Position), SpotPlanner.ChestGap);
        }

        [Test]
        public void Reserved_CellsStayFree()
        {
            var grid = new TextGrid(Enumerable.Repeat(new string('.', 12), 8).ToArray());
            var planner = new SpotPlanner(grid);
            planner.Reserve(new[] { new Vector2Int(5, 4), new Vector2Int(6, 4) });
            var r = planner.Place(Req("npc", 5.5f, 4.5f));
            Assert.IsTrue(r.Found);
            Assert.AreNotEqual(new Vector2Int(5, 4), r.Cell);
            Assert.AreNotEqual(new Vector2Int(6, 4), r.Cell);
        }

        [Test]
        public void NeverBlocksTheOnlyWayToAnEarlierSpot()
        {
            // A corridor (row 2) to a room on the right: nothing may stand in the corridor.
            var grid = new TextGrid(
                "....#.....",
                "....#.....",
                "..........",
                "....#.....",
                "....#.....");
            var planner = new SpotPlanner(grid);
            var first = planner.Place(Req("room", 7.5f, 2.5f));
            Assert.IsTrue(first.Found);
            var second = planner.Place(Req("door", 4.5f, 2.5f, SpotShape.Prop));
            Assert.IsTrue(!second.Found || second.Cell.x != 4, "the corridor cell was taken");
            Assert.IsTrue(planner.Reachable(new Vector2(1.5f, 1.5f), 0, first.Cell, 0));
        }

        [Test]
        public void Building_KeepsOffTheWalkingRoutes()
        {
            // Start bottom-left, an NPC far right on the same row: the straight walk along row 1 is the route.
            var grid = new TextGrid(Enumerable.Repeat(new string('.', 24), 10).ToArray());
            var planner = new SpotPlanner(grid);
            Assert.IsTrue(planner.Place(Req("npc", 20.5f, 1.5f)).Found);
            planner.MarkRoutes();
            Assert.IsNotEmpty(planner.Routes);
            var tower = planner.Place(new SpotRequest("tower", new Vector2(10.5f, 0.5f), SpotShape.Building)
            {
                From = new Vector2(1.5f, 1.5f), Footprint = new Vector2Int(3, 2),
            });
            Assert.IsTrue(tower.Found);
            foreach (var c in SpotPlanner.Footprint(tower.Request, tower.Cell).Where(c => c != tower.Cell))
                Assert.IsFalse(planner.Routes.Contains(c), $"wall {c} stands on the route");
        }

        [Test]
        public void Unreachable_IsReported()
        {
            var grid = new TextGrid(
                ".....#.....",
                ".....#.....",
                ".....#.....",
                ".....#.....",
                ".....#.....");
            var r = new SpotPlanner(grid).Place(Req("island", 8.5f, 2.5f));
            Assert.IsTrue(!r.Found || r.Cell.x < 5);
        }
    }
}
