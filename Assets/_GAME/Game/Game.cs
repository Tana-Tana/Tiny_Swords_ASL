using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SignQuest.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using SignQuest.Audio;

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
        [Tooltip("T0: kiểm tra camera trước bước đầu tiên của M01")]
        [SerializeField] private CameraCheckScreen cameraCheck;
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
        private SoundHooks _sound;
        private Tutorial _tutorial;
        private SaveService _save;
        private ExploreHudModel _hudModel;
        private Transform _player;
        private Action<LastSignInfo> _onFreeSign;
        private GameStart _start = new GameStart();
        private string _saveFile = DefaultSaveFile;

        public const string DefaultSaveFile = "save.json";

        /// <summary>Tutorial parts (coach marks, <see cref="TutorialScript"/>); a save that lists them skips them.</summary>
        public static readonly string[] TutorialIds = TutorialScript.AllIds;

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
            CombatStage.Context = _ctx;
            Debug.Log("[Game] Save: " + _save.Path + " · learning log: " + _ctx.Log.Path);

            _flows = new GameFlows { Lessons = new LessonFlow(_ctx, learn), Practice = new PracticeFlow(_ctx, practice) };
            _flows.Encounter = new EncounterFlow(_ctx, encounter, _flows.Lessons, _flows.Practice);
            _flows.Dialogue = new DialogueFlow(_ctx, dialogue, _flows.Lessons, _flows.Practice);
            _flows.Book = new BookFlow(_ctx, book, _flows.Practice);
            if (shrine != null) _flows.Shrine = new ShrineFlow(_ctx, shrine, _flows.Encounter, () => _save.Save(_ctx.Progress));
            if (academy != null) _flows.Academy = new AcademyFlow(_ctx, academy, _flows.Lessons, _flows.Practice);
            if (dungeon != null) _flows.DungeonGate = new DungeonGateFlow(_ctx, dungeon);
            _flows.CameraCheck = new CameraCheckFlow(_ctx, cameraCheck);
            _sound = new SoundHooks(_ctx, SoundOut.Instance);
            if (regions != null) _sound.Attach(regions);

            _ctx.Quests.Changed += RefreshHud;
            _ctx.Quests.StepStarted += step =>
            {
                if (!string.IsNullOrEmpty(step.StartToast)) Toast.Show(step.StartToast);
            };
            _ctx.Quests.QuestCompleted += q => Toast.Show($"Hoàn thành {q.Id} · {q.Title}");
            _ctx.Quests.StepRewarded += (step, levelled) =>
            {
                _ctx.ShowReward(_ctx.Quests.RewardBefore, step.RewardExp, step.RewardCoins, RewardOrigin.Quest);
                RefreshHud();
            };
            RewardFx.LevelReached += OnLevelReached;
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
            _tutorial = new Tutorial(_ctx, _flows, coach, new TutorialScreens
            {
                Hud = hud, Learn = learn, Dialogue = dialogue, Encounter = encounter, Practice = practice, Academy = academy,
                Shrine = shrine, Book = book, Dungeon = dungeon, Guide = guide,
            }, _flows.CameraCheck);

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

        /// <summary>A level reached during a reward show: Pim's level-up burst in the world.</summary>
        private static void OnLevelReached(int level)
        {
            var pim = CombatStage.World?.Pim;
            if (pim != null) CombatStage.World.Spawn("levelup.nova", pim.position);
        }

        private void OnDestroy()
        {
            RewardFx.LevelReached -= OnLevelReached;
            Time.timeScale = 1f;
            if (CombatStage.Context == _ctx) CombatStage.Context = null;
            if (_onFreeSign != null && SignInputService.Instance != null) SignInputService.Instance.FreeSignRecognized -= _onFreeSign;
            _tutorial?.Dispose();
            _sound?.Dispose();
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
            _flows.CameraCheck.Tick(Time.unscaledDeltaTime);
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
            StartCoroutine(After(0.6f, _tutorial.Begin)); // once the camera has settled on Pim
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
            else if (target == "book:open") guide.Point(TutorialScript.Find(hud, "SignBookButton"));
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

        private static IEnumerator After(float seconds, Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            action();
        }
    }
}
