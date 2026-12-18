using System.Collections.Generic;
using System.Linq;
using System;
using SignQuest.UI;
using UnityEngine;
using SignQuest.Audio;

namespace SignQuest.Game
{
    public enum DoorMode
    {
        /// <summary>Sign every sign of the sequence in order (rune door: F then OPEN).</summary>
        Sequence,
        /// <summary>A riddle with answer cards; only the right card opens it (pair room: A or T?).</summary>
        Choices,
    }

    /// <summary>A door in a dungeon, opened by signing. Shows up from its quest step like any interactable.</summary>
    public sealed class DoorSpot : Interactable
    {
        [SerializeField] private DoorMode mode;
        [SerializeField] private SignSequence signs = new SignSequence { Signs = new[] { "OPEN" } };
        [Tooltip("Choices: câu đố + thẻ trả lời; thẻ đúng kết thúc hội thoại, thẻ sai quay lại dòng đó")]
        [SerializeField] private DialogueAsset riddle;
        [Tooltip("Vật cản biến mất khi mở (trống = chính object này)")]
        [SerializeField] private GameObject blocker;
        [SerializeField] private Sprite picture;
        [SerializeField] private string sub = "Hầm D1";

        protected override string Source => "door";

        public override IEnumerable<SignRef> SignRefs() =>
            mode == DoorMode.Choices ? DialogueSigns(riddle) : GateSpot.SequenceRefs(signs);

        public override IEnumerable<string> RaisedEvents() =>
            mode == DoorMode.Choices ? base.RaisedEvents().Concat(DialogueEvents(riddle)) : base.RaisedEvents();

        public DoorMode Mode => mode;
        public SignSequence Signs => signs;
        public DialogueAsset Riddle => riddle;

        public void SetupDoor(DoorMode doorMode, string[] sequence, DialogueAsset riddleAsset, Sprite doorPicture, string subtitle)
        {
            mode = doorMode;
            signs = new SignSequence { Signs = sequence ?? new string[0] };
            riddle = riddleAsset;
            picture = doorPicture;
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
            Action open = () =>
            {
                ctx.Progress.Flags.Add(DoneFlag(EventId));
                Sound.Play(SoundKeys.WorldDoor);
                Toast.Show(DisplayName + " mở!");
                ctx.Events.Raise(EventId);
                Blocker.SetActive(false);
                ctx.RefreshHud();
            };
            if (mode == DoorMode.Choices)
            {
                if (riddle == null)
                {
                    Debug.LogWarning($"[Game] {name}: Choices door without a riddle", this);
                    return;
                }
                flows.Dialogue.Run(riddle.ToData(), false, completed =>
                {
                    if (completed) open();
                });
                return;
            }
            OpenBySequence(ctx, flows, signs, DisplayName, sub, picture, open);
        }

        /// <summary>One encounter with a lock per sign of the sequence, signed in order; unlearned signs are taught first.</summary>
        internal static void OpenBySequence(GameContext ctx, GameFlows flows, SignSequence sequence, string name, string sub,
            Sprite picture, Action onOpen)
        {
            var seq = sequence.Resolve(ctx.Catalog);
            if (seq.Count == 0)
            {
                Debug.LogWarning($"[Game] {name}: no usable sign in its sequence");
                Toast.Show(name + " chưa mở được (ký hiệu đang tắt)");
                return;
            }
            flows.Encounter.Run(new EncounterRequest
            {
                Kind = EncounterKind.Chest,
                Name = name,
                Sub = sub,
                Picture = picture,
                Locks = seq.Count,
                Reward = seq.Count > 1 ? $"ký lần lượt: {string.Join(" → ", seq)}" : "",
                NextSign = turn => turn < seq.Count
                    ? new SignPick(seq[turn], seq.Count > 1 ? $"KHOÁ {turn + 1}/{seq.Count}" : "KHOÁ BẰNG KÝ HIỆU", !ctx.Progress.Contains(seq[turn]))
                    : default,
                Done = opened =>
                {
                    if (opened) onOpen();
                },
            });
        }
    }
}
