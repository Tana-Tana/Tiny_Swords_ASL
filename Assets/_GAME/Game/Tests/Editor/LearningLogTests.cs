using System;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using SignQuest.UI;

namespace SignQuest.Game.Tests
{
    public sealed class LearningLogTests
    {
        private static readonly DateTime Time = new DateTime(2026, 11, 13, 9, 30, 5, 123);

        [Test]
        public void Line_HasAllKeysAndEscapesQuotes()
        {
            var a = new SignAttempt
            {
                Result = AttemptResult.Wrong, Seen = "O",
                Score = new SignScoreResult { Score = 31, Confidence = 0.35f, Stability = 0.42f, Speed = 0.5f },
            };
            string line = LearningLog.Line(Time, "attempt", "Bà \"Vú\"", "M01", "npc", "C", SignKind.Letter, a);
            Assert.AreEqual(
                "{\"time\":\"2026-11-13T09:30:05.123\",\"type\":\"attempt\",\"place\":\"Bà \\\"Vú\\\"\",\"quest\":\"M01\"," +
                "\"source\":\"npc\",\"target\":\"C\",\"kind\":\"letter\",\"result\":\"wrong\",\"seen\":\"O\"," +
                "\"score\":31,\"confidence\":0.35,\"stability\":0.42,\"speed\":0.5}", line);
        }

        [Test]
        public void Line_OmitsScoreWhenNull()
        {
            string line = LearningLog.Line(Time, "learned", "Làng", "M01", "lesson", "HELLO", SignKind.Word, null);
            Assert.AreEqual(
                "{\"time\":\"2026-11-13T09:30:05.123\",\"type\":\"learned\",\"place\":\"Làng\",\"quest\":\"M01\"," +
                "\"source\":\"lesson\",\"target\":\"HELLO\",\"kind\":\"word\"}", line);
        }

        [Test]
        public void Line_NumbersUseInvariantCulture()
        {
            var old = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("vi-VN");
                var a = new SignAttempt { Result = AttemptResult.Ok, Seen = "B", Score = new SignScoreResult { Score = 90, Confidence = 0.5f } };
                StringAssert.Contains("\"confidence\":0.5,", LearningLog.Line(Time, "attempt", "", "", "", "B", SignKind.Letter, a));
            }
            finally
            {
                CultureInfo.CurrentCulture = old;
            }
        }

        [Test]
        public void Attach_AppendsLearnedAndAttemptLines()
        {
            string path = Path.Combine(Path.GetTempPath(), "sq_log_" + Guid.NewGuid().ToString("N"), "learning_log.jsonl");
            try
            {
                var log = new LearningLog(path, _ => { });
                var p = new PlayerProgress(PlayerProgressTests.Catalog());
                log.Attach(p, () => "M02", () => "npc");
                p.Add("NO");
                p.Record("NO", PlayerProgressTests.Ok(77));
                log.Report("NO", "YES");
                var lines = File.ReadAllLines(path);
                Assert.AreEqual(3, lines.Length);
                StringAssert.Contains("\"type\":\"learned\"", lines[0]);
                StringAssert.Contains("\"quest\":\"M02\"", lines[1]);
                StringAssert.Contains("\"score\":77", lines[1]);
                StringAssert.Contains("\"type\":\"report\"", lines[2]);
                StringAssert.Contains("\"seen\":\"YES\"", lines[2]);

                new LearningLog(path, _ => { }).Report("NO", "HELLO"); // a later run appends to the same file
                Assert.AreEqual(4, File.ReadAllLines(path).Length);
            }
            finally
            {
                var dir = Path.GetDirectoryName(path);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }
    }
}
