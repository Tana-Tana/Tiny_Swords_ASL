using System.Linq;
using NUnit.Framework;
using SignQuest.Game.Editor;

namespace SignQuest.Game.Tests
{
    /// <summary>The real chapter content passes the validator (needs the AssetDatabase: Unity's Test Runner only).</summary>
    [Category("NeedsUnity")]
    public sealed class ContentValidatorUnityTests
    {
        [Test]
        public void RealContent_NoErrors()
        {
            var errors = ContentValidator.Validate(ContentValidatorMenu.Snapshot()).Where(i => i.Level == IssueLevel.Error).ToList();
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }
    }
}
