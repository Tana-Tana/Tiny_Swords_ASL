using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SignQuest.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SignQuest.Game
{
    /// <summary>
    /// The game's entry point: loads the map and the chapter's content scene, the save (or a new game), and wires
    /// the services, the popup flows, the HUD and the interactables together. No quest content lives here.
    /// </summary>
    public sealed class Game : MonoBehaviour
    {
        [Header("Screens")]
        [SerializeField] private HudExploreScreen hud;
        [SerializeField] private LearnSignScreen learn;
        [SerializeField] private PracticeScreen practice;
        [SerializeField] private EncounterScreen encounter;
        [SerializeField] private DialogueScreen dialogue;
        [SerializeField] private SignBookScreen book;
        [SerializeField] private ShrineScreen shrine;
        [SerializeField] private DungeonWarningScreen dungeon;
        [SerializeField] private AcademyScreen academy;
        [SerializeField] private NewAreaBanner banner;
        [SerializeField] private RegionTracker regions;
        [SerializeField] private QuestGuide guide;
        [SerializeField] private CoachMarks coach;
        [SerializeField] private InteractionController interaction;
        [SerializeField] private GameObject help;

        [Header("Content")]
        [SerializeField] private SignCatalogAsset catalog;
        [SerializeField] private SignVideoLibrary videos;
        [SerializeField] private List<QuestDefinition> quests = new List<QuestDefinition>();
        [SerializeField] private string firstQuest = "M01";
        [SerializeField] private string areaName = "Làng Khởi Đầu";

        [Header("World")]
        [SerializeField] private string mapScenePath = "Assets/_GAME/Scenes/Map.unity";
        [SerializeField] private string contentScenePath = "Assets/_GAME/Scenes/Chapter01_Content.unity";
        [SerializeField] private string playerName = "Player";

        private GameContext _ctx;
        private GameFlows _flows;
        private SaveService _save;
        private ExploreHudModel _hudModel;
        private Transform _player;
        private Action<LastSignInfo> _onFreeSign;
        private GameStart _start = new GameStart();
        private string _saveFile = DefaultSaveFile;

        public const string DefaultSaveFile = "save.json";

        /// <summary>First-time tutorials (coach marks); a save that lists them skips them.</summary>
        public static readonly string[] TutorialIds = { "intro", "lesson" };

        /// <summary>How the next load of this scene starts; read (and cleared) in <c>Start</c>.</summary>
        public static GameStart Next;

        /// <summary>Shared by the old and the new scene's Game: closed from Restart until the new scene starts.</summary>
        private static RestartGate _restarts = new RestartGate();

        // Domain reload is off in this project (Enter Play Mode Options): statics survive between Play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode()
        {
            Next = null;
            _restarts = new RestartGate();
        }

        /// <summary>Where the save and the learning log live.</summary>
        public static string DataDirectory => Path.Combine(Application.persistentDataPath, "SignQuest");

        public GameContext Context => _ctx;
        /// <summary>Pim, once the map has loaded.</summary>
        public Transform Player => _player;
        /// <summary>The save file name this session reads and writes.</summary>
        public string SaveFile => _saveFile;
        /// <summary>The <see cref="GameStart.Label"/> this session started with (null for a plain start).</summary>
        public string StartLabel => _start.Label;

        /// <summary>"+10 EXP · +5 coin" (parts that are zero left out).</summary>
        private static string RewardText(int exp, int coins) =>
            exp > 0 && coins > 0 ? $"+{exp} EXP · +{coins} coin" : exp > 0 ? $"+{exp} EXP" : $"+{coins} coin";
        public GameFlows Flows => _flows;

        private void Awake()
        {
            LoadAdditive(mapScenePath);
            LoadAdditive(contentScenePath);
        }

        private void Start()
        {
            var input = SignInputService.Instance;
            if (input == null)
            {
                Debug.LogError("[Game] The scene needs the SignInput prefab", this);
                enabled = false;
                return;
            }

            _start = Next ?? new GameStart();
            Next = null;
            _restarts.Started();
            _saveFile = string.IsNullOrEmpty(_start.SaveFile) ? DefaultSaveFile : _start.SaveFile;
            string dir = DataDirectory;
            var signs = catalog.Build();
            _save = new SaveService(Path.Combine(dir, _saveFile));
            PlayerProgress progress;
            if (_start.Progress != null) progress = PlayerProgress.FromSave(_start.Progress, signs);
            else if (!_save.TryLoad(signs, out progress)) progress = new PlayerProgress(signs);
            // First launch on a new calendar day: a new play day (the world restores itself when it loads).
            if (DayClock.Login(progress, DateTime.Today)) StartCoroutine(After(1.5f, () => Toast.Show(NewDayToast)));

            var events = new GameEvents();
            _ctx = new GameContext
            {
                Input = input,
                Catalog = signs,
                Progress = progress,
                Queue = new SignQueue(progress, signs, _start.QueueOverride),
                Events = events,
                Quests = new QuestLog(progress, events, quests.Where(q => q != null).Select(q => q.ToData()).ToList()),
                Log = new LearningLog(Path.Combine(dir, "learning_log.jsonl")),
                Videos = videos,
                RefreshHud = RefreshHud,
                After = (seconds, action) => StartCoroutine(After(seconds, action)),
            };
            _ctx.Log.Attach(progress, () => _ctx.Quests.Current?.Id ?? "", () => _ctx.Source);
            Debug.Log("[Game] Save: " + _save.Path + " · learning log: " + _ctx.Log.Path);

            _flows = new GameFlows { Lessons = new LessonFlow(_ctx, learn), Practice = new PracticeFlow(_ctx, practice) };
            _flows.Encounter = new EncounterFlow(_ctx, encounter, _flows.Lessons, _flows.Practice);
            _flows.Dialogue = new DialogueFlow(_ctx, dialogue, _flows.Lessons, _flows.Practice);
            _flows.Book = new BookFlow(_ctx, book, _flows.Practice);
            if (shrine != null) _flows.Shrine = new ShrineFlow(_ctx, shrine, _flows.Encounter, () => _save.Save(_ctx.Progress));
            if (academy != null) _flows.Academy = new AcademyFlow(_ctx, academy, _flows.Lessons, _flows.Practice);
            if (dungeon != null) _flows.DungeonGate = new DungeonGateFlow(_ctx, dungeon);

            _ctx.Quests.Changed += RefreshHud;
            _ctx.Quests.StepStarted += step =>
            {
                if (!string.IsNullOrEmpty(step.StartToast)) Toast.Show(step.StartToast);
            };
            _ctx.Quests.QuestCompleted += q => Toast.Show($"Hoàn thành {q.Id} · {q.Title}");
            _ctx.Quests.StepRewarded += (step, levelled) =>
            {
                RefreshHud();
                Toast.Show(RewardText(step.RewardExp, step.RewardCoins));
                if (levelled) Toast.Show($"Lên cấp {_ctx.Progress.Level}!");
            };
            progress.Recorded += (glyph, a) =>
            {
                _hudModel.LastSign = new LastSignInfo
                {
                    Glyph = a.Result == AttemptResult.Ok ? glyph : string.IsNullOrEmpty(a.Seen) ? "?" : a.Seen,
                    Score = a.Score?.Score ?? 0,
                };
                hud.Refresh();
            };
            if (_ctx.Quests.Current == null) _ctx.Quests.Start(firstQuest);

            _hudModel = new ExploreHudModel { AreaName = areaName };
            hud.Show(_hudModel);
            hud.MinimapVisible = false; // no minimap picture yet; N still shows the empty frame
            RefreshHud();
            hud.MenuRequested += OnMenu;
            input.FreeRecognition = hud.CameraVisible;
            hud.CameraVisibilityChanged += visible => input.FreeRecognition = visible;
            _onFreeSign = sign =>
            {
                _hudModel.LastSign = sign;
                hud.Refresh();
            };
            input.FreeSignRecognized += _onFreeSign;
            InvokeRepeating(nameof(RefreshHudFps), 1f, 1f);
            learn.Opened += _ => CoachLesson();

            help.SetActive(false);
        }

        private const string NewDayToast = "Ngày mới! Rương Ôn đã hồi, ký hiệu cũ đến hạn ôn";

        /// <summary>"New login" without waiting for tomorrow (the demo's F7, plan 3): next play day, world refreshed.</summary>
        public void NewDay()
        {
            if (_ctx == null) return;
            _ctx.Progress.NewDay();
            if (_player != null) interaction.Rescan();
            RefreshHud();
            Toast.Show(NewDayToast);
        }

        /// <summary>Deletes the save and starts over from the first quest (false: a reload is already under way).</summary>
        public bool NewGame()
        {
            if (!_restarts.TryBegin(_player != null)) return false;
            _save.Delete();
            Reload(new GameStart());
            return true;
        }

        /// <summary>
        /// Reloads this scene (map and content come back fresh) starting as <paramref name="start"/> says. A start
        /// without a save file keeps this session's file. False, and nothing happens, while the map is still loading
        /// or another reload is under way.
        /// </summary>
        public bool Restart(GameStart start)
        {
            if (!_restarts.TryBegin(_player != null)) return false;
            Reload(start);
            return true;
        }

        private void Reload(GameStart start)
        {
            start ??= new GameStart();
            if (string.IsNullOrEmpty(start.SaveFile)) start.SaveFile = _saveFile;
            Next = start;
            string path = gameObject.scene.path;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(Path.GetFileNameWithoutExtension(path));
#endif
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (_onFreeSign != null && SignInputService.Instance != null) SignInputService.Instance.FreeSignRecognized -= _onFreeSign;
            _flows?.Dispose();
        }

        private void Update()
        {
            if (_ctx == null) return;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.f1Key.wasPressedThisFrame) help.SetActive(!help.activeSelf);
            }
            _flows.Encounter.Tick(Time.unscaledDeltaTime);
            _flows.Practice.Tick();
            _flows.Dialogue.Tick();

            if (_player == null) FindWorld();
            UpdateGuide();
        }

        // ---- world ----

        private static void LoadAdditive(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            var scene = SceneManager.GetSceneByPath(path);
            if (scene.IsValid() && scene.isLoaded) return;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Additive));
#else
            SceneManager.LoadSceneAsync(Path.GetFileNameWithoutExtension(path), LoadSceneMode.Additive);
#endif
        }

        private void FindWorld()
        {
            var go = GameObject.Find(playerName);
            if (go == null || FindObjectsByType<Interactable>(FindObjectsSortMode.None).Length == 0) return;
            _player = go.transform;
            interaction.Init(_ctx, _flows, _player);
            WakeAtShrine();
            if (_start.HasPosition) PlayerWarp.To(_player, _start.Position, _start.Level);
            if (regions != null)
                regions.Init(_ctx, _player, banner, area =>
                {
                    _hudModel.AreaName = area;
                    hud.Refresh();
                });
            StartCoroutine(After(0.6f, CoachIntro)); // once the camera has settled on Pim
        }

        /// <summary>Saved at a shrine: Pim starts next to it (otherwise where the map puts him, at Bà Vú's).</summary>
        private void WakeAtShrine()
        {
            string id = _ctx.Progress.RespawnId;
            if (string.IsNullOrEmpty(id)) return;
            var spot = interaction.Everything.OfType<ShrineSpot>().FirstOrDefault(s => s.EventId == id);
            if (spot != null) PlayerWarp.To(_player, spot.RespawnPosition, spot.RespawnLevel);
        }

        /// <summary>The arrow points at whatever completes the current quest step.</summary>
        private void UpdateGuide()
        {
            if (_player == null) return;
            string target = _ctx.Quests.CurrentTarget;
            var spot = interaction.Find(target);
            if (spot != null) guide.Follow(_player, spot.transform, spot.DisplayName);
            else if (target == "book:open") guide.Point(Find(hud, "SignBookButton"));
            else guide.Clear();
        }

        // ---- HUD ----

        private void RefreshHud()
        {
            if (_hudModel == null) return;
            var p = _hudModel.Player;
            var progress = _ctx.Progress;
            p.Level = progress.Level;
            p.Hp = progress.Hp;
            p.HpMax = progress.HpMax;
            p.Exp = progress.Exp;
            p.ExpMax = progress.ExpMax;
            p.Coins = progress.Coins;
            _hudModel.Quest = _ctx.Quests.Tracker();
            hud.Refresh();
        }

        private void RefreshHudFps()
        {
            int fps = _ctx.Input.Live.Fps;
            if (_hudModel.CameraFps == fps) return;
            _hudModel.CameraFps = fps;
            hud.Refresh();
        }

        private void OnMenu(HudMenu menu)
        {
            if (menu == HudMenu.SignBook) _flows.Book.Open();
            else Toast.Show(menu == HudMenu.Map ? "Bản đồ: chưa có" : "Nhiệm vụ đang làm ở góc phải màn hình");
        }

        // ---- first-time tutorials ----

        private void Coach(string id, params CoachStep[] steps)
        {
            if (!_ctx.Progress.CoachSeen.Add(id)) return;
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
            Coach(TutorialIds[0],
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
            Coach(TutorialIds[1],
                new CoachStep(() => Find(learn, "VideoBox"), "Video mẫu",
                    "Xem người mẫu ký trước. Video lặp lại liên tục, phím F phóng to."),
                new CoachStep(() => Find(learn, "Camera"), "Đến lượt bạn",
                    "Đưa tay vào khung camera và ký theo mẫu. Mỗi lần ký, AI chấm điểm và nói bạn ký thành chữ gì."),
                new CoachStep(() => learn.GetComponentInChildren<AttemptDots>()?.transform as RectTransform, "Ký đúng 3 lần",
                    $"Mỗi lần đạt (từ {SignScoreTiers.Pass} điểm) sáng một chấm. Đủ 3 chấm là ký hiệu vào Sổ."),
                new CoachStep(() => Find(learn, "Details"), "Cách ký",
                    "Hình bàn tay, vị trí và chuyển động. Ký mãi chưa đạt thì đọc lại phần này."));
        }

        private static RectTransform Find(Component root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<RectTransform>())
                if (t.name == name) return t;
            return null;
        }

        private static IEnumerator After(float seconds, Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            action();
        }
    }
}
