using UnityEngine;

namespace SignQuest.Demo
{
    public enum DemoSpotKind
    {
        Npc,
        Chest,
        Monster,
        Station,
    }

    /// <summary>
    /// Something on the map the player walks up to and presses E at (NPC, chest, monster, practice station).
    /// <see cref="DemoGameController"/> shows the key prompt for the nearest one and runs its popup.
    /// </summary>
    public sealed class DemoSpot : MonoBehaviour
    {
        public DemoSpotKind kind;
        [Tooltip("Name in prompts and popups: \"Bà Vú\".")]
        public string displayName = "Bà Vú";
        [Tooltip("Prompt text after the key: \"Nói chuyện với Bà Vú\".")]
        public string promptAction = "Nói chuyện";
        [Tooltip("The prompt shows within this distance of the player (world units).")]
        public float radius = 1.6f;
    }
}
