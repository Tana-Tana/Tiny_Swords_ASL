using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SignQuest.UI.TestScenes
{
    /// <summary>
    /// UITest_LiveSign: every signing popup driven by the real recognizer through <see cref="SignInputService"/>
    /// (the SignInput prefab), to check attempts, scores, mode switches and webcam pausing with a person in front
    /// of the webcam. L lesson · P practice · E fight · D dialogue · S shrine · W dungeon warning · F1 help ·
    /// F2 debug panel · C HUD camera (free recognition) · R retry. Popup keys (1/2/3, Esc) work as usual.
    /// </summary>
    public sealed class UITestLiveSignController : MonoBehaviour
    {
        private const float NextTurnDelay = 1.5f;

        [SerializeField] private HudExploreScreen hud;
        [SerializeField] private LearnSignScreen learn;
        [SerializeField] private PracticeScreen practice;
        [SerializeField] private EncounterScreen encounter;
        [SerializeField] private DialogueScreen dialogue;
        [SerializeField] private ShrineScreen shrine;
        [SerializeField] private DungeonWarningScreen warning;
        [SerializeField] private SignVideoLibrary library;
        [SerializeField] private GameObject help;
        [SerializeField] private GameObject debugPanel;

        private ISignInput _input;
        private InMemorySignBook _book;
        private LearnSignGate _gate;
        private ExploreHudModel _hudModel;
        private readonly List<PopupSignLink> _links = new List<PopupSignLink>();
        private int _lessonCount;

        private PracticeModel _practice;
        private int _practiceTurn;
        private float _nextTurnAt = -1f;
        private static readonly (SignKind kind, string glyph, string meaning)[] PracticeSigns =
        {
            (SignKind.Letter, "B", "chữ cái"),
            (SignKind.Word, "HELLO", "“xin chào”"),
            (SignKind.Letter, "L", "chữ cái"),
            (SignKind.Word, "YES", "“có”"),
        };

        private EncounterModel _encounter;
        private DialogueModel _dialogue;
        private int[] _dialogueMap = new int[0];
        private ShrineModel _shrine;
        private int[] _shrineMap = new int[0];
        private DungeonWarningModel _warning;
        private static readonly int[] WarningMap = { DungeonWarningModel.YesChoice, DungeonWarningModel.NoChoice };

        private void Start()
        {
            _input = SignInputService.Instance;
            if (_input == null)
            {
                Debug.LogError("[UI] UITest_LiveSign needs the SignInput prefab in the scene", this);
                enabled = false;
                return;
            }
            _book = new InMemorySignBook("YES", "NO", "GOODBYE", "THANK-YOU", "Y");
            _gate = new LearnSignGate(_book, learn);

            _hudModel = UITestHudExploreController.SampleModel();
            _hudModel.LastSign = null;
            hud.Show(_hudModel);
            _input.FreeRecognition = hud.CameraVisible;
            hud.CameraVisibilityChanged += visible => _input.FreeRecognition = visible;
            _input.FreeSignRecognized += sign =>
            {
                _hudModel.LastSign = sign;
                hud.Refresh();
            };
            InvokeRepeating(nameof(RefreshHudFps), 1f, 1f);

            _links.Add(PopupSignLink.ForScreen(learn, _input, LessonTargets,
                a => SignInputApply.LearnSign(_gate, a), LessonLive));
            _links.Add(PopupSignLink.ForScreen(practice, _input,
                () => (_practice.Sign.Kind, new[] { _practice.Sign.Glyph }), OnPracticeAttempt, PracticeLive));
            _links.Add(PopupSignLink.ForScreen(encounter, _input,
                () => (_encounter.Sign.Kind, new[] { _encounter.Sign.Glyph }), OnEncounterAttempt, EncounterLive));
            _links.Add(PopupSignLink.ForScreen(dialogue, _input, () => (SignKind.Word, DialogueTargets()),
                a => PickChoice(a, _dialogueMap, dialogue.Pick), DialogueLive));
            _links.Add(PopupSignLink.ForScreen(shrine, _input, () => (SignKind.Word, ShrineTargets()),
                a => PickChoice(a, _shrineMap, shrine.Pick), ShrineLive));
            _links.Add(PopupSignLink.ForScreen(warning, _input,
                () => (SignKind.Word, new[] { "YES", "NO" }), a => PickChoice(a, WarningMap, warning.Pick), WarningLive));

            practice.SkipRequested += () => NextPracticeTurn(skip: true);
            practice.BackRequested += () => practice.Hide();
            encounter.Closed += _ => Time.timeScale = 1f;
            dialogue.ChoicePicked += OnDialoguePicked;
            shrine.ChoicePicked += index =>
            {
                shrine.Hide();
                Toast.Show(index == ShrineModel.QuitChoice ? "Đã chọn GOODBYE (lưu và thoát)" : "Đã chọn THANK-YOU (tiếp tục)");
            };
            warning.ChoicePicked += OnWarningPicked;

            help.SetActive(false);
            debugPanel.SetActive(true);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            foreach (var link in _links) link.Dispose();
            _links.Clear();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f1Key.wasPressedThisFrame) help.SetActive(!help.activeSelf);
            if (keyboard.f2Key.wasPressedThisFrame) debugPanel.SetActive(!debugPanel.activeSelf);

            if (_nextTurnAt >= 0f && Time.unscaledTime >= _nextTurnAt)
            {
                _nextTurnAt = -1f;
                NextPracticeTurn(skip: false);
            }
            if (encounter.IsOpen)
                encounter.SetAttackTimer(Mathf.Repeat(Time.unscaledTime, 5f) / 5f, 5f - Mathf.Repeat(Time.unscaledTime, 5f));

            if (GameplayInput.Blocked) return;
            if (keyboard.lKey.wasPressedThisFrame) OpenLesson();
            else if (keyboard.pKey.wasPressedThisFrame) OpenPractice();
            else if (keyboard.eKey.wasPressedThisFrame) OpenEncounter();
            else if (keyboard.dKey.wasPressedThisFrame) OpenDialogue();
            else if (keyboard.sKey.wasPressedThisFrame) OpenShrine();
            else if (keyboard.wKey.wasPressedThisFrame) OpenWarning();
        }

        private void RefreshHudFps()
        {
            int fps = _input.Live.Fps;
            if (_hudModel.CameraFps == fps) return;
            _hudModel.CameraFps = fps;
            hud.Refresh();
        }

        // ---- L: lesson, alternating a letter and a word, neither in the book ----

        private void OpenLesson()
        {
            bool letter = _lessonCount++ % 2 == 0;
            var lesson = letter
                ? new SignLessonInfo
                {
                    Kind = SignKind.Letter, Glyph = "B", Meaning = "Chữ B",
                    Handshape = "Bàn tay mở, bốn ngón khép thẳng, ngón cái gập ngang lòng bàn tay",
                    Location = "Trước vai", Movement = "Giữ yên",
                    ConfusableGlyph = "4", ConfusableNote = "ngón cái duỗi ra ngoài.",
                    FirstReward = "+5 coin · +15 EXP",
                }
                : new SignLessonInfo
                {
                    Kind = SignKind.Word, Glyph = "HELLO", Meaning = "“xin chào”",
                    Handshape = "Bàn tay mở, ngón khép", Location = "Cạnh trán",
                    Movement = "Đưa tay từ trán ra ngoài, như chào kiểu nhà binh",
                    FirstReward = "+5 coin · +15 EXP",
                };
            Lesson(lesson);
        }

        private void Lesson(SignLessonInfo lesson, System.Action onReady = null)
        {
            library.Fill(lesson);
            _book.Remove(lesson.Glyph);
            _gate.Require(lesson, "Bài học thử với webcam thật: ký đúng 3 lần để thêm vào Sổ.",
                onReady ?? (() => Toast.Show("Học xong " + lesson.Glyph)), () => Toast.Show("Đã rời bài học"));
        }

        private (SignKind kind, IReadOnlyList<string> targets) LessonTargets()
        {
            var lesson = _gate.Current?.Lesson;
            return lesson == null ? (SignKind.Word, new string[0]) : (lesson.Kind, new[] { lesson.Glyph });
        }

        private void LessonLive(SignLive live)
        {
            var model = _gate.Current;
            if (model == null || model.CameraFps == live.Fps) return;
            model.CameraFps = live.Fps;
            learn.Refresh();
        }

        // ---- P: station round B, HELLO, L, YES ----

        private void OpenPractice()
        {
            _practiceTurn = 0;
            _nextTurnAt = -1f;
            _practice = new PracticeModel
            {
                Source = PracticeSource.Station,
                Subtitle = "UITest_LiveSign · chữ cái và từ xen kẽ",
                ExpToday = 0, ExpCap = 150, CoinToday = 0, CoinCap = 40,
                Phases = new List<PracticePhase>
                {
                    new PracticePhase { Name = "Khởi động", Turns = new List<AttemptResult> { AttemptResult.Next, AttemptResult.Empty } },
                    new PracticePhase { Name = "Ôn điểm yếu", Turns = new List<AttemptResult> { AttemptResult.Empty, AttemptResult.Empty } },
                },
                Medal = SignMedal.Bronze,
                CorrectNeeded = 15, AccuracyNeeded = 70,
                SeenIn = new List<string> { "UITest_LiveSign" },
            };
            SetPracticeSign(0);
            practice.Show(_practice);
        }

        private void SetPracticeSign(int index)
        {
            var (kind, glyph, meaning) = PracticeSigns[index];
            _practice.Sign = new SignLessonInfo { Kind = kind, Glyph = glyph, Meaning = meaning };
            library.Fill(_practice.Sign);
            _practice.TopGlyph = "";
            _practice.HoldSeconds = 0f;
        }

        private void OnPracticeAttempt(SignAttempt attempt)
        {
            if (_nextTurnAt >= 0f) return; // already moving on
            SignInputApply.Practice(_practice, attempt);
            practice.Refresh();
            _nextTurnAt = Time.unscaledTime + NextTurnDelay;
        }

        private void NextPracticeTurn(bool skip)
        {
            if (_practice == null || !practice.IsOpen) return;
            if (skip) _practice.Skip();
            _practiceTurn++;
            if (_practiceTurn >= PracticeSigns.Length)
            {
                practice.Hide();
                Toast.Show("Xong lượt luyện");
                return;
            }
            SetPracticeSign(_practiceTurn);
            practice.Refresh();
            _links[1].Sync();
        }

        private void PracticeLive(SignLive live)
        {
            if (_practice == null) return;
            SignInputApply.PracticeLive(_practice, live);
            practice.Refresh();
        }

        // ---- E: fight, letter Y ----

        private void OpenEncounter()
        {
            _encounter = UITestEncounterController.MonsterSample();
            _encounter.Sign = new SignCardInfo { Kind = SignKind.Letter, Glyph = "Y", Meaning = "Chữ Y", Reason = "THỬ WEBCAM" };
            _encounter.Hint = new HintInfo { Level = 1, Text = "Nắm tay, duỗi ngón cái và ngón út." };
            _encounter.Confusion = "";
            _encounter.Recognizing = false;
            _encounter.Recognized = "";
            _encounter.Score = null;
            Time.timeScale = _encounter.TimeScale;
            encounter.Show(_encounter);
        }

        private void OnEncounterAttempt(SignAttempt attempt)
        {
            SignInputApply.Encounter(_encounter, attempt);
            encounter.Refresh();
        }

        private void EncounterLive(SignLive live)
        {
            bool recognizing = _encounter.Recognizing;
            string seen = _encounter.Recognized;
            int fps = _encounter.CameraFps;
            SignInputApply.EncounterLive(_encounter, live);
            if (recognizing != _encounter.Recognizing || seen != _encounter.Recognized || fps != _encounter.CameraFps)
                encounter.Refresh();
        }

        // ---- D: dialogue YES / NO / HELP (HELP not learned: key 3 opens its lesson, which the model cannot check) ----

        private void OpenDialogue()
        {
            _dialogue = new DialogueModel
            {
                NpcName = "Pháp sư Lam",
                Quest = "UITest · Trả lời bằng ký hiệu",
                Step = "1 / 1",
                Line = "“Con có muốn nghe ta kể chuyện không?”",
                Choices = new List<SignChoiceInfo>
                {
                    new SignChoiceInfo { Glyph = "YES", Meaning = "“Con muốn nghe”", Learned = _book.Contains("YES") },
                    new SignChoiceInfo { Glyph = "NO", Meaning = "“Để sau ạ”", Learned = _book.Contains("NO") },
                    new SignChoiceInfo { Glyph = "HELP", Meaning = "“Giúp con với”", Learned = _book.Contains("HELP") },
                },
            };
            dialogue.Show(_dialogue);
        }

        private IReadOnlyList<string> DialogueTargets()
        {
            var (targets, map) = SignInputApply.Choices(_dialogue.Choices);
            _dialogueMap = map;
            return targets;
        }

        private void OnDialoguePicked(int index)
        {
            var choice = _dialogue.Choices[index];
            if (choice.Learned)
            {
                dialogue.Hide();
                Toast.Show("Đã trả lời " + choice.Glyph);
                return;
            }
            Lesson(new SignLessonInfo { Kind = SignKind.Word, Glyph = choice.Glyph, Meaning = choice.Meaning },
                () => Toast.Show("Học xong " + choice.Glyph));
        }

        private void DialogueLive(SignLive live)
        {
            bool changed = SignInputApply.Highlight(ref _dialogue.Highlighted, -1, live, _dialogueMap);
            bool recognizing = live.HandPresent || live.Signing;
            if (recognizing != _dialogue.Recognizing)
            {
                _dialogue.Recognizing = recognizing;
                changed = true;
            }
            if (changed) dialogue.Refresh();
        }

        // ---- S: shrine THANK-YOU / GOODBYE ----

        private void OpenShrine()
        {
            _shrine = UITestShrineController.Sample();
            _shrine.Highlighted = -1;
            shrine.Show(_shrine);
        }

        private IReadOnlyList<string> ShrineTargets()
        {
            var (targets, map) = SignInputApply.Choices(_shrine.Choices);
            _shrineMap = map;
            return targets;
        }

        private void ShrineLive(SignLive live)
        {
            if (SignInputApply.Highlight(ref _shrine.Highlighted, -1, live, _shrineMap)) shrine.Refresh();
        }

        // ---- W: red dungeon warning, YES twice ----

        private void OpenWarning()
        {
            _warning = UITestDungeonWarningController.Sample(1);
            warning.Show(_warning);
        }

        private void OnWarningPicked(int index)
        {
            if (index == DungeonWarningModel.NoChoice)
            {
                warning.Hide();
                Toast.Show("Đã chọn NO");
                return;
            }
            if (_warning.SignYes())
            {
                warning.Hide();
                Toast.Show("Vào hầm");
            }
            else
            {
                warning.Refresh();
                Toast.Show($"Ký YES thêm {_warning.YesRequired - _warning.YesSigned} lần nữa");
            }
        }

        private void WarningLive(SignLive live)
        {
            if (SignInputApply.Highlight(ref _warning.Highlighted, -1, live, WarningMap)) warning.Refresh();
        }

        // ---- choices ----

        private static void PickChoice(SignAttempt attempt, int[] map, System.Action<int> pick)
        {
            int index = SignInputApply.ChoiceIndex(attempt, map);
            if (index >= 0) pick(index);
            else Toast.Show(SignFeedback.For(attempt));
        }
    }
}
