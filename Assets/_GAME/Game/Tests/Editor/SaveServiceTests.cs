using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace SignQuest.Game.Tests
{
    public sealed class SaveServiceTests
    {
        private string _dir;
        private readonly List<string> _warnings = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "sq_save_tests_" + System.Guid.NewGuid().ToString("N"));
            _warnings.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private SaveService Service() => new SaveService(Path.Combine(_dir, "save.json"), _warnings.Add);

        [Test]
        public void SaveThenLoad_RoundTrips()
        {
            var p = new PlayerProgress(PlayerProgressTests.Catalog()) { Coins = 7 };
            p.Add("HELLO");
            Service().Save(p);
            Service().Save(p); // overwriting an existing save works too
            Assert.IsTrue(Service().TryLoad(PlayerProgressTests.Catalog(), out var back));
            Assert.AreEqual(7, back.Coins);
            Assert.IsTrue(back.Contains("HELLO"));
            Assert.IsFalse(File.Exists(Path.Combine(_dir, "save.json.tmp")));
        }

        [Test]
        public void TryLoad_MissingFile_ReturnsFalseQuietly()
        {
            Assert.IsFalse(Service().TryLoad(PlayerProgressTests.Catalog(), out var p));
            Assert.IsNull(p);
            CollectionAssert.IsEmpty(_warnings);
        }

        [Test]
        public void TryLoad_CorruptFile_ReturnsFalse()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(Path.Combine(_dir, "save.json"), "{not json");
            Assert.IsFalse(Service().TryLoad(PlayerProgressTests.Catalog(), out _));
            Assert.AreEqual(1, _warnings.Count);
        }

        [Test]
        public void TryLoad_EmptyFile_ReturnsFalse()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(Path.Combine(_dir, "save.json"), "");
            Assert.IsFalse(Service().TryLoad(PlayerProgressTests.Catalog(), out _));
            Assert.AreEqual(1, _warnings.Count);
        }

        [Test]
        public void TryLoad_OtherVersion_ReturnsFalse()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(Path.Combine(_dir, "save.json"), "{\"Version\": 99}");
            Assert.IsFalse(Service().TryLoad(PlayerProgressTests.Catalog(), out _));
        }

        [Test]
        public void Delete_RemovesSave()
        {
            Service().Save(new PlayerProgress(PlayerProgressTests.Catalog()));
            Service().Delete();
            Assert.IsFalse(Service().TryLoad(PlayerProgressTests.Catalog(), out _));
        }

        [Test]
        public void Save_DirectoryIsAFile_ReturnsFalse()
        {
            Directory.CreateDirectory(_dir);
            string blocker = Path.Combine(_dir, "notadir");
            File.WriteAllText(blocker, "x");
            var service = new SaveService(Path.Combine(blocker, "save.json"), _warnings.Add);
            bool saved = service.Save(new PlayerProgress(PlayerProgressTests.Catalog()));
            Assert.IsFalse(saved);
            Assert.AreEqual(1, _warnings.Count);
        }
    }
}
