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
        [Tooltip("Ẩn khi có cờ này (ví dụ defeated:goblin-1)")]
        [SerializeField] private string hiddenWhenFlag;
        [Tooltip("Hiện phím E trong khoảng cách này (đơn vị world)")]
        [SerializeField] private float radius = 1.6f;

        public string DisplayName => displayName;
        public string PromptAction => promptAction;
        public string EventId => eventId;
        public float Radius => radius;

        /// <summary>True when the quest has reached the step and the hiding flag is not set.</summary>
        public static bool Available(string activeFromQuest, int activeFromStep, string hiddenWhenFlag, PlayerProgress progress,
            QuestLog quests) =>
            (string.IsNullOrEmpty(hiddenWhenFlag) || !progress.Flags.Contains(hiddenWhenFlag)) &&
            quests.HasReached(activeFromQuest, activeFromStep);

        public bool IsAvailable(GameContext ctx) =>
            isActiveAndEnabled && Available(activeFromQuest, activeFromStep, hiddenWhenFlag, ctx.Progress, ctx.Quests);

        public void Interact(GameContext ctx, GameFlows flows)
        {
            ctx.Progress.Place = displayName;
            ctx.Source = Source;
            Run(ctx, flows);
        }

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
