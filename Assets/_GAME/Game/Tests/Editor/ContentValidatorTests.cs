using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SignQuest.UI;
using UnityEngine;

namespace SignQuest.Game.Tests
{
    public sealed class ContentValidatorTests
    {
        private static SignCatalog Catalog() => new SignCatalog(new[]
        {
            SignCatalogTests.Sign("HELLO"), SignCatalogTests.Sign("OPEN"), SignCatalogTests.Sign("YES"),
            SignCatalogTests.Sign("HUNGRY", enabled: false), SignCatalogTests.Sign("B", SignKind.Letter),
        });

        private static QuestData Quest(string id, string next, params string[] completeOn)
        {
            var q = new QuestData { Id = id, NextId = next, Title = id };
            foreach (var on in completeOn) q.Steps.Add(new QuestStepDef { Text = on, CompleteOn = on });
            return q;
        }

        private static SpotInfo Spot(string name, string eventId, Vector2 at, params SignRef[] signs) => new SpotInfo
        {
            Name = name, Type = "NpcSpot", EventId = eventId, Position = at, Signs = signs.ToList(),
            Raises = new List<string> { eventId },
        };

        private static readonly RegionData Village = new RegionData { Id = "lang-khoi-dau", Name = "Làng" };

        private static ContentSnapshot Clean() => new ContentSnapshot
        {
            Catalog = Catalog(),
            Quests = new List<QuestData>
            {
                Quest("M01", "M02", "talk:ba-vu"),
                Quest("M02", null, "open:ruong", "learn:B", "book:open", "enter:lang-khoi-dau"),
            },
            Spots = new List<SpotInfo>
            {
                Spot("BaVu", "talk:ba-vu", new Vector2(22, -7), new SignRef("HELLO"), new SignRef("HUNGRY", "YES")),
                Spot("Ruong", "open:ruong", new Vector2(17, -9), new SignRef("OPEN")),
            },
            Areas = new List<(RegionData, Rect)> { (Village, Rect.MinMaxRect(9, -17, 30, 6)) },
        };

        private static List<ContentIssue> Errors(ContentSnapshot s) =>
            ContentValidator.Validate(s).Where(i => i.Level == IssueLevel.Error).ToList();

        [Test]
        public void CleanContent_NoIssues()
        {
            CollectionAssert.IsEmpty(ContentValidator.Validate(Clean()));
        }

        [Test]
        public void UnusableSignNoFallback_Error()
        {
            var s = Clean();
            s.Spots[0].Signs.Add(new SignRef("HUNGRY"));
            var errors = Errors(s);
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("HUNGRY", errors[0].Message);
            Assert.AreEqual("BaVu", errors[0].Where);
        }

        [Test]
        public void OptionalPoolSign_Warning()
        {
            var s = Clean();
            s.Spots[1].Signs.Add(new SignRef("HUNGRY", optional: true));
            var issues = ContentValidator.Validate(s);
            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(IssueLevel.Warning, issues[0].Level);
        }

        [Test]
        public void CompleteOnNobodyRaises_Error()
        {
            var s = Clean();
            s.Quests[1].Steps.Add(new QuestStepDef { Text = "x", CompleteOn = "defeat:goblin-9" });
            s.Quests[1].Steps.Add(new QuestStepDef { Text = "y", CompleteOn = "" });
            Assert.AreEqual(2, Errors(s).Count);
        }

        [Test]
        public void LearnEventOfUsableSign_Ok()
        {
            var s = Clean();
            s.Quests[1].Steps.Add(new QuestStepDef { Text = "x", CompleteOn = "learn:HUNGRY" });
            Assert.AreEqual(1, Errors(s).Count); // HUNGRY is off: nobody can learn it
        }

        [Test]
        public void DuplicateEventId_Error()
        {
            var s = Clean();
            s.Spots.Add(Spot("BaVu2", "talk:ba-vu", new Vector2(20, -8)));
            var errors = Errors(s);
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("talk:ba-vu", errors[0].Message);
        }

        [Test]
        public void QuestCycle_Error()
        {
            var s = Clean();
            s.Quests[1].NextId = "M01";
            Assert.AreEqual(1, Errors(s).Count(e => e.Message.Contains("vòng")));
            s.Quests.Add(Quest("M01", null, "talk:ba-vu"));
            Assert.IsTrue(Errors(s).Any(e => e.Message.Contains("trùng")));
        }

        [Test]
        public void SpotOutsideRegions_Warning()
        {
            var s = Clean();
            s.Spots[1].Position = new Vector2(60, -40);
            s.Destinations.Add(new Vector2(-50, 0));
            var issues = ContentValidator.Validate(s);
            Assert.AreEqual(2, issues.Count(i => i.Level == IssueLevel.Warning));
            CollectionAssert.IsEmpty(Errors(s));
        }
    }
}
