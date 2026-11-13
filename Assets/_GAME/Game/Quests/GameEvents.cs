using System;

namespace SignQuest.Game
{
    /// <summary>
    /// What happened in the world, as short ids ("talk:ba-vu", "open:ruong-tap-su", "learn:B"). Interactables and
    /// flows raise them; the quest log listens. One instance per play session.
    /// </summary>
    public sealed class GameEvents
    {
        public event Action<string> Raised;

        public void Raise(string id)
        {
            if (!string.IsNullOrWhiteSpace(id)) Raised?.Invoke(id.Trim());
        }
    }
}
