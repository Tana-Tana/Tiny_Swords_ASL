using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AslRecognition;
using SignQuest.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace SignQuest.Demo
{
    /// <summary>
    /// Demo scene: Tân's map (loaded additively) + the SignQuest UI + the real recognizer, wired into one short
    /// round. Walk up to a <see cref="DemoSpot"/> and press E: Bà Vú teaches HELLO / YES in a dialogue, the chest
    /// opens with OPEN, the goblin is fought with letters picked by the review rules (C is taught mid-fight), the
    /// station runs a 5-turn round over the book, B opens the Sign Book. Every attempt goes to
    /// <see cref="DemoProgress"/> (stats + JSON-lines log). F5 / F6 force a right / wrong attempt on the top popup
    /// when the model misbehaves on stage.
    /// </summary>
    public sealed class DemoGameController : MonoBehaviour
    {
        private const float NextTurnDelay = 1.5f;
        private const float CloseDelay = 1.2f;
        private const float GoblinAttackSeconds = 12f;
        private const int GoblinHp = 20;
        private const int GoblinDamage = 10;

        [Header("Screens")]
        [SerializeField] private HudExploreScreen hud;
        [SerializeField] private KeyPrompt keyPrompt;
        [SerializeField] private LearnSignScreen learn;
        [SerializeField] private PracticeScreen practice;
        [SerializeField] private EncounterScreen encounter;
        [SerializeField] private DialogueScreen dialogue;
        [SerializeField] private SignBookScreen book;
        [SerializeField] private SignVideoLibrary library;
        [SerializeField] private Sprite chestPicture;
        [SerializeField] private GameObject help;
        [SerializeField] private GameObject debugPanel;
        [SerializeField] private DemoGuide guide;
        [SerializeField] private DemoCoach coach;

        [Header("World")]
        [Tooltip("Loaded additively on start unless already open.")]
        [SerializeField] private string mapScenePath = "Assets/_GAME/Scenes/Map.unity";
        [SerializeField] private string playerName = "Player";

        private ISignInput _input;
        private DemoProgress _progress;
        private LearnSignGate _gate;
        private ExploreHudModel _hudModel;
        private readonly List<PopupSignLink> _links = new List<PopupSignLink>();
        private readonly Dictionary<UIScreen, (Func<(SignKind kind, IReadOnlyList<string> targets)> targets, Action<SignAttempt> onAttempt)> _routes =
            new Dictionary<UIScreen, (Func<(SignKind, IReadOnlyList<string>)>, Action<SignAttempt>)>();
        private PopupSignLink _practiceLink;
        private PopupSignLink _encounterLink;
        private PopupSignLink _dialogueLink;

        private Transform _player;
        private DemoSpot[] _spots = new DemoSpot[0];
        private DemoSpot _near;

        // Quest steps.
        private bool _greeted;
        private bool _chestOpened;
        private bool _goblinDefeated;
        private bool _practiced;
        private bool _bookOpened;

        private void Awake() => LoadMap();

        private void Start()
        {
            _input = SignInputService.Instance;
            if (_input == null)
            {
                Debug.LogError("[Demo] The demo scene needs the SignInput prefab", this);
                enabled = false;
                return;
            }

            string log = Path.Combine(Application.persistentDataPath, "SignQuest",
                $"learning_log_{DateTime.Now:yyyyMMdd_HHmmss}.jsonl");
            _progress = new DemoProgress(log);
            Debug.Log("[Demo] Learning log: " + log);
            _gate = new LearnSignGate(_progress, learn);
            _gate.Learned += OnLearned;

            _hudModel = new ExploreHudModel { AreaName = "Làng Khởi Đầu" };
            hud.Show(_hudModel);
            hud.MinimapVisible = false; // no minimap picture yet; N still shows the empty frame
            RefreshHud();
            hud.MenuRequested += OnMenu;
            _input.FreeRecognition = hud.CameraVisible;
            hud.CameraVisibilityChanged += visible => _input.FreeRecognition = visible;
            _input.FreeSignRecognized += sign =>
            {
                _hudModel.LastSign = sign;
                hud.Refresh();
            };
            InvokeRepeating(nameof(RefreshHudFps), 1f, 1f);

            Route(learn, LessonTargets, OnLessonAttempt, LessonLive);
            _practiceLink = Route(practice, PracticeTargets, OnPracticeAttempt, PracticeLive);
            _encounterLink = Route(encounter, EncounterTargets, OnEncounterAttempt, EncounterLive);
            _dialogueLink = Route(dialogue, DialogueTargets, OnDialogueAttempt, DialogueLive);

            practice.SkipRequested += () => NextPracticeTurn(skip: true);
            practice.BackRequested += () => practice.Hide();
            practice.ReportRequested += () => ReportModelWrong(_practice?.Sign?.Glyph, _practice?.TopGlyph);
            practice.Closed += _ => OnPracticeClosed();
            encounter.Closed += _ => OnEncounterClosed();
            encounter.ReportRequested += () => ReportModelWrong(_encounter?.Sign?.Glyph, _encounter?.Recognized);
            encounter.VideoRequested += () =>
            {
                if (_encounter?.Sign != null) OpenSinglePractice(_encounter.Sign.Glyph);
            };
            dialogue.ChoicePicked += OnDialoguePicked;
            book.SignPicked += entry => OpenSinglePractice(entry.Glyph);
            book.LockedPicked += entry => Toast.Show(SignBookModel.LockedMeaning(entry));
            learn.Opened += _ => CoachLesson();

            help.SetActive(false);
            debugPanel.SetActive(false);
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
            if (keyboard == null || _progress == null) return;
            if (keyboard.f1Key.wasPressedThisFrame) help.SetActive(!help.activeSelf);
            if (keyboard.f2Key.wasPressedThisFrame) debugPanel.SetActive(!debugPanel.activeSelf);
            if (keyboard.f5Key.wasPressedThisFrame) Force(correct: true);
            if (keyboard.f6Key.wasPressedThisFrame) Force(correct: false);

            if (_nextTurnAt >= 0f && Time.unscaledTime >= _nextTurnAt)
            {
                _nextTurnAt = -1f;
                NextPracticeTurn(skip: false);
            }
            UpdateGoblinAttack();

            if (_player == null) FindWorld();
            UpdateGuide();
            if (GameplayInput.Blocked) return;
            UpdatePrompt();
            if (_near != null && keyboard.eKey.wasPressedThisFrame) Interact(_near);
        }

        // ---- world ----

        private void LoadMap()
        {
            if (string.IsNullOrEmpty(mapScenePath)) return;
            var scene = SceneManager.GetSceneByPath(mapScenePath);
            if (scene.IsValid() && scene.isLoaded) return;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(mapScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
#else
            SceneManager.LoadSceneAsync(Path.GetFileNameWithoutExtension(mapScenePath), LoadSceneMode.Additive);
#endif
        }

        private void FindWorld()
        {
            var go = GameObject.Find(playerName);
            if (go == null) return;
            _player = go.transform;
            _spots = FindObjectsByType<DemoSpot>(FindObjectsSortMode.None);
            StartCoroutine(After(0.6f, CoachIntro)); // once the camera has settled on Pim
        }

        private DemoSpot SpotOf(DemoSpotKind kind) =>
            _spots.FirstOrDefault(s => s != null && s.kind == kind && s.isActiveAndEnabled);

        /// <summary>The arrow follows the quest: Bà Vú, chest, goblin, station, then the Sign Book button.</summary>
        private void UpdateGuide()
        {
            if (_player == null) return;
            var next = !_greeted ? SpotOf(DemoSpotKind.Npc)
                : !_chestOpened ? SpotOf(DemoSpotKind.Chest)
                : !_goblinDefeated ? SpotOf(DemoSpotKind.Monster)
                : !_practiced ? SpotOf(DemoSpotKind.Station)
                : null;
            if (next != null) guide.Follow(_player, next.transform, next.displayName);
            else if (!_bookOpened) guide.Point(Find(hud, "SignBookButton"));
            else guide.Clear();
        }

        private void UpdatePrompt()
        {
            DemoSpot best = null;
            if (_player != null)
            {
                float bestDistance = float.MaxValue;
                foreach (var spot in _spots)
                {
                    if (spot == null || !spot.isActiveAndEnabled) continue;
                    float d = Vector2.Distance(spot.transform.position, _player.position);
                    if (d > spot.radius || d >= bestDistance) continue;
                    best = spot;
                    bestDistance = d;
                }
            }
            if (best == _near) return;
            _near = best;
            if (best == null) keyPrompt.Hide();
            else keyPrompt.Show(best.transform, "E", best.promptAction);
        }

        private void Interact(DemoSpot spot)
        {
            _progress.Place = spot.displayName;
            switch (spot.kind)
            {
                case DemoSpotKind.Npc: TalkToNanny(); break;
                case DemoSpotKind.Chest: OpenChest(spot); break;
                case DemoSpotKind.Monster: FightGoblin(spot); break;
                case DemoSpotKind.Station: OpenStation(); break;
            }
        }

        // ---- HUD and progress ----

        private void RefreshHud()
        {
            var p = _hudModel.Player;
            p.Level = _progress.Level;
            p.Hp = _progress.Hp;
            p.HpMax = _progress.HpMax;
            p.Exp = _progress.Exp;
            p.ExpMax = _progress.ExpMax;
            p.Coins = _progress.Coins;
            _hudModel.Quest = BuildQuest();
            hud.Refresh();
        }

        private void RefreshHudFps()
        {
            int fps = _input.Live.Fps;
            if (_hudModel.CameraFps == fps) return;
            _hudModel.CameraFps = fps;
            hud.Refresh();
        }

        private QuestTrackerInfo BuildQuest()
        {
            var steps = new[]
            {
                (_greeted, "Chào Bà Vú (HELLO, YES)"),
                (_chestOpened, "Mở Rương Tập Sự bên hồ (OPEN)"),
                (_goblinDefeated, "Đuổi goblin phía tây (chữ B, C)"),
                (_practiced, "Luyện ở Trạm Luyện Tập (nhà lính)"),
                (_bookOpened, "Mở Sổ Ký Hiệu (phím B)"),
            };
            var quest = new QuestTrackerInfo { Category = "QUEST CHÍNH · CHƯƠNG 0", Id = "M01", Title = "Buổi sáng ở làng" };
            bool current = false;
            foreach (var (done, text) in steps)
            {
                var state = done ? QuestStepState.Done : current ? QuestStepState.Upcoming : QuestStepState.Current;
                if (!done) current = true;
                quest.Steps.Add(new QuestStep(text, state));
            }
            return quest;
        }

        private void Reward(int exp, int coins, string text)
        {
            bool levelled = _progress.Reward(exp, coins);
            RefreshHud();
            Toast.Show(text);
            if (levelled) Toast.Show($"Lên cấp {_progress.Level}!");
        }

        private void Record(string target, SignAttempt a)
        {
            _progress.Record(target, a);
            _hudModel.LastSign = new LastSignInfo
            {
                Glyph = a.Result == AttemptResult.Ok ? target : string.IsNullOrEmpty(a.Seen) ? "?" : a.Seen,
                Score = a.Score?.Score ?? 0,
            };
            RefreshHud();
        }

        private void OnLearned(SignLessonInfo lesson) => Reward(15, 5, $"Học xong {lesson.Glyph} · +5 coin · +15 EXP");

        private void ReportModelWrong(string target, string seen)
        {
            if (string.IsNullOrEmpty(target)) return;
            _progress.ReportModelWrong(target, seen);
            Toast.Show("Đã ghi nhận: model nhận sai. Mẫu này được lưu để train lại.");
        }

        private PopupSignLink Route(UIScreen screen, Func<(SignKind kind, IReadOnlyList<string> targets)> targets,
            Action<SignAttempt> onAttempt, Action<SignLive> onLive)
        {
            var link = PopupSignLink.ForScreen(screen, _input, targets, onAttempt, onLive);
            _links.Add(link);
            _routes[screen] = (targets, onAttempt);
            return link;
        }

        // ---- lessons ----

        private void Require(string glyph, string context, Action onReady, Action onCancel = null)
        {
            var lesson = DemoSigns.Lesson(glyph);
            library.Fill(lesson);
            _gate.Require(lesson, context, onReady, onCancel ?? (() => Toast.Show("Đã rời bài học")), _input.Live.Fps);
        }

        private (SignKind kind, IReadOnlyList<string> targets) LessonTargets()
        {
            var lesson = _gate.Current?.Lesson;
            return lesson == null ? (SignKind.Word, Array.Empty<string>()) : (lesson.Kind, new[] { lesson.Glyph });
        }

        private void OnLessonAttempt(SignAttempt a)
        {
            var lesson = _gate.Current?.Lesson;
            if (lesson != null) Record(lesson.Glyph, a);
            SignInputApply.LearnSign(_gate, a);
        }

        private void LessonLive(SignLive live)
        {
            var model = _gate.Current;
            if (model == null || model.CameraFps == live.Fps) return;
            model.CameraFps = live.Fps;
            learn.Refresh();
        }

        // ---- Bà Vú: HELLO, then YES / NO ----

        private enum Talk
        {
            Greet,
            Hungry,
            Again,
        }

        private Talk _talk;
        private DialogueModel _dialogue;
        private int[] _dialogueMap = new int[0];

        private void TalkToNanny()
        {
            if (_greeted)
            {
                ShowTalk(Talk.Again);
                return;
            }
            Require("HELLO", "Bà Vú: “Pim dậy rồi à? Chào bà đi cháu!” Ký đúng 3 lần để thêm HELLO vào Sổ.",
                () => ShowTalk(Talk.Greet));
        }

        private void ShowTalk(Talk talk)
        {
            _talk = talk;
            var m = new DialogueModel { NpcName = "Bà Vú", Quest = "M01 · Buổi sáng ở làng" };
            switch (talk)
            {
                case Talk.Greet:
                    m.FirstMeet = new NpcIntroInfo
                    {
                        Chapter = "CHƯƠNG 0", Name = "Bà Vú", Description = "Người nuôi Pim từ nhỏ, hiểu Pim hơn ai hết.",
                        Location = "Nhà Bà Vú · Làng Khởi Đầu", Teaches = "HELLO · YES · NO",
                    };
                    m.Step = "1 / 2";
                    m.Line = "“Pim dậy rồi à? Chào bà một tiếng nào.”";
                    m.Choices.Add(Choice("HELLO", "“Cháu chào bà ạ”"));
                    break;
                case Talk.Hungry:
                    m.Step = "2 / 2";
                    m.Line = "“Ngoan lắm! Cháu có đói không?”";
                    m.Choices.Add(Choice("YES", "“Có ạ, cháu đói”"));
                    m.Choices.Add(Choice("NO", "“Cháu không đói”"));
                    break;
                default:
                    m.Step = "";
                    m.Line = _chestOpened
                        ? "“Giỏi lắm! Lên nhà lính phía bắc, Trạm Luyện Tập ở đó, ôn lại bài nhé.”"
                        : "“Rương ở bên hồ đó cháu. Đi cẩn thận nhé!”";
                    m.Choices.Add(Choice("HELLO", "“Vâng, chào bà”"));
                    m.Choices.Add(Choice("THANK-YOU", "“Cảm ơn bà”"));
                    break;
            }
            _dialogue = m;
            dialogue.Show(m);
            _dialogueLink.Sync();
        }

        private SignChoiceInfo Choice(string glyph, string meaning) =>
            new SignChoiceInfo { Glyph = glyph, Meaning = meaning, Learned = _progress.Contains(glyph) };

        private IReadOnlyList<string> DialogueTargetList()
        {
            var (targets, map) = SignInputApply.Choices(_dialogue.Choices);
            _dialogueMap = map;
            return targets;
        }

        private (SignKind kind, IReadOnlyList<string> targets) DialogueTargets() =>
            (SignKind.Word, _dialogue == null ? Array.Empty<string>() : DialogueTargetList());

        private void OnDialogueAttempt(SignAttempt a)
        {
            if (!string.IsNullOrEmpty(a.Target)) Record(a.Target, a);
            int index = SignInputApply.ChoiceIndex(a, _dialogueMap);
            if (index >= 0) dialogue.Pick(index);
            else Toast.Show(SignFeedback.For(a));
        }

        private void OnDialoguePicked(int index)
        {
            var choice = _dialogue.Choices[index];
            if (!choice.Learned)
            {
                Require(choice.Glyph, $"Học {choice.Glyph} để trả lời Bà Vú.", () => ShowTalk(_talk));
                return;
            }
            switch (_talk)
            {
                case Talk.Greet:
                    ShowTalk(Talk.Hungry);
                    Require("YES", "Bà Vú hỏi “Cháu có đói không?”. Học YES để trả lời bà.", () => ShowTalk(Talk.Hungry));
                    break;
                case Talk.Hungry:
                    dialogue.Hide();
                    _greeted = true;
                    Reward(10, 0, choice.Glyph == "YES"
                        ? "Bà Vú: “Vậy ăn sáng thôi! Xong rồi ra mở rương bên hồ nhé.” · +10 EXP"
                        : "Bà Vú: “Không đói à? Vậy ra mở rương bên hồ nhé.” · +10 EXP");
                    break;
                default:
                    dialogue.Hide();
                    Reward(5, 0, $"Dùng lại {choice.Glyph} · +5 EXP");
                    break;
            }
        }

        private void DialogueLive(SignLive live)
        {
            if (_dialogue == null) return;
            bool changed = SignInputApply.Highlight(ref _dialogue.Highlighted, -1, live, _dialogueMap);
            bool recognizing = live.HandPresent || live.Signing;
            if (recognizing != _dialogue.Recognizing)
            {
                _dialogue.Recognizing = recognizing;
                changed = true;
            }
            if (changed) dialogue.Refresh();
        }

        // ---- chest and goblin ----

        private EncounterModel _encounter;
        private DemoSpot _encounterSpot;
        private int _hintLevel;
        private int _fightTurn;
        private float _attackElapsed;
        /// <summary>Between a scored hit and the next sign (or the end): attempts are ignored.</summary>
        private bool _encounterBusy;

        private void OpenChest(DemoSpot spot)
        {
            if (_chestOpened)
            {
                Toast.Show("Rương đã mở rồi");
                return;
            }
            Require("OPEN", "Rương Tập Sự khoá bằng ký hiệu OPEN. Ký đúng 3 lần để học.",
                () => StartEncounter(spot, EncounterKind.Chest, "OPEN", "BÀ VÚ DẶN"));
        }

        private void FightGoblin(DemoSpot spot)
        {
            _fightTurn = 0;
            Require("B", "Goblin chặn đường! Học chữ B để ra đòn.",
                () => StartEncounter(spot, EncounterKind.Monster, "B", "CHỮ MỚI HỌC"));
        }

        private void StartEncounter(DemoSpot spot, EncounterKind kind, string glyph, string reason)
        {
            bool monster = kind == EncounterKind.Monster;
            _encounterSpot = spot;
            _encounterBusy = false;
            _attackElapsed = 0f;
            _encounter = new EncounterModel
            {
                Kind = kind,
                TargetName = spot.displayName,
                TargetSub = monster ? "Lv 1 · bìa làng" : "bờ hồ · Làng Khởi Đầu",
                TargetHp = GoblinHp,
                TargetHpMax = GoblinHp,
                TargetPicture = chestPicture,
                Reward = monster ? "5 coin · 25 EXP" : "5 coin · 10 EXP",
                PlayerHp = _progress.Hp,
                PlayerHpMax = _progress.HpMax,
                AttackProgress = 0f,
                AttackSecondsLeft = GoblinAttackSeconds,
            };
            SetEncounterSign(glyph, reason);
            if (monster) Time.timeScale = _encounter.TimeScale;
            encounter.Show(_encounter);
            _encounterLink.Sync();
        }

        private void SetEncounterSign(string glyph, string reason)
        {
            _hintLevel = 1;
            _encounter.Sign = new SignCardInfo
            {
                Kind = DemoSigns.Find(glyph)?.Kind ?? SignKind.Word, Glyph = glyph, Meaning = DemoSigns.Meaning(glyph),
                Reason = reason,
            };
            _encounter.Hint = DemoSigns.Hint(glyph, _hintLevel);
            _encounter.Confusion = ConfusionText(glyph);
            _encounter.Score = null;
            _encounter.Recognized = "";
            _encounter.Recognizing = false;
        }

        private string ConfusionText(string glyph)
        {
            var top = _progress.Get(glyph)?.TopConfusion ?? default;
            var info = DemoSigns.Find(glyph);
            string seen = top.Value > 0 ? $"Pim từng ký nhầm sang {top.Key} ({top.Value} lần). " : "";
            string rule = string.IsNullOrEmpty(info?.ConfusableGlyph) ? "" : $"Với {info.ConfusableGlyph}, {info.ConfusableNote}";
            return (seen + rule).Trim();
        }

        private (SignKind kind, IReadOnlyList<string> targets) EncounterTargets() =>
            _encounter?.Sign == null || _encounterBusy
                ? (SignKind.Word, Array.Empty<string>())
                : (_encounter.Sign.Kind, new[] { _encounter.Sign.Glyph });

        private void OnEncounterAttempt(SignAttempt a)
        {
            if (_encounter == null || _encounterBusy) return;
            string glyph = _encounter.Sign.Glyph;
            Record(glyph, a);
            SignInputApply.Encounter(_encounter, a);
            int score = a.Score?.Score ?? 0;
            if (a.Result != AttemptResult.Ok || score < SignScoreTiers.Pass)
            {
                if (a.Result == AttemptResult.Wrong)
                {
                    _hintLevel = Mathf.Min(3, _hintLevel + 1);
                    _encounter.Hint = DemoSigns.Hint(glyph, _hintLevel);
                    _encounter.Confusion = ConfusionText(glyph);
                    if (_encounter.Kind == EncounterKind.Monster) Toast.Show("Tịt đòn! " + SignFeedback.For(a));
                    else Toast.Show("Rương vẫn khoá. " + SignFeedback.For(a));
                }
                else
                {
                    Toast.Show(SignFeedback.For(a));
                }
                encounter.Refresh();
                return;
            }

            _encounterBusy = true;
            _encounterLink.Sync();
            if (_encounter.Kind == EncounterKind.Chest)
            {
                encounter.Refresh();
                StartCoroutine(After(CloseDelay, FinishChest));
                return;
            }

            int damage = score >= SignScoreTiers.Perfect ? 14 : score >= SignScoreTiers.Strong ? 10 : 7;
            _encounter.TargetHp = Mathf.Max(0, _encounter.TargetHp - damage);
            Toast.Show($"{EncounterFormat.ScoreLabel(EncounterKind.Monster, score)}! Goblin −{damage} HP");
            encounter.Refresh();
            StartCoroutine(After(CloseDelay, _encounter.TargetHp <= 0 ? (Action)FinishGoblin : NextFightSign));
        }

        /// <summary>The next sign of the fight: C (not learned: taught on the spot), then the weakest letter.</summary>
        private void NextFightSign()
        {
            if (_encounter == null || !encounter.IsOpen) return;
            _fightTurn++;
            string glyph;
            string reason;
            if (_fightTurn == 1 && !_progress.Contains("C"))
            {
                glyph = "C";
                reason = "AI CHỌN · CHỮ MỚI";
            }
            else
            {
                var weak = _progress.Weakest(SignKind.Letter).FirstOrDefault();
                glyph = weak?.Glyph ?? "B";
                reason = weak != null ? "AI CHỌN · " + DemoProgress.WhyReview(weak) : "ÔN LẠI";
            }

            void Apply(string g, string r)
            {
                if (_encounter == null) return;
                SetEncounterSign(g, r);
                _attackElapsed = 0f;
                _encounterBusy = false;
                encounter.Refresh();
                _encounterLink.Sync();
            }

            if (_progress.Contains(glyph)) Apply(glyph, reason);
            else
                Require(glyph, $"Đòn tiếp theo cần chữ {glyph}, Pim chưa học. Học ngay tại trận!",
                    () => Apply(glyph, reason), () => Apply("B", "ÔN LẠI"));
        }

        private void FinishChest()
        {
            _chestOpened = true;
            encounter.Hide();
            if (_encounterSpot != null)
                foreach (var r in _encounterSpot.GetComponentsInChildren<SpriteRenderer>()) r.color = new Color(0.6f, 0.6f, 0.6f);
            Reward(10, 5, "Rương mở! +5 coin · +10 EXP");
        }

        private void FinishGoblin()
        {
            _goblinDefeated = true;
            encounter.Hide();
            if (_encounterSpot != null) _encounterSpot.gameObject.SetActive(false);
            Reward(25, 5, "Goblin bỏ chạy! +5 coin · +25 EXP");
        }

        private void OnEncounterClosed()
        {
            Time.timeScale = 1f;
            if (_encounter != null && !_encounterBusy) Toast.Show("Đã rời " + (_encounter.Kind == EncounterKind.Monster ? "trận" : "rương"));
            _encounter = null;
            _encounterBusy = false;
        }

        private void UpdateGoblinAttack()
        {
            if (_encounter == null || _encounter.Kind != EncounterKind.Monster || _encounterBusy || !encounter.IsOpen) return;
            var stack = UIScreenStack.Instance;
            if (stack == null || stack.Top != encounter) return; // paused while a lesson or the video is on top

            _attackElapsed += Time.unscaledDeltaTime;
            if (_attackElapsed >= GoblinAttackSeconds)
            {
                _attackElapsed = 0f;
                _progress.Hp = Mathf.Max(10, _progress.Hp - GoblinDamage);
                _encounter.PlayerHp = _progress.Hp;
                Toast.Show($"Goblin đánh trúng Pim · −{GoblinDamage} HP");
                encounter.Refresh();
                RefreshHud();
            }
            _encounter.AttackProgress = _attackElapsed / GoblinAttackSeconds;
            _encounter.AttackSecondsLeft = GoblinAttackSeconds - _attackElapsed;
            encounter.SetAttackTimer(_encounter.AttackProgress, _encounter.AttackSecondsLeft);
        }

        private void EncounterLive(SignLive live)
        {
            if (_encounter == null) return;
            bool recognizing = _encounter.Recognizing;
            string seen = _encounter.Recognized;
            int fps = _encounter.CameraFps;
            SignInputApply.EncounterLive(_encounter, live);
            if (recognizing != _encounter.Recognizing || seen != _encounter.Recognized || fps != _encounter.CameraFps)
                encounter.Refresh();
        }

        // ---- practice station: warm-up, weak spots, quick check ----

        private PracticeModel _practice;
        private List<(string glyph, string reason)> _plan = new List<(string, string)>();
        private int _turn;
        private int _sessionCorrect;
        private float _nextTurnAt = -1f;

        private void OpenStation()
        {
            var learned = _progress.LearnedSigns.ToList();
            if (learned.Count < 2)
            {
                Toast.Show("Trạm Luyện Tập: học ít nhất 2 ký hiệu rồi quay lại nhé");
                return;
            }
            _plan = BuildPlan(learned);
            _practice = new PracticeModel
            {
                Source = PracticeSource.Station,
                ExpToday = 0, ExpCap = 150, CoinToday = 0, CoinCap = 40,
                Phases = new List<PracticePhase>
                {
                    new PracticePhase { Name = "Khởi động", Turns = new List<AttemptResult> { AttemptResult.Next } },
                    new PracticePhase { Name = "Ôn điểm yếu", Turns = new List<AttemptResult> { AttemptResult.Empty, AttemptResult.Empty } },
                    new PracticePhase
                    {
                        Name = "Kiểm tra nhanh", HidesVideo = true,
                        Turns = new List<AttemptResult> { AttemptResult.Empty, AttemptResult.Empty },
                    },
                },
            };
            _turn = 0;
            _sessionCorrect = 0;
            _nextTurnAt = -1f;
            SetPracticeSign(_plan[0].glyph, _plan[0].reason, hint: true);
            practice.Show(_practice);
            _practiceLink.Sync();
        }

        /// <summary>
        /// 1 warm-up (the surest sign), 2 weak spots (lowest accuracy / last missed, from the log), 2 quick checks
        /// (others, no video, no hint).
        /// </summary>
        private List<(string glyph, string reason)> BuildPlan(List<DemoProgress.SignStats> learned)
        {
            var plan = new List<(string, string)>();
            var warm = learned.OrderByDescending(s => s.Accuracy).ThenByDescending(s => s.Correct).First();
            plan.Add((warm.Glyph, "Khởi động · ký hiệu Pim chắc tay nhất"));
            var weak = _progress.Weakest().Where(s => s != warm).Take(2).ToList();
            while (weak.Count < 2) weak.Add(weak.Count > 0 ? weak[0] : warm);
            foreach (var s in weak) plan.Add((s.Glyph, "Ôn điểm yếu · AI chọn vì " + DemoProgress.WhyReview(s).ToLowerInvariant()));
            var rest = learned.Where(s => s != warm && !weak.Contains(s)).OrderBy(_ => Random.value).ToList();
            if (rest.Count < 2) rest.AddRange(learned.OrderBy(_ => Random.value));
            foreach (var s in rest.Take(2)) plan.Add((s.Glyph, "Kiểm tra nhanh · ẩn video, không gợi ý"));
            return plan;
        }

        private void SetPracticeSign(string glyph, string reason, bool hint)
        {
            var s = _progress.Get(glyph);
            _practice.Sign = DemoSigns.Lesson(glyph);
            library.Fill(_practice.Sign);
            _practice.Subtitle = reason;
            _practice.Hint = hint ? DemoSigns.Hint(glyph, 1) : null;
            _practice.Medal = DemoProgress.Medal(s);
            _practice.LearnedAt = s?.LearnedAt;
            var top = s?.TopConfusion ?? default;
            _practice.OftenConfusedAs = top.Key;
            _practice.ConfusedCount = top.Value;
            var info = DemoSigns.Find(glyph);
            _practice.Confusables = string.IsNullOrEmpty(info?.ConfusableGlyph) ? new List<string>() : new List<string> { info.ConfusableGlyph };
            var (correctNeeded, accuracyNeeded) = DemoProgress.NextMedalNeeds(s);
            _practice.CorrectCount = s?.Correct ?? 0;
            _practice.CorrectNeeded = correctNeeded;
            _practice.Accuracy = Mathf.Max(0, s?.Accuracy ?? 0);
            _practice.AccuracyNeeded = accuracyNeeded;
            _practice.Mastery = (s?.Correct ?? 0) * Mathf.Max(0, s?.Accuracy ?? 0) / 100;
            _practice.Recent = s != null ? new List<AttemptResult>(s.Recent) : new List<AttemptResult>();
            _practice.SeenIn = string.IsNullOrEmpty(s?.LearnedAt) ? new List<string>() : new List<string> { s.LearnedAt };
            _practice.TopGlyph = "";
            _practice.HoldSeconds = 0f;
            _practice.Feedback = "";
        }

        private (SignKind kind, IReadOnlyList<string> targets) PracticeTargets() =>
            _practice?.Sign == null || _nextTurnAt >= 0f
                ? (SignKind.Word, Array.Empty<string>())
                : (_practice.Sign.Kind, new[] { _practice.Sign.Glyph });

        private void OnPracticeAttempt(SignAttempt a)
        {
            if (_practice == null || _nextTurnAt >= 0f) return;
            string glyph = _practice.Sign.Glyph;
            Record(glyph, a);
            SignInputApply.Practice(_practice, a);
            _practice.Accuracy = Mathf.Max(0, _progress.Get(glyph)?.Accuracy ?? 0);
            if (a.Result == AttemptResult.Ok) _sessionCorrect++;
            practice.Refresh();
            if (_practice.IsSession) _nextTurnAt = Time.unscaledTime + NextTurnDelay;
        }

        private void NextPracticeTurn(bool skip)
        {
            if (_practice == null || !practice.IsOpen || !_practice.IsSession) return;
            if (skip) _practice.Skip();
            _turn++;
            if (_turn >= _plan.Count)
            {
                int exp = 5 * _sessionCorrect;
                int total = _plan.Count;
                _practiced = true;
                practice.Hide();
                Reward(exp, _sessionCorrect, $"Xong lượt luyện: đúng {_sessionCorrect}/{total} · +{exp} EXP");
                return;
            }
            var (glyph, reason) = _plan[_turn];
            SetPracticeSign(glyph, reason, hint: _turn < 3);
            practice.Refresh();
            _practiceLink.Sync();
        }

        private void PracticeLive(SignLive live)
        {
            if (_practice == null) return;
            SignInputApply.PracticeLive(_practice, live);
            practice.Refresh();
        }

        /// <summary>Free practice of one sign (from the Sign Book, or the video button of a fight).</summary>
        private void OpenSinglePractice(string glyph)
        {
            if (!_progress.Contains(glyph))
            {
                Toast.Show(glyph + " chưa có trong Sổ");
                return;
            }
            _nextTurnAt = -1f;
            _practice = new PracticeModel { Source = PracticeSource.SignBook };
            SetPracticeSign(glyph, "Luyện tự do · không tính vào lượt trạm", hint: true);
            practice.Show(_practice);
            _practiceLink.Sync();
        }

        private void OnPracticeClosed()
        {
            _nextTurnAt = -1f;
            _practice = null;
            if (book.IsOpen) book.Show(BuildBookModel());
        }

        // ---- Sign Book ----

        private void OnMenu(HudMenu menu)
        {
            if (menu == HudMenu.SignBook) OpenBook();
            else Toast.Show(menu == HudMenu.Map ? "Bản đồ: chưa có trong bản demo" : "Nhiệm vụ đang làm ở góc phải màn hình");
        }

        private void OpenBook()
        {
            _bookOpened = true;
            RefreshHud();
            book.Show(BuildBookModel());
        }

        private SignBookModel BuildBookModel()
        {
            var model = new SignBookModel { Tab = SignBookTab.Words };
            foreach (var info in DemoSigns.All)
            {
                var s = _progress.Get(info.Glyph);
                bool learned = s != null && s.Learned;
                model.Entries.Add(new SignBookEntry
                {
                    Kind = info.Kind,
                    Glyph = info.Glyph,
                    Meaning = info.Meaning.Trim('“', '”'),
                    Learned = learned,
                    Medal = DemoProgress.Medal(s),
                    Accuracy = learned && s.Attempts > 0 ? s.Accuracy : -1,
                    ReviewTag = DemoProgress.ReviewTag(s),
                    SeenAt = info.SeenAt,
                    LearnedOrder = s?.LearnedOrder ?? 0,
                });
            }
            return model;
        }

        // ---- first-time tutorials (coach marks), once per run ----

        private readonly HashSet<string> _coached = new HashSet<string>();

        private void Coach(string id, params CoachStep[] steps)
        {
            if (!_coached.Add(id)) return;
            StartCoroutine(CoachSoon(steps));
        }

        // A frame later, so the popup under it has laid out what the frames point at.
        private IEnumerator CoachSoon(CoachStep[] steps)
        {
            yield return null;
            yield return null;
            coach.Show(steps);
        }

        private void CoachIntro()
        {
            Coach("intro",
                new CoachStep(null, "Chào mừng đến SignQuest!",
                    "Pim học ngôn ngữ ký hiệu bằng cách ký trước webcam. Mỗi ký hiệu học xong dùng được để nói chuyện, mở rương và đánh quái."),
                new CoachStep(() => Find(hud, "QuestTracker"), "Nhiệm vụ",
                    "Việc cần làm ở đây. Dòng đang sáng là việc tiếp theo, làm xong sẽ được gạch đi."),
                new CoachStep(() => guide.Arrow, "Đi theo mũi tên vàng",
                    "Mũi tên cạnh Pim luôn chỉ tới việc tiếp theo, kèm tên và khoảng cách. Đi bằng WASD hoặc phím mũi tên."),
                new CoachStep(() => Find(hud, "CameraPanel"), "Camera của bạn",
                    "Game nhìn tay bạn qua webcam. Ngồi chỗ đủ sáng, để cả bàn tay trong khung hình. Phím C ẩn/hiện."),
                new CoachStep(() => Find(hud, "SignBookButton"), "Sổ Ký Hiệu",
                    "Ký hiệu đã học nằm trong Sổ, kèm độ chính xác và những ký hiệu cần ôn. Phím B mở Sổ."),
                new CoachStep(null, "Bắt đầu nào!",
                    "Tới gần nhân vật hoặc đồ vật, khi hiện nút E thì bấm E. F1 xem lại các phím."));
        }

        private void CoachLesson()
        {
            Coach("lesson",
                new CoachStep(() => Find(learn, "VideoBox"), "Video mẫu",
                    "Xem người mẫu ký trước. Video lặp lại liên tục, phím F phóng to."),
                new CoachStep(() => Find(learn, "Camera"), "Đến lượt bạn",
                    "Đưa tay vào khung camera và ký theo mẫu. Mỗi lần ký, AI chấm điểm và nói bạn ký thành chữ gì."),
                new CoachStep(() => learn.GetComponentInChildren<AttemptDots>()?.transform as RectTransform, "Ký đúng 3 lần",
                    $"Mỗi lần đạt (từ {SignScoreTiers.Pass} điểm) sáng một chấm. Đủ 3 chấm là ký hiệu vào Sổ."),
                new CoachStep(() => Find(learn, "Details"), "Cách ký",
                    "Hình bàn tay, vị trí và chuyển động. Ký mãi chưa đạt thì đọc lại phần này."));
        }

        /// <summary>First active descendant named <paramref name="name"/>.</summary>
        private static RectTransform Find(Component root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<RectTransform>())
                if (t.name == name) return t;
            return null;
        }

        // ---- stage fallback: F5 right, F6 wrong, through the same handlers as the model ----

        private void Force(bool correct)
        {
            var top = UIScreenStack.Instance != null ? UIScreenStack.Instance.Top : null;
            if (top == null || !_routes.TryGetValue(top, out var route))
            {
                Toast.Show("Không có popup nào đang chờ ký");
                return;
            }
            var (kind, targets) = route.targets();
            if (targets == null || targets.Count == 0) return;
            string target = targets[0];
            var a = new SignAttempt
            {
                Result = correct ? AttemptResult.Ok : AttemptResult.Wrong,
                Mode = kind == SignKind.Letter ? AslMode.Alphabet : AslMode.Words,
                Target = target,
                ChoiceIndex = correct ? 0 : -1,
                Seen = correct ? target : WrongGuess(target, kind),
                Score = correct
                    ? new SignScoreResult { Score = 86, Confidence = 0.92f, Stability = 0.88f, Speed = 0.74f }
                    : new SignScoreResult { Score = 31, Confidence = 0.35f, Stability = 0.42f, Speed = 0.5f },
                Owner = _input.Owner,
            };
            Debug.Log("[Demo] Keyboard attempt (F5/F6): " + a);
            route.onAttempt(a);
        }

        private static string WrongGuess(string target, SignKind kind)
        {
            var info = DemoSigns.Find(target);
            if (!string.IsNullOrEmpty(info?.ConfusableGlyph)) return info.ConfusableGlyph;
            if (kind == SignKind.Letter) return target == "A" ? "S" : "A";
            return target == "NO" ? "YES" : "NO";
        }

        private static IEnumerator After(float seconds, Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            action();
        }
    }
}
