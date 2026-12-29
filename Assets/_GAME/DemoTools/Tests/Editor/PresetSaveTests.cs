using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SignQuest.UI;

namespace SignQuest.Game.DemoTools.Tests
{
    public sealed class PresetSaveTests
    {
        internal static SignData Sign(string glyph, SignKind kind = SignKind.Word, bool enabled = true) =>
            new SignData { Glyph = glyph, Kind = kind, Meaning = glyph.ToLowerInvariant(), EnabledInGame = enabled, ModelSupported = true };

        private static SignCatalog Catalog() => new SignCatalog(new[]
        {
            Sign("HELLO"), Sign("YES"), Sign("NO"), Sign("PLEASE"), Sign("STUCK", enabled: false),
            Sign("B", SignKind.Letter), Sign("C", SignKind.Letter), Sign("O", SignKind.Letter),
        });

        private static PresetSign S(string glyph, string recent = "ooo") => new PresetSign { Glyph = glyph, Recent = recent };

        private static PresetData Data(params PresetSign[] signs) => new PresetData { Signs = signs.ToList() };

        private sealed class Node
        {
            public string Name;
            public Node Parent;
        }

        [Test]
        public void Merge_OwnSignReplacesBaseKeepsOrder()
        {
            var merged = PresetSave.Merge(new[] { Data(S("HELLO"), S("YES")), Data(S("hello", "oox"), S("NO")) });
            CollectionAssert.AreEqual(new[] { "HELLO", "YES", "NO" }, merged.Signs.Select(s => s.Glyph.ToUpperInvariant()).ToArray());
            Assert.AreEqual("oox", merged.Signs[0].Recent);
        }

        [Test]
        public void Merge_FlagsUnion_ScalarsFromLast()
        {
            var first = new PresetData { Level = 1, Title = "a", Flags = new List<string> { "a" } };
            var last = new PresetData { Level = 3, Title = "b", QuestId = "M04", QuestStep = 1, Flags = new List<string> { "A", "b" } };
            var merged = PresetSave.Merge(new[] { first, last });
            Assert.AreEqual(3, merged.Level);
            Assert.AreEqual("b", merged.Title);
            Assert.AreEqual("M04", merged.QuestId);
            Assert.AreEqual(1, merged.QuestStep);
            CollectionAssert.AreEqual(new[] { "a", "b" }, merged.Flags);
        }

        [Test]
        public void Chain_FollowsParentsOldestFirst()
        {
            var a = new Node { Name = "a" };
            var b = new Node { Name = "b", Parent = a };
            var c = new Node { Name = "c", Parent = b };
            var chain = PresetSave.Chain(c, n => n.Parent, out bool cyclic);
            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, chain.Select(n => n.Name).ToArray());
            Assert.IsFalse(cyclic);
        }

        [Test]
        public void Chain_NineScenesDeep_IsNotACycle()
        {
            Node node = null;
            for (int i = 1; i <= 9; i++) node = new Node { Name = "C" + i, Parent = node };
            var chain = PresetSave.Chain(node, n => n.Parent, out bool cyclic);
            Assert.AreEqual(9, chain.Count);
            Assert.AreEqual("C1", chain[0].Name);
            Assert.IsFalse(cyclic);
        }

        [Test]
        public void Chain_Cycle_StopsAndReports()
        {
            var a = new Node { Name = "a" };
            var b = new Node { Name = "b", Parent = a };
            a.Parent = b;
            var chain = PresetSave.Chain(a, n => n.Parent, out bool cyclic);
            Assert.AreEqual(2, chain.Count);
            Assert.IsTrue(cyclic);
        }

        [Test]
        public void ToSaveData_StatsFromRecent()
        {
            var sign = new PresetSign { Glyph = "O", Recent = "oooxxo", OlderCorrect = 2, OlderWrong = 1, ConfusedWith = "C", LastDay = 1 };
            var save = PresetSave.ToSaveData(Data(sign), Catalog(), new List<string>());
            var s = save.Signs.Single();
            Assert.AreEqual("O", s.Glyph);
            Assert.IsTrue(s.Learned);
            Assert.AreEqual(1, s.LearnedOrder);
            Assert.AreEqual(9, s.Attempts);
            Assert.AreEqual(6, s.Correct);
            Assert.AreEqual(1, s.LastAttemptDay);
            Assert.AreEqual(85, s.LastScore);
            CollectionAssert.AreEqual(new[] { 2, 2, 2, 3, 3, 2 }, s.Recent);
            CollectionAssert.AreEqual(new[] { "C" }, s.ConfusionKeys);
            CollectionAssert.AreEqual(new[] { 3 }, s.ConfusionCounts);
        }

        [Test]
        public void ToSaveData_ExpMaxFollowsLevel()
        {
            var save = PresetSave.ToSaveData(new PresetData { Level = 3, Exp = 40, Coins = 95, Day = 2 }, Catalog(), new List<string>());
            Assert.AreEqual(3, save.Level);
            Assert.AreEqual(200, save.ExpMax);
            Assert.AreEqual(40, save.Exp);
            Assert.AreEqual(95, save.Coins);
            Assert.AreEqual(2, save.Day);
            Assert.AreEqual(100, save.Hp);
            Assert.AreEqual(100, save.HpMax);
            Assert.IsNull(save.LastLoginDate);
        }

        [Test]
        public void ToSaveData_UnusableSignUsesFallback()
        {
            var warnings = new List<string>();
            var save = PresetSave.ToSaveData(Data(new PresetSign { Glyph = "STUCK", Fallback = "PLEASE", Recent = "oooo" }), Catalog(), warnings);
            CollectionAssert.AreEqual(new[] { "PLEASE" }, save.Signs.Select(s => s.Glyph).ToArray());
            Assert.IsEmpty(warnings);
        }

        [Test]
        public void ToSaveData_UnknownSignSkippedWithWarning()
        {
            var warnings = new List<string>();
            var save = PresetSave.ToSaveData(Data(S("HELLO"), S("HELO"), S("YES")), Catalog(), warnings);
            CollectionAssert.AreEqual(new[] { "HELLO", "YES" }, save.Signs.Select(s => s.Glyph).ToArray());
            CollectionAssert.AreEqual(new[] { 1, 2 }, save.Signs.Select(s => s.LearnedOrder).ToArray());
            Assert.AreEqual(1, warnings.Count);
        }

        [Test]
        public void ToSaveData_NoAttempts_NeverTried()
        {
            var s = PresetSave.ToSaveData(Data(S("HELLO", "")), Catalog(), new List<string>()).Signs.Single();
            Assert.AreEqual(0, s.Attempts);
            Assert.AreEqual(-1, s.LastAttemptDay);
            Assert.AreEqual(-1, s.LastScore);
        }

        [Test]
        public void ToSaveData_SkipTutorials_MarksTutorialIds()
        {
            var skip = PresetSave.ToSaveData(new PresetData { SkipTutorials = true }, Catalog(), new List<string>());
            CollectionAssert.AreEqual(Game.TutorialIds, skip.CoachSeen);
            var show = PresetSave.ToSaveData(new PresetData { SkipTutorials = false }, Catalog(), new List<string>());
            Assert.IsEmpty(show.CoachSeen);
        }

        [Test]
        public void ToSaveData_LoadsIntoPlayerProgress()
        {
            var data = Data(S("HELLO", "oooxxo"), S("YES", "oooo"));
            data.Day = 2;
            data.QuestId = "M08";
            data.QuestStep = 1;
            data.Flags = new List<string> { "done:open:ruong-tap-su" };
            var catalog = Catalog();
            var p = PlayerProgress.FromSave(PresetSave.ToSaveData(data, catalog, new List<string>()), catalog);
            Assert.IsTrue(p.Contains("HELLO"));
            Assert.AreEqual("HELLO", p.Weakest()[0].Glyph);
            Assert.AreEqual(2, p.Day);
            Assert.AreEqual("M08", p.QuestId);
            Assert.AreEqual(1, p.QuestStep);
            Assert.IsTrue(p.Flags.Contains("done:open:ruong-tap-su"));
        }
    }
}
