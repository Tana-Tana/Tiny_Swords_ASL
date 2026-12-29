using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

namespace SignQuest.UI.Tests
{
    public sealed class SignVideoLibraryTests
    {
        private const string HungryPath = "Assets/_GAME/Signs/Videos/Words/HUNGRY.mp4";

        private SignVideoLibrary _library;

        [SetUp]
        public void SetUp()
        {
            _library = ScriptableObject.CreateInstance<SignVideoLibrary>();
            _library.SetEntries(new[]
            {
                new SignVideoLibrary.Entry { Glyph = "Nothing", Kind = SignKind.Letter },
                new SignVideoLibrary.Entry { Glyph = "THANK-YOU", Kind = SignKind.Word },
                new SignVideoLibrary.Entry { Glyph = "A", Kind = SignKind.Letter },
            });
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_library);

        [Test]
        public void Find_IgnoresCaseAndSpaces()
        {
            Assert.AreEqual("Nothing", _library.Find("nothing")?.Glyph);
            Assert.AreEqual("THANK-YOU", _library.Find(" thank-you ")?.Glyph);
            Assert.AreEqual("A", _library.Find("a")?.Glyph);
        }

        [Test]
        public void Find_UnknownOrEmpty_ReturnsNull()
        {
            Assert.IsNull(_library.Find("del"));
            Assert.IsNull(_library.Find(""));
            Assert.IsNull(_library.Find(null));
        }

        [Test]
        public void Fill_SetsClipFromEntry()
        {
            var clip = AssetDatabase.LoadAssetAtPath<VideoClip>(HungryPath);
            Assert.IsNotNull(clip, HungryPath + " was not imported");
            _library.SetEntries(new[] { new SignVideoLibrary.Entry { Glyph = "HUNGRY", Kind = SignKind.Word, Clip = clip } });
            var lesson = new SignLessonInfo { Glyph = "hungry" };
            _library.Fill(lesson);
            Assert.AreSame(clip, lesson.Video);
        }

        [Test]
        public void Fill_UnknownGlyph_LeavesNull()
        {
            var lesson = new SignLessonInfo { Glyph = "del" };
            _library.Fill(lesson);
            Assert.IsNull(lesson.Video);
        }

        [Test]
        public void Fill_NullLesson_DoesNotThrow() => Assert.DoesNotThrow(() => _library.Fill(null));

        [Test]
        public void SetEntries_DuplicateGlyph_LastWins()
        {
            _library.SetEntries(new[]
            {
                new SignVideoLibrary.Entry { Glyph = "A", Kind = SignKind.Word },
                new SignVideoLibrary.Entry { Glyph = "a", Kind = SignKind.Letter },
            });
            Assert.AreEqual(SignKind.Letter, _library.Find("A").Kind);
            Assert.AreEqual(1, _library.Entries.Count);
        }
    }
}
