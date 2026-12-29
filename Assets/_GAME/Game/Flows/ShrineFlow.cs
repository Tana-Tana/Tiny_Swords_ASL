using System;
using System.Collections.Generic;
using System.Linq;
using SignQuest.UI;

namespace SignQuest.Game
{
    /// <summary>What a shrine needs to run: where it is, the letter that wakes it, and the chests count for the summary.</summary>
    public sealed class ShrineRequest
    {
        public string Name = "Đền Ghi Nhớ";
        /// <summary>"Làng Khởi Đầu".</summary>
        public string Location;
        public string ActivationSign;
        /// <summary>Raised after saving; becomes the respawn point.</summary>
        public string EventId;
        public int ChestsOpened;
        public int ChestsTotal;
    }

    /// <summary>
    /// Đền Ghi Nhớ: sign the shrine's letter to wake it, then the save summary; YES saves (progress only, the log is
    /// written all along), GOODBYE saves and quits. Esc leaves without saving. The only place the game saves.
    /// </summary>
    public sealed class ShrineFlow : IDisposable
    {
        public const int SealsTotal = 6;
        private const float CloseDelay = 1.2f;
        private const string Note = "Không lưu vị trí: lần sau Pim xuất hiện ở Đền này. Log học được ghi liên tục, không phụ thuộc save.";

        private enum Answer
        {
            Save,
            SaveAndQuit,
        }

        private readonly GameContext _ctx;
        private readonly ShrineScreen _screen;
        private readonly EncounterFlow _encounter;
        private readonly Func<bool> _save;
        private readonly PopupSignLink _link;

        private ShrineRequest _request;
        private ShrineModel _model;
        private readonly List<Answer> _answers = new List<Answer>();
        private int[] _map = new int[0];
        private Action<bool> _onDone;
        private bool _saved;
        private int _runId;

        public ShrineFlow(GameContext ctx, ShrineScreen screen, EncounterFlow encounter, Func<bool> save)
        {
            _ctx = ctx;
            _screen = screen;
            _encounter = encounter;
            _save = save;
            _link = PopupSignLink.ForScreen(screen, ctx.Input, Targets, OnAttempt, OnLive);
            screen.ChoicePicked += OnPicked;
            screen.Closed += _ => OnClosed();
        }

        /// <summary>The six boxes of the save summary.</summary>
        public static SaveSummary Summary(PlayerProgress p, QuestLog q, int chestsOpened, int chestsTotal)
        {
            var learned = p.LearnedSigns.ToList();
            return new SaveSummary
            {
                QuestId = q.Current?.Id ?? "",
                QuestTitle = q.Current?.Title ?? "",
                Letters = learned.Count(s => s.Kind == SignKind.Letter),
                Words = learned.Count(s => s.Kind == SignKind.Word),
                Seals = p.Flags.Count(f => f.StartsWith("done:seal:", StringComparison.OrdinalIgnoreCase)),
                SealsTotal = SealsTotal,
                Chests = chestsOpened,
                ChestsTotal = chestsTotal,
                Level = p.Level,
                Coins = p.Coins,
                Review = learned.Count(s => !string.IsNullOrEmpty(Mastery.ReviewTag(s))),
            };
        }

        /// <summary>Wakes the shrine and opens the summary; <paramref name="onDone"/> gets true once saved.</summary>
        public void Run(ShrineRequest request, Action<bool> onDone)
        {
            _request = request;
            _onDone = onDone;
            _saved = false;
            _runId++;
            string activation = _ctx.Catalog.Resolve(request.ActivationSign, null);
            if (activation == null)
            {
                Open(null);
                return;
            }
            _encounter.Run(new EncounterRequest
            {
                Kind = EncounterKind.Chest,
                Name = request.Name,
                Sub = request.Location,
                Reward = "lưu tiến trình",
                TeachContext = $"{request.Name} sáng lên khi Pim ký chữ {activation}. Ký đúng 3 lần để học.",
                NextSign = turn => turn == 0 ? new SignPick(activation, "KÍCH HOẠT ĐỀN", !_ctx.Progress.Contains(activation)) : default,
                Done = woke =>
                {
                    if (woke) Open(activation);
                    else Finish(false);
                },
            });
        }

        public bool TryForce(bool correct)
        {
            if (!LessonFlow.IsTop(_screen) || _model == null || _saved) return false;
            var (targets, _) = SignInputApply.Choices(_model.Choices);
            if (targets.Count == 0) return false;
            OnAttempt(_ctx.ForcedAttempt(targets[0], correct));
            return true;
        }

        public void Dispose() => _link.Dispose();

        private void Open(string activation)
        {
            if (_request == null) return;
            _model = new ShrineModel
            {
                ShrineName = _request.Name.ToUpperInvariant(),
                Location = _request.Location,
                ActivationGlyph = activation,
                ActivationScore = activation != null ? _ctx.Progress.Get(activation)?.LastScore ?? -1 : -1,
                Title = "Lưu tiến trình?",
                Stats = ShrineModel.Summary(Summary(_ctx.Progress, _ctx.Quests, _request.ChestsOpened, _request.ChestsTotal)),
                Note = Note,
                Choices = new List<SignChoiceInfo>(),
            };
            _answers.Clear();
            AddChoice("YES", "Lưu tiến trình", Answer.Save);
            AddChoice("GOODBYE", "Lưu và thoát game", Answer.SaveAndQuit);
            _screen.Show(_model);
            _link.Sync();
        }

        // Only signs Pim can make: a card for an unlearned or turned-off sign is left out.
        private void AddChoice(string sign, string meaning, Answer answer)
        {
            string glyph = _ctx.Catalog.Resolve(sign, null);
            if (glyph == null || !_ctx.Progress.Contains(glyph)) return;
            _model.Choices.Add(new SignChoiceInfo { Glyph = glyph, Meaning = meaning, Learned = true });
            _answers.Add(answer);
        }

        private (SignKind kind, IReadOnlyList<string> targets) Targets()
        {
            if (_model == null || _saved) return (SignKind.Word, Array.Empty<string>());
            var (targets, map) = SignInputApply.Choices(_model.Choices);
            _map = map;
            return (SignKind.Word, targets);
        }

        private void OnAttempt(SignAttempt a)
        {
            if (_model == null || _saved) return;
            if (!string.IsNullOrEmpty(a.Target)) _ctx.Progress.Record(a.Target, a);
            int index = SignInputApply.ChoiceIndex(a, _map);
            SignFx.Result(SignFxResult.From(a), _screen);
            if (index >= 0) _screen.Pick(index);
        }

        private void OnPicked(int index)
        {
            if (_model == null || _saved || index < 0 || index >= _answers.Count) return;
            _ctx.Progress.RespawnId = _request.EventId;
            // The quest step completes before writing, so the save already has it.
            _ctx.Events.Raise(_request.EventId);
            if (!_save())
            {
                Toast.Show("Không lưu được — xem Console");
                return;
            }
            _saved = true;
            _link.Sync();
            _model.Title = "Đã lưu tiến trình";
            _screen.Refresh();
            Toast.Show("Đã lưu ở " + _request.Name);
            _ctx.RefreshHud();
            if (_answers[index] == Answer.SaveAndQuit)
            {
                Quit();
                return;
            }
            int run = _runId;
            _ctx.After(CloseDelay, () =>
            {
                if (run == _runId) Finish(true);
            });
        }

        private void Finish(bool saved)
        {
            var done = _onDone;
            _onDone = null;
            _request = null;
            _model = null;
            _runId++;
            if (_screen.IsOpen) _screen.Hide();
            done?.Invoke(saved);
        }

        private void OnClosed()
        {
            if (_request == null) return;
            if (!_saved) Toast.Show("Chưa lưu tiến trình");
            Finish(_saved);
        }

        private void OnLive(SignLive live)
        {
            if (_model == null) return;
            if (SignInputApply.Highlight(ref _model.Highlighted, -1, live, _map)) _screen.Refresh();
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            UnityEngine.Application.Quit();
#endif
        }
    }
}
