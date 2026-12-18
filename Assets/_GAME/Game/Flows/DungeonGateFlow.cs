using System;
using System.Collections.Generic;
using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>
    /// Dungeon entrance warning: recommended level against Pim's, then YES (go in; signed twice when far too weak)
    /// or NO / Esc (turn back). Never a hard block.
    /// </summary>
    public sealed class DungeonGateFlow : IDisposable
    {
        private static readonly string[] Answers = { "YES", "NO" };

        private readonly GameContext _ctx;
        private readonly DungeonWarningScreen _screen;
        private readonly PopupSignLink _link;
        private DungeonWarningModel _model;
        private Action<bool> _onDone;
        private int[] _map = new int[0];

        public DungeonGateFlow(GameContext ctx, DungeonWarningScreen screen)
        {
            _ctx = ctx;
            _screen = screen;
            _link = PopupSignLink.ForScreen(screen, ctx.Input, Targets, OnAttempt, OnLive);
            screen.ChoicePicked += OnPicked;
            screen.Closed += _ => Finish(false);
        }

        /// <summary>Shows the warning; <paramref name="onDone"/> gets true when Pim goes in.</summary>
        public void Run(DungeonWarningModel model, Action<bool> onDone)
        {
            _model = model;
            _model.PlayerLevel = _ctx.Progress.Level;
            _model.YesSigned = 0;
            _onDone = onDone;
            _screen.Show(_model);
            _link.Sync();
        }

        public bool TryForce(bool correct)
        {
            if (!LessonFlow.IsTop(_screen) || _model == null) return false;
            OnAttempt(_ctx.ForcedAttempt(Answers[DungeonWarningModel.YesChoice], correct));
            return true;
        }

        public void Dispose() => _link.Dispose();

        // Only answers Pim has learned are listened for (YES and NO are taught in Chapter 0).
        private (SignKind kind, IReadOnlyList<string> targets) Targets()
        {
            if (_model == null) return (SignKind.Word, Array.Empty<string>());
            var choices = new List<SignChoiceInfo>();
            foreach (var a in Answers) choices.Add(new SignChoiceInfo { Glyph = a, Learned = _ctx.Catalog.IsUsable(a) && _ctx.Progress.Contains(a) });
            var (targets, map) = SignInputApply.Choices(choices);
            _map = map;
            return (SignKind.Word, targets);
        }

        private void OnAttempt(SignAttempt a)
        {
            if (_model == null) return;
            if (!string.IsNullOrEmpty(a.Target)) _ctx.Progress.Record(a.Target, a);
            int index = SignInputApply.ChoiceIndex(a, _map);
            SignFx.Result(SignFxResult.From(a), _screen);
            if (index >= 0) _screen.Pick(index);
        }

        private void OnPicked(int index)
        {
            if (_model == null) return;
            if (index != DungeonWarningModel.YesChoice)
            {
                Toast.Show("Pim quay lại, chưa vào hầm");
                Finish(false);
                return;
            }
            if (!_model.SignYes())
            {
                _screen.Refresh(); // red: one more YES
                return;
            }
            Finish(true);
        }

        private void Finish(bool enter)
        {
            if (_model == null) return;
            var done = _onDone;
            _onDone = null;
            _model = null;
            if (_screen.IsOpen) _screen.Hide();
            done?.Invoke(enter);
        }

        private void OnLive(SignLive live)
        {
            if (_model == null) return;
            if (SignInputApply.Highlight(ref _model.Highlighted, -1, live, _map)) _screen.Refresh();
        }
    }
}
