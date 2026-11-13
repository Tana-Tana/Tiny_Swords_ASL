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
        [SerializeField] private QuestGuide guide;
        [SerializeField] private CoachMarks coach;
        [SerializeField] private InteractionController interaction;
        [SerializeField] private GameObject help;
        [SerializeField] private GameObject debugPanel;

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

        public GameContext Context => _ctx;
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

            string dir = Path.Combine(Application.persistentDataPath, "SignQuest");
            var signs = catalog.Build();
            _save = new SaveService(Path.Combine(dir, "save.json"));
            if (!_save.TryLoad(signs, out var progress)) progress = new PlayerProgress(signs);

            var events = new GameEvents();
            _ctx = new GameContext
            {
                Input = input,
                Catalog = signs,
                Progress = progress,
                Queue = new SignQueue(progress, signs),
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

            _ctx.Quests.Changed += RefreshHud;
            _ctx.Quests.StepStarted += step =>
            {
                if (!string.IsNullOrEmpty(step.StartToast)) Toast.Show(step.StartToast);
            };
            _ctx.Quests.QuestCompleted += q => Toast.Show($"Hoàn thành {q.Id} · {q.Title}");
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
            input.FreeSignRecognized += sign =>
            {
                _hudModel.LastSign = sign;
                hud.Refresh();
            };
            InvokeRepeating(nameof(RefreshHudFps), 1f, 1f);
            learn.Opened += _ => CoachLesson();

            help.SetActive(false);
            debugPanel.SetActive(false);
        }

        private void OnApplicationQuit()
        {
            // Until shrines save (plan 2), progress is kept when the game closes.
            if (_ctx != null) _save.Save(_ctx.Progress);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            _flows?.Dispose();
        }

        private void Update()
        {
            if (_ctx == null) return;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.f1Key.wasPressedThisFrame) help.SetActive(!help.activeSelf);
                if (keyboard.f2Key.wasPressedThisFrame) debugPanel.SetActive(!debugPanel.activeSelf);
                if (keyboard.f5Key.wasPressedThisFrame) Force(true);
                if (keyboard.f6Key.wasPressedThisFrame) Force(false);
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
            StartCoroutine(After(0.6f, CoachIntro)); // once the camera has settled on Pim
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

        // ---- stage fallback (plan 3 moves this to DemoTools) ----

        private void Force(bool correct)
        {
            if (_flows.TryForce(correct)) Debug.Log("[Game] Keyboard attempt (F5/F6): " + (correct ? "right" : "wrong"));
            else Toast.Show("Không có popup nào đang chờ ký");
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
