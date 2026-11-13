using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>An NPC: plays its conversation; the first full conversation raises the event.</summary>
    public sealed class NpcSpot : Interactable
    {
        [SerializeField] private DialogueAsset dialogue;

        public DialogueAsset Dialogue
        {
            get => dialogue;
            set => dialogue = value;
        }

        protected override string Source => "npc";

        private string MetFlag => "met:" + (string.IsNullOrEmpty(EventId) ? DisplayName : EventId);

        protected override void Run(GameContext ctx, GameFlows flows)
        {
            if (dialogue == null)
            {
                Debug.LogWarning($"[Game] {name} has no dialogue", this);
                return;
            }
            bool first = !ctx.Progress.Flags.Contains(MetFlag);
            var data = dialogue.ToData();
            if (!first && data.AfterFirstTime != null) data = data.AfterFirstTime;
            flows.Dialogue.Run(data, first, completed =>
            {
                if (!completed) return;
                ctx.Progress.Flags.Add(MetFlag);
                ctx.Events.Raise(EventId);
                ctx.RefreshHud();
            });
        }
    }
}
