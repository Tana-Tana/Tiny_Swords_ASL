using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>
    /// How the next <see cref="Game"/> load starts, read once in <c>Game.Start</c> (<see cref="Game.Next"/>). A stage tool
    /// (the demo layer) fills it before the scene starts; the game itself never depends on who did.
    /// </summary>
    public sealed class GameStart
    {
        /// <summary>Start from this instead of the save file (written only when the player saves at a shrine).</summary>
        public SaveData Progress;
        /// <summary>Save file name under <see cref="Game.DataDirectory"/>; null = the file of the current session.</summary>
        public string SaveFile;
        /// <summary>Put Pim at <see cref="Position"/> on height level <see cref="Level"/> once the map is loaded.</summary>
        public bool HasPosition;
        public Vector3 Position;
        public int Level;
        /// <summary>Forced sign picks (demo only); null = the rules decide.</summary>
        public ISignQueueOverride QueueOverride;
        /// <summary>What this start is ("Cảnh 4 · S1 · Sau M03"), for whoever made it.</summary>
        public string Label;
    }
}
