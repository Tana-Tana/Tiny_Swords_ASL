using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SignQuest.UI;

namespace SignQuest.Game.Tests
{
    public sealed class SignQueueTests
    {
        private sealed class Scripted : ISignQueueOverride
        {
            public readonly Queue<string> Next = new Queue<string>();

            public bool TryNext(PickContext ctx, out string glyph)
            {
                glyph = Next.Count > 0 ? Next.Dequeue() : null;
                return glyph != null;
            }
        }

        private static readonly string[] NoPool = new string[0];

        private static SignCatalog Catalog(bool oEnabled = true) => new SignCatalog(new[]
        {
            SignCatalogTests.Sign("HELLO"), SignCatalogTests.Sign("YES"), SignCatalogTests.Sign("NO"),
            SignCatalogTests.Sign("B", SignKind.Letter), SignCatalogTests.Sign("C", SignKind.Letter),
            SignCatalogTests.Sign("O", SignKind.Letter, enabled: oEnabled), SignCatalogTests.Sign("L", SignKind.Letter),
        });

        private static void Times(PlayerProgress p, string glyph, int ok, int wrong, string seen = "X")
        {
            for (int i = 0; i < wrong; i++) p.Record(glyph, PlayerProgressTests.Wrong(seen));
            for (int i = 0; i < ok; i++) p.Record(glyph, PlayerProgressTests.Ok());
        }

        [Test]
        public void Encounter_DueBeatsWeakBeatsNew()
        {
            var catalog = Catalog();
            var p = new PlayerProgress(catalog);
            p.Add("B");
            p.Add("C");
            Times(p, "B", ok: 3, wrong: 0); // day 0
            p.Day = 1;
            Times(p, "C", ok: 1, wrong: 2, seen: "O"); // day 1: C is weak, B is due
            var q = new SignQueue(p, catalog);

            var pick = q.PickEncounterSign(SignKind.Letter, new[] { "O" });
            Assert.AreEqual("B", pick.Glyph);
            Assert.AreEqual("ĐẾN HẠN", pick.Reason);

            Times(p, "B", ok: 1, wrong: 0); // B tried today: no longer due
            pick = q.PickEncounterSign(SignKind.Letter, new[] { "O" });
            Assert.AreEqual("C", pick.Glyph);
            StringAssert.StartsWith("HAY NHẦM O", pick.Reason);

            Times(p, "C", ok: 6, wrong: 0); // C now 7/9
            pick = q.PickEncounterSign(SignKind.Letter, new[] { "O" });
            Assert.AreEqual("O", pick.Glyph);
            Assert.AreEqual("CHỮ MỚI", pick.Reason);
            Assert.IsTrue(pick.IsNew);
        }

        [Test]
        public void Encounter_NeverTriedLearnedSignIsNotDue()
        {
            var catalog = Catalog();
            var p = new PlayerProgress(catalog) { Day = 5 };
            p.Add("B");
            var pick = new SignQueue(p, catalog).PickEncounterSign(SignKind.Letter, NoPool);
            Assert.AreEqual("B", pick.Glyph); // weak (never tried) → still picked, but not as due
            Assert.AreNotEqual("ĐẾN HẠN", pick.Reason);
        }

        [Test]
        public void Encounter_SkipsUnusable()
        {
            var catalog = Catalog(oEnabled: false);
            var p = new PlayerProgress(catalog);
            p.Add("B");
            Times(p, "B", ok: 5, wrong: 0);
            var pick = new SignQueue(p, catalog).PickEncounterSign(SignKind.Letter, new[] { "O", "L" });
            Assert.AreEqual("L", pick.Glyph);
        }

        [Test]
        public void Encounter_SureSignWhenNothingElse()
        {
            var catalog = Catalog();
            var p = new PlayerProgress(catalog);
            p.Add("B");
            Times(p, "B", ok: 5, wrong: 0);
            var pick = new SignQueue(p, catalog).PickEncounterSign(SignKind.Letter, NoPool);
            Assert.AreEqual("B", pick.Glyph);
            Assert.AreEqual("ÔN LẠI", pick.Reason);
        }

        [Test]
        public void Encounter_EmptyBookAndPool_ReturnsNullGlyph()
        {
            var catalog = Catalog();
            var pick = new SignQueue(new PlayerProgress(catalog), catalog).PickEncounterSign(SignKind.Letter, NoPool);
            Assert.IsNull(pick.Glyph);
        }

        [Test]
        public void Encounter_OverrideFirst()
        {
            var catalog = Catalog();
            var p = new PlayerProgress(catalog);
            p.Add("B");
            var scripted = new Scripted();
            scripted.Next.Enqueue("O");
            var q = new SignQueue(p, catalog, scripted);
            var first = q.PickEncounterSign(SignKind.Letter, NoPool);
            Assert.AreEqual("O", first.Glyph);
            Assert.IsTrue(first.IsNew);
            Assert.AreEqual("B", q.PickEncounterSign(SignKind.Letter, NoPool).Glyph);
        }

        [Test]
        public void Station_IsDeterministic()
        {
            var catalog = Catalog();
            var p = new PlayerProgress(catalog);
            foreach (var g in new[] { "HELLO", "YES", "NO", "B", "C", "L" }) p.Add(g);
            Times(p, "HELLO", 1, 2, "YES");
            Times(p, "B", 4, 0);
            var q = new SignQueue(p, catalog);
            var a = q.BuildStationPlan().Select(x => x.Glyph + "|" + x.Reason).ToList();
            var b = q.BuildStationPlan().Select(x => x.Glyph + "|" + x.Reason).ToList();
            CollectionAssert.AreEqual(a, b);
            Assert.AreEqual(5, a.Count);
            Assert.AreEqual("B", q.BuildStationPlan()[0].Glyph);
            Assert.AreEqual("HELLO", q.BuildStationPlan()[1].Glyph);
            StringAssert.StartsWith("Ôn điểm yếu · AI chọn vì hay nhầm yes", q.BuildStationPlan()[1].Reason);
            Assert.AreEqual("Kiểm tra nhanh · ẩn video, không gợi ý", q.BuildStationPlan()[4].Reason);
        }

        [Test]
        public void Station_StrongSignInWeakSlot_IsCalledReview()
        {
            var catalog = Catalog();
            var p = new PlayerProgress(catalog);
            p.Add("HELLO");
            p.Add("YES");
            Times(p, "HELLO", 4, 0);
            Times(p, "YES", 5, 0);
            var plan = new SignQueue(p, catalog).BuildStationPlan();
            Assert.AreEqual("HELLO", plan[1].Glyph);
            Assert.AreEqual("Ôn lại · đúng 4/4", plan[1].Reason);
        }

        [Test]
        public void Station_TwoSigns_FillsFiveTurns()
        {
            var catalog = Catalog();
            var p = new PlayerProgress(catalog);
            p.Add("HELLO");
            p.Add("YES");
            var plan = new SignQueue(p, catalog).BuildStationPlan();
            Assert.AreEqual(5, plan.Count);
            Assert.IsTrue(plan.All(x => x.Glyph == "HELLO" || x.Glyph == "YES"));
        }

        [Test]
        public void Station_OneSign_Empty()
        {
            var catalog = Catalog();
            var p = new PlayerProgress(catalog);
            p.Add("HELLO");
            CollectionAssert.IsEmpty(new SignQueue(p, catalog).BuildStationPlan());
        }

        [Test]
        public void Chest_Review_PicksWeakest()
        {
            var catalog = Catalog();
            var p = new PlayerProgress(catalog);
            p.Add("HELLO");
            p.Add("B");
            Times(p, "HELLO", 1, 3, "YES");
            Times(p, "B", 3, 0);
            var pick = new SignQueue(p, catalog).PickChestSign(ChestMode.Review);
            Assert.AreEqual("HELLO", pick.Glyph);
            StringAssert.StartsWith("HAY NHẦM YES", pick.Reason);
        }

        [Test]
        public void Chest_Letter_IgnoresWordsPicksSurest()
        {
            var catalog = Catalog();
            var p = new PlayerProgress(catalog);
            p.Add("HELLO");
            p.Add("B");
            p.Add("C");
            Times(p, "HELLO", 9, 0);
            Times(p, "B", 1, 1);
            Times(p, "C", 3, 0);
            var pick = new SignQueue(p, catalog).PickChestSign(ChestMode.Letter);
            Assert.AreEqual("C", pick.Glyph);
            Assert.AreEqual("CHỮ ĐÃ CHẮC", pick.Reason);
        }

        [Test]
        public void Chest_NothingLearned_NullGlyph()
        {
            var catalog = Catalog();
            Assert.IsNull(new SignQueue(new PlayerProgress(catalog), catalog).PickChestSign(ChestMode.Review).Glyph);
        }
    }
}
