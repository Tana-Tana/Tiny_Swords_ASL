using System.Collections.Generic;
using System.Linq;
using SignQuest.UI;
using UnityEngine;
using SignQuest.Audio;

namespace SignQuest.Game
{
    /// <summary>
    /// A guard or gate on the way into a region (castle gate). Before its quest step it only says why it is closed;
    /// from then on the player signs its sequence to open it. Opening hides the blocker and raises the event. The map
    /// stays open (Pim can climb around it): what the gate guards is the quest, not the ground.
    /// </summary>
    public sealed class GateSpot : Interactable
    {
        [SerializeField] private SignSequence signs = new SignSequence { Signs = new[] { "OPEN" } };
        [Header("Mở từ")]
        [Tooltip("Quest + bước bắt đầu cho ký mở cổng")]
        [SerializeField] private string openFromQuest;
        [SerializeField] private int openFromStep;
        [Tooltip("Lời nhắc khi chưa tới bước: \"Lính gác: …\"")]
        [SerializeField] private string lockedHint = "Cổng chưa mở cho Pim.";
        [Tooltip("Vật cản biến mất khi mở (trống = chính object này)")]
        [SerializeField] private GameObject blocker;
        [SerializeField] private Sprite picture;
        [SerializeField] private string sub = "Lâu Đài Bình Minh";

        protected override string Source => "gate";

        public override IEnumerable<SignRef> SignRefs() => SequenceRefs(signs);

        /// <summary>Each sign of a sequence, with the fallback sequence's first sign as its fallback.</summary>
        internal static IEnumerable<SignRef> SequenceRefs(SignSequence sequence)
        {
            string fallback = sequence?.Fallback?.FirstOrDefault(f => !string.IsNullOrEmpty(f));
            foreach (var s in sequence?.Signs ?? new string[0])
                if (!string.IsNullOrEmpty(s)) yield return new SignRef(s, fallback);
        }

        public SignSequence Signs => signs;

        public void SetupGate(string[] sequence, string[] fallback, string fromQuest, int fromStep, string hint, string subtitle)
        {
            signs = new SignSequence { Signs = sequence, Fallback = fallback ?? new string[0] };
            openFromQuest = fromQuest;
            openFromStep = fromStep;
            lockedHint = hint;
            sub = subtitle;
        }

        private GameObject Blocker => blocker != null ? blocker : gameObject;

        public override void Restore(GameContext ctx)
        {
            if (ReplayIfDone(ctx, DoneFlag(EventId), EventId)) Blocker.SetActive(false);
        }

        protected override void Run(GameContext ctx, GameFlows flows)
        {
            if (ReplayIfDone(ctx, DoneFlag(EventId), EventId))
            {
                Blocker.SetActive(false);
                return;
            }
            if (!ctx.Quests.HasReached(openFromQuest, openFromStep))
            {
                Toast.Show(lockedHint);
                return;
            }
            DoorSpot.OpenBySequence(ctx, flows, signs, DisplayName, sub, picture, () =>
            {
                Sound.Play(SoundKeys.WorldGate);
                ctx.Progress.Flags.Add(DoneFlag(EventId));
                ctx.Events.Raise(EventId);
                Blocker.SetActive(false);
                ctx.RefreshHud();
            });
        }
    }
}
