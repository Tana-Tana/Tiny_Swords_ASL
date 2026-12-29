using System.Reflection;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>
    /// Moves Pim somewhere else on the map (dungeon door, waking at a shrine) and puts the map's collision on the
    /// right height level. The map's ElevationManager lives in Assembly-CSharp, which this assembly cannot see, so it
    /// is reached by name.
    /// </summary>
    public static class PlayerWarp
    {
        public static void To(Transform player, Vector3 position, int level)
        {
            if (player == null) return;
            position.z = player.position.z;
            player.position = position;
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.position = position;
                body.linearVelocity = Vector2.zero;
            }
            SetLevel(level);
        }

        private static void SetLevel(int level)
        {
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (behaviour == null || behaviour.GetType().Name != "ElevationManager") continue;
                var method = behaviour.GetType().GetMethod("SetLevel", BindingFlags.Public | BindingFlags.Instance);
                method?.Invoke(behaviour, new object[] { level });
                return;
            }
            Debug.LogWarning("[Game] No ElevationManager on the map: warped without changing level");
        }
    }
}
