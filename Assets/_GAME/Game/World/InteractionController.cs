using System.Linq;
using SignQuest.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.Game
{
    /// <summary>Shows the E prompt over the nearest available interactable and runs it on E.</summary>
    public sealed class InteractionController : MonoBehaviour
    {
        [SerializeField] private KeyPrompt keyPrompt;

        private GameContext _ctx;
        private GameFlows _flows;
        private Transform _player;
        private Interactable[] _all = new Interactable[0];
        private Interactable _near;

        public Interactable[] All => _all;

        public void Init(GameContext ctx, GameFlows flows, Transform player)
        {
            _ctx = ctx;
            _flows = flows;
            _player = player;
            Rescan();
        }

        /// <summary>Finds every interactable (after a scene loads) and restores its saved state.</summary>
        public void Rescan()
        {
            _all = FindObjectsByType<Interactable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            if (_ctx == null) return;
            foreach (var i in _all) i.Restore(_ctx);
            _all = _all.Where(i => i != null && i.isActiveAndEnabled).ToArray();
        }

        /// <summary>The available interactable that raises <paramref name="eventId"/>, for the quest arrow.</summary>
        public Interactable Find(string eventId) =>
            string.IsNullOrEmpty(eventId) || _ctx == null
                ? null
                : _all.FirstOrDefault(i => i != null && i.EventId == eventId && i.IsAvailable(_ctx));

        private void Update()
        {
            if (_ctx == null || _player == null) return;
            if (GameplayInput.Blocked)
            {
                SetNear(null);
                return;
            }
            Interactable best = null;
            float bestDistance = float.MaxValue;
            foreach (var spot in _all)
            {
                if (spot == null || !spot.IsAvailable(_ctx)) continue;
                float d = Vector2.Distance(spot.transform.position, _player.position);
                if (d > spot.Radius || d >= bestDistance) continue;
                best = spot;
                bestDistance = d;
            }
            SetNear(best);
            var keyboard = Keyboard.current;
            if (_near != null && keyboard != null && keyboard.eKey.wasPressedThisFrame) _near.Interact(_ctx, _flows);
        }

        private void SetNear(Interactable spot)
        {
            if (spot == _near) return;
            _near = spot;
            if (spot == null) keyPrompt.Hide();
            else keyPrompt.Show(spot.transform, "E", spot.PromptAction);
        }
    }
}
