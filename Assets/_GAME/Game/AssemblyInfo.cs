using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("SignQuest.Game.Tests.Editor")]
[assembly: InternalsVisibleTo("SignQuest.Game.Editor")]

namespace SignQuest.Game
{
    /// <summary>Marker type for this assembly (tests and reflection lookups).</summary>
    public static class GameAssembly
    {
    }
}
