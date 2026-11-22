using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>
    /// Version of a content scene's layout, so the content builder applies each upgrade once and never again over
    /// positions tuned by hand.
    /// </summary>
    public sealed class ContentVersion : MonoBehaviour
    {
        public int Version = 1;
    }
}
