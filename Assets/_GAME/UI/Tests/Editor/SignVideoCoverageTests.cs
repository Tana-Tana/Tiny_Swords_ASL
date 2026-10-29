using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SignQuest.UI.Tests
{
    /// <summary>
    /// The built <see cref="SignVideoLibrary"/> asset has a video for every sign the recognizer knows
    /// (run "Tools/SignQuest/UI/Build Sign Video Library" first).
    /// </summary>
    public sealed class SignVideoCoverageTests
    {
        private const string WordLabelsPath = "ASLServer~/models/words_v4/labels.json";

        private SignVideoLibrary _library;

        [SetUp]
        public void SetUp()
        {
            _library = AssetDatabase.LoadAssetAtPath<SignVideoLibrary>(SignVideoLibrary.AssetPath);
            Assert.IsNotNull(_library, SignVideoLibrary.AssetPath + " missing: run the Build Sign Video Library menu");
        }

        [Serializable]
        private sealed class WordLabels
        {
            public List<string> labels;
        }

        [Test]
        public void EveryWordLabelHasClip()
        {
            var labels = JsonUtility.FromJson<WordLabels>(File.ReadAllText(WordLabelsPath)).labels;
            labels.Remove("NONE");
            Assert.AreEqual(100, labels.Count);
            var missing = labels.FindAll(l => _library.Find(l)?.Clip == null);
            CollectionAssert.IsEmpty(missing);
        }

        [Test]
        public void EveryLetterAtoZHasClip()
        {
            var missing = new List<string>();
            for (char c = 'A'; c <= 'Z'; c++)
                if (_library.Find(c.ToString())?.Clip == null) missing.Add(c.ToString());
            CollectionAssert.IsEmpty(missing);
        }

        [Test]
        public void KindsMatchFolders()
        {
            foreach (var entry in _library.Entries)
            {
                string path = AssetDatabase.GetAssetPath(entry.Clip);
                var expected = path.Contains("/Letters/") ? SignKind.Letter : SignKind.Word;
                Assert.AreEqual(expected, entry.Kind, entry.Glyph);
            }
        }
    }
}
