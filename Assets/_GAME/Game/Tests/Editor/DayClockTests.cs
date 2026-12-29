using System;
using NUnit.Framework;

namespace SignQuest.Game.Tests
{
    public sealed class DayClockTests
    {
        private static readonly DateTime Monday = new DateTime(2026, 11, 16);

        [Test]
        public void Login_FirstTime_NoNewDay()
        {
            var p = new PlayerProgress(PlayerProgressTests.Catalog());
            Assert.IsFalse(DayClock.Login(p, Monday));
            Assert.AreEqual(0, p.Day);
            Assert.AreEqual("2026-11-16", p.LastLoginDate);
        }

        [Test]
        public void Login_NextDay_IncrementsDay()
        {
            var p = new PlayerProgress(PlayerProgressTests.Catalog()) { LastLoginDate = "2026-11-16", Day = 3 };
            Assert.IsTrue(DayClock.Login(p, Monday.AddDays(1)));
            Assert.AreEqual(4, p.Day);
            Assert.AreEqual("2026-11-17", p.LastLoginDate);
        }

        [Test]
        public void Login_SameDay_NoChange()
        {
            var p = new PlayerProgress(PlayerProgressTests.Catalog()) { LastLoginDate = "2026-11-16", Day = 3 };
            Assert.IsFalse(DayClock.Login(p, Monday.AddHours(20)));
            Assert.AreEqual(3, p.Day);
        }

        [Test]
        public void NewDay_IncrementsDay()
        {
            var p = new PlayerProgress(PlayerProgressTests.Catalog());
            p.NewDay();
            p.NewDay();
            Assert.AreEqual(2, p.Day);
        }

        [Test]
        public void Save_RoundTrip_KeepsLastLoginDate()
        {
            var p = new PlayerProgress(PlayerProgressTests.Catalog()) { LastLoginDate = "2026-11-16" };
            Assert.AreEqual("2026-11-16", PlayerProgress.FromSave(p.ToSave(), PlayerProgressTests.Catalog()).LastLoginDate);
        }
    }
}
