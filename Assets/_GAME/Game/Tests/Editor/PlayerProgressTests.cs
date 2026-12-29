using System.Linq;
using NUnit.Framework;
using SignQuest.UI;

namespace SignQuest.Game.Tests
{
    public sealed class PlayerProgressTests
    {
        internal static SignCatalog Catalog() => new SignCatalog(new[]
        {
            SignCatalogTests.Sign("HELLO"), SignCatalogTests.Sign("YES"), SignCatalogTests.Sign("NO"),
            SignCatalogTests.Sign("B", SignKind.Letter), SignCatalogTests.Sign("C", SignKind.Letter),
            SignCatalogTests.Sign("O", SignKind.Letter),
        });

        internal static SignAttempt Ok(int score = 80) =>
            new SignAttempt { Result = AttemptResult.Ok, Seen = "", Score = new SignScoreResult { Score = score } };

        internal static SignAttempt Wrong(string seen, int score = 30) =>
            new SignAttempt { Result = AttemptResult.Wrong, Seen = seen, Score = new SignScoreResult { Score = score } };

        [Test]
        public void Record_CountsConfusionOnlyForWrongWithRealSeen()
        {
            var p = new PlayerProgress(Catalog());
            p.Add("C");
            p.Record("C", Wrong("O"));
            p.Record("C", Wrong("?"));
            p.Record("C", Wrong("c"));
            p.Record("C", new SignAttempt { Result = AttemptResult.Uncertain, Seen = "O" });
            var s = p.Get("C");
            Assert.AreEqual(4, s.Attempts);
            Assert.AreEqual(1, s.Confusions.Count);
            Assert.AreEqual(1, s.Confusions["O"]);
            Assert.AreEqual(SignKind.Letter, s.Kind);
        }

        [Test]
        public void Recent_KeepsLast10()
        {
            var p = new PlayerProgress(Catalog());
            for (int i = 0; i < 12; i++) p.Record("HELLO", i < 2 ? Wrong("YES") : Ok());
            var s = p.Get("HELLO");
            Assert.AreEqual(10, s.Recent.Count);
            Assert.IsTrue(s.Recent.All(r => r == AttemptResult.Ok));
        }

        [Test]
        public void Record_StampsDay()
        {
            var p = new PlayerProgress(Catalog()) { Day = 3 };
            p.Record("HELLO", Ok());
            Assert.AreEqual(3, p.Get("HELLO").LastAttemptDay);
        }

        [Test]
        public void Weakest_OrdersByAccuracyThenLastMissThenAttempts()
        {
            var p = new PlayerProgress(Catalog());
            foreach (var g in new[] { "HELLO", "YES", "NO" }) p.Add(g);
            p.Record("HELLO", Ok()); p.Record("HELLO", Wrong("YES"));           // 50 %, last missed
            p.Record("YES", Wrong("NO")); p.Record("YES", Ok());                 // 50 %, last ok
            p.Record("NO", Ok()); p.Record("NO", Ok()); p.Record("NO", Ok());    // 100 %
            CollectionAssert.AreEqual(new[] { "HELLO", "YES", "NO" }, p.Weakest().Select(s => s.Glyph).ToArray());
        }

        [Test]
        public void Weakest_FiltersKindAndSkipsUnlearned()
        {
            var p = new PlayerProgress(Catalog());
            p.Add("B");
            p.Record("C", Wrong("O")); // tried, never learned
            p.Add("HELLO");
            CollectionAssert.AreEqual(new[] { "B" }, p.Weakest(SignKind.Letter).Select(s => s.Glyph).ToArray());
        }

        [Test]
        public void Reward_LevelsUpAndRaisesExpMaxBy50()
        {
            var p = new PlayerProgress(Catalog()) { Exp = 90, Hp = 40 };
            Assert.IsTrue(p.Reward(20, 3));
            Assert.AreEqual(2, p.Level);
            Assert.AreEqual(10, p.Exp);
            Assert.AreEqual(150, p.ExpMax);
            Assert.AreEqual(p.HpMax, p.Hp);
            Assert.AreEqual(3, p.Coins);
        }

        [Test]
        public void Add_FiresLearnedOnceWithPlaceAndOrder()
        {
            var p = new PlayerProgress(Catalog()) { Place = "Bà Vú" };
            int fired = 0;
            p.Learned += (glyph, s) => fired++;
            p.Add("HELLO");
            p.Add("hello");
            p.Add("YES");
            Assert.AreEqual(2, fired);
            Assert.AreEqual("Bà Vú", p.Get("HELLO").LearnedAt);
            Assert.AreEqual(2, p.Get("YES").LearnedOrder);
            Assert.IsTrue(p.Contains("hello"));
        }

        [Test]
        public void Medal_SilverAt15Correct75Percent()
        {
            var s = new SignStats { Glyph = "B", Learned = true, Attempts = 20, Correct = 15 };
            Assert.AreEqual(SignMedal.Silver, Mastery.Medal(s));
            s.Correct = 14;
            Assert.AreEqual(SignMedal.Bronze, Mastery.Medal(s));
            Assert.AreEqual(SignMedal.None, Mastery.Medal(new SignStats { Glyph = "C" }));
            Assert.AreEqual((15, 75), Mastery.NextMedalNeeds(s));
        }

        [Test]
        public void ReviewTag_NamesTopConfusion()
        {
            var s = new SignStats { Glyph = "C", Learned = true, Attempts = 4, Correct = 1 };
            s.Confusions["O"] = 2;
            Assert.AreEqual("NHẦM O", Mastery.ReviewTag(s));
            s.Confusions.Clear();
            Assert.AreEqual("HAY SAI", Mastery.ReviewTag(s));
            s.Correct = 3;
            Assert.AreEqual("", Mastery.ReviewTag(s));
        }

        [Test]
        public void Save_RoundTrip_KeepsStatsFlagsQuest()
        {
            var p = new PlayerProgress(Catalog()) { Level = 3, Exp = 12, ExpMax = 200, Hp = 70, Coins = 9, Day = 2 };
            p.Place = "Rương Tập Sự";
            p.Add("C");
            p.Record("C", Wrong("O", 31));
            p.Record("C", Ok(88));
            p.QuestId = "M03";
            p.QuestStep = 1;
            p.Flags.Add("done:open:ruong-tap-su");
            p.CoachSeen.Add("intro");
            p.RespawnId = "ba-vu";

            var back = PlayerProgress.FromSave(p.ToSave(), Catalog());
            Assert.AreEqual(3, back.Level);
            Assert.AreEqual(12, back.Exp);
            Assert.AreEqual(200, back.ExpMax);
            Assert.AreEqual(70, back.Hp);
            Assert.AreEqual(9, back.Coins);
            Assert.AreEqual(2, back.Day);
            Assert.AreEqual("M03", back.QuestId);
            Assert.AreEqual(1, back.QuestStep);
            Assert.IsTrue(back.Flags.Contains("done:open:ruong-tap-su"));
            Assert.IsTrue(back.CoachSeen.Contains("intro"));
            Assert.AreEqual("ba-vu", back.RespawnId);
            var c = back.Get("C");
            Assert.IsTrue(back.Contains("C"));
            Assert.AreEqual(2, c.Attempts);
            Assert.AreEqual(1, c.Correct);
            Assert.AreEqual(88, c.LastScore);
            Assert.AreEqual(2, c.LastAttemptDay);
            Assert.AreEqual("Rương Tập Sự", c.LearnedAt);
            Assert.AreEqual(1, c.LearnedOrder);
            CollectionAssert.AreEqual(new[] { AttemptResult.Wrong, AttemptResult.Ok }, c.Recent);
            Assert.AreEqual(1, c.Confusions["O"]);
        }

        [Test]
        public void FromSave_KeepsLearnedOrderCounting()
        {
            var p = new PlayerProgress(Catalog());
            p.Add("HELLO");
            p.Add("YES");
            var back = PlayerProgress.FromSave(p.ToSave(), Catalog());
            back.Add("NO");
            Assert.AreEqual(3, back.Get("NO").LearnedOrder);
        }

        [Test]
        public void FromSave_UnknownGlyph_KeptInBook()
        {
            var p = new PlayerProgress(Catalog());
            p.Add("HUNGRY"); // not in the catalog (turned off or dropped from the model)
            var back = PlayerProgress.FromSave(p.ToSave(), Catalog());
            Assert.IsTrue(back.Contains("HUNGRY"));
            Assert.AreEqual(SignKind.Word, back.Get("HUNGRY").Kind);
        }

        [Test]
        public void FromSave_LegacyFlags_BecomeDoneFlags()
        {
            var data = new SaveData
            {
                Flags = new System.Collections.Generic.List<string>
                {
                    "chest:open:ruong-tap-su", "defeated:defeat:goblin-1", "chest:open:x:day2", "met:talk:ba-vu",
                },
            };
            var p = PlayerProgress.FromSave(data, Catalog());
            Assert.IsTrue(p.Flags.Contains("done:open:ruong-tap-su"));
            Assert.IsTrue(p.Flags.Contains("done:defeat:goblin-1"));
            Assert.IsTrue(p.Flags.Contains("done:open:x:day2"));
            Assert.IsTrue(p.Flags.Contains("met:talk:ba-vu"));
            Assert.IsFalse(p.Flags.Contains("chest:open:ruong-tap-su"));
            Assert.IsFalse(p.Flags.Contains("defeated:defeat:goblin-1"));
        }

        [Test]
        public void FromSave_NegativeQuestStep_IsZero()
        {
            var p = PlayerProgress.FromSave(new SaveData { QuestId = "M02", QuestStep = -3 }, Catalog());
            Assert.AreEqual(0, p.QuestStep);
        }
    }
}
