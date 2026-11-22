using System.Collections.Generic;
using System.Linq;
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

        public override IEnumerable<SignRef> SignRefs() => DialogueSigns(dialogue);

        public override IEnumerable<string> RaisedEvents() => base.RaisedEvents().Concat(DialogueEvents(dialogue));

        public override void Restore(GameContext ctx) => UpdateVisibility(ctx);

        /// <summary>An NPC stands on the map only from its quest step (Bà Vú besieged appears at M07).</summary>
        public override void UpdateVisibility(GameContext ctx) => gameObject.SetActive(QuestReady(ctx));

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
