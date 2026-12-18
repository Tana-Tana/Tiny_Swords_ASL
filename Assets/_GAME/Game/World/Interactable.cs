using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>
    /// Something on the map the player walks up to and presses E at. Set up in the Inspector: name, prompt, the event
    /// it raises for quests, and from which quest step it shows up.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        [Tooltip("Tên trong lời nhắc và popup: \"Bà Vú\"")]
        [SerializeField] private string displayName = "Bà Vú";
        [Tooltip("Lời nhắc sau phím E: \"Nói chuyện với Bà Vú\"")]
        [SerializeField] private string promptAction = "Nói chuyện";
        [Tooltip("Event phát ra khi xong (quest dùng để chuyển bước, mũi tên dùng để chỉ đường): talk:ba-vu")]
        [SerializeField] private string eventId;
        [Header("Chỉ hiện khi")]
        [Tooltip("Quest đã tới (trống = luôn hiện)")]
        [SerializeField] private string activeFromQuest;
        [SerializeField] private int activeFromStep;
        [Tooltip("Ẩn khi có cờ này (ví dụ done:defeat:goblin-1)")]
        [SerializeField] private string hiddenWhenFlag;
        [Tooltip("Hiện phím E trong khoảng cách này (đơn vị world)")]
        [SerializeField] private float radius = 1.6f;
        [Tooltip("Nhân vật có SortingGroup (prefab HeroEditor để order 200): đưa về layer Default / order 0 để sắp theo " +
                 "trục Y cùng Pim và các prop của map (như MapProp), thay vì luôn vẽ đè lên Pim")]
        [SerializeField] private bool sortWithActors = true;

        /// <summary>The layer Pim, map props and characters share, sorted along Y (ElevationManager.ActorLayer).</summary>
        public const string ActorLayer = "Default";

        protected virtual void Awake()
        {
            if (!sortWithActors || !TryGetComponent<UnityEngine.Rendering.SortingGroup>(out var group)) return;
            group.sortingLayerName = ActorLayer;
            group.sortingOrder = 0;
        }

        public string DisplayName => displayName;
        public string PromptAction => promptAction;
        public string EventId => eventId;
        public float Radius => radius;

        /// <summary>True when the quest has reached the step and the hiding flag is not set.</summary>
        public static bool Available(string activeFromQuest, int activeFromStep, string hiddenWhenFlag, PlayerProgress progress,
            QuestLog quests) =>
            (string.IsNullOrEmpty(hiddenWhenFlag) || !progress.Flags.Contains(hiddenWhenFlag)) &&
            quests.HasReached(activeFromQuest, activeFromStep);

        public bool IsAvailable(GameContext ctx) => isActiveAndEnabled && QuestReady(ctx);

        /// <summary>Available but not right now (a monster mid-swing): no E prompt, E does nothing, the quest arrow stays.</summary>
        public virtual bool PromptBlocked => false;

        /// <summary>The quest has reached this object's step and no hiding flag is set (whether or not it is shown).</summary>
        public bool QuestReady(GameContext ctx) =>
            Available(activeFromQuest, activeFromStep, hiddenWhenFlag, ctx.Progress, ctx.Quests);

        /// <summary>
        /// Shows or hides the object for the current quest step. Scenery (chests, doors, stones) stays visible; characters
        /// (NPCs, monsters) override this to appear only from their step, so the world does not show people and
        /// monsters the player cannot talk to or fight yet.
        /// </summary>
        public virtual void UpdateVisibility(GameContext ctx)
        {
        }

        public void Interact(GameContext ctx, GameFlows flows)
        {
            ctx.Progress.Place = displayName;
            ctx.Source = Source;
            Run(ctx, flows);
        }

        /// <summary>The save flag of a finished object: "done:open:ruong-tap-su".</summary>
        public static string DoneFlag(string eventId) => "done:" + eventId;

        /// <summary>
        /// When the object is already done (<paramref name="doneFlag"/> set) its event is raised again, so a quest step
        /// still waiting for it (saved between the flag and the event, or a quest replayed) moves on. Raising twice is
        /// harmless: only the current step's event advances a quest. True when the object was done.
        /// </summary>
        public static bool ReplayIfDone(GameContext ctx, string doneFlag, string eventId)
        {
            if (string.IsNullOrEmpty(doneFlag) || !ctx.Progress.Flags.Contains(doneFlag)) return false;
            ctx.Events.Raise(eventId);
            return true;
        }

        /// <summary>Puts the object in its saved state (opened chest, beaten monster) after loading.</summary>
        public virtual void Restore(GameContext ctx)
        {
        }

        // ---- content validation (Tools/SignQuest/Validate Content) ----

        /// <summary>The signs this object may ask, for the validator.</summary>
        public virtual IEnumerable<SignRef> SignRefs() => Enumerable.Empty<SignRef>();

        /// <summary>Every event this object can raise (its own, and its dialogue's choices).</summary>
        public virtual IEnumerable<string> RaisedEvents()
        {
            if (!string.IsNullOrEmpty(eventId)) yield return eventId;
        }

        public SpotInfo Describe() => new SpotInfo
        {
            Name = name, Type = GetType().Name, EventId = eventId, Position = transform.position,
            Signs = SignRefs().ToList(), Raises = RaisedEvents().ToList(),
        };

        /// <summary>The answer cards of a conversation (and its later-visit talk).</summary>
        protected static IEnumerable<SignRef> DialogueSigns(DialogueAsset dialogue)
        {
            var data = dialogue != null ? dialogue.ToData() : null;
            for (int depth = 0; data != null && depth < 3; depth++, data = data.AfterFirstTime)
                foreach (var line in data.Lines)
                foreach (var c in line.Choices ?? new List<DialogueChoice>())
                {
                    yield return new SignRef(c.Sign, c.FallbackSign);
                    if (!string.IsNullOrEmpty(c.HintSign)) yield return new SignRef(c.HintSign, null, optional: true);
                }
        }

        /// <summary>The events a conversation's answer cards raise.</summary>
        protected static IEnumerable<string> DialogueEvents(DialogueAsset dialogue)
        {
            var data = dialogue != null ? dialogue.ToData() : null;
            for (int depth = 0; data != null && depth < 3; depth++, data = data.AfterFirstTime)
                foreach (var line in data.Lines)
                foreach (var c in line.Choices ?? new List<DialogueChoice>())
                    if (!string.IsNullOrEmpty(c.RaiseEvent)) yield return c.RaiseEvent;
        }

        /// <summary>"npc", "chest", "monster", "station": stamped on the learning log.</summary>
        protected abstract string Source { get; }

        protected abstract void Run(GameContext ctx, GameFlows flows);

        /// <summary>Editor builders set the fields of a new interactable.</summary>
        public void Setup(string name, string prompt, string eventIdValue, float radiusValue = 1.6f,
            string fromQuest = null, int fromStep = 0, string hiddenFlag = null)
        {
            displayName = name;
            promptAction = prompt;
            eventId = eventIdValue;
            radius = radiusValue;
            activeFromQuest = fromQuest;
            activeFromStep = fromStep;
            hiddenWhenFlag = hiddenFlag;
        }
    }
}
