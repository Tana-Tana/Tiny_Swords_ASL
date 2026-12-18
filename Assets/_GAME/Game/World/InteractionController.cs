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
        private Interactable[] _everything = new Interactable[0];
        private Interactable _near;

        /// <summary>The interactables shown right now.</summary>
        public Interactable[] All => _everything.Where(i => i != null && i.isActiveAndEnabled).ToArray();

        public void Init(GameContext ctx, GameFlows flows, Transform player)
        {
            _ctx = ctx;
            _flows = flows;
            _player = player;
            Rescan();
            ctx.Quests.Changed += RefreshVisibility;
        }

        private void OnDestroy()
        {
            if (_ctx != null) _ctx.Quests.Changed -= RefreshVisibility;
        }

        /// <summary>A new quest step: characters of that step appear, ones of an earlier step may leave.</summary>
        public void RefreshVisibility()
        {
            foreach (var i in _everything)
                if (i != null) i.UpdateVisibility(_ctx);
        }

        /// <summary>
        /// Finds every interactable (after a scene loads, or on a new play day) and restores its saved state. Hidden
        /// ones are included, so a daily monster beaten yesterday can come back.
        /// </summary>
        public void Rescan()
        {
            var found = FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (_ctx != null)
                foreach (var i in found)
                    i.Restore(_ctx);
            _everything = found;
        }

        /// <summary>Every interactable of the loaded content, hidden ones too (shrine summary: chests opened).</summary>
        public Interactable[] Everything => _everything;

        /// <summary>The available interactable that raises <paramref name="eventId"/>, for the quest arrow.</summary>
        public Interactable Find(string eventId) =>
            string.IsNullOrEmpty(eventId) || _ctx == null
                ? null
                : _everything.FirstOrDefault(i => i != null && i.EventId == eventId && i.IsAvailable(_ctx));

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
            foreach (var spot in _everything)
            {
                if (spot == null || !spot.IsAvailable(_ctx) || spot.PromptBlocked) continue;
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
