using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SignQuest;
using SignQuest.Game;
using SignQuest.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Combat test bench (CombatDemo.unity): the real map, Pim, one goblin spawned near him and the real encounter popup
/// with the webcam recognizer, wired without quests or a save. Walk up to the goblin, dodge its wind-ups with Space,
/// press E and sign. Keys: 1–4 force a Miss / Normal / Strong / Perfect blow, F5/F6 a right / wrong sign, R a new
/// goblin, H heals Pim. Built by Tools > SignQuest > Combat > Build Combat Demo Scene.
/// </summary>
public sealed class CombatDemo : MonoBehaviour
{
    [Header("Screens")]
    [SerializeField] private EncounterScreen encounter;
    [SerializeField] private LearnSignScreen learn;
    [SerializeField] private PracticeScreen practice;
    [SerializeField] private InteractionController interaction;

    [Header("Content")]
    [SerializeField] private SignCatalogAsset catalog;
    [SerializeField] private SignVideoLibrary videos;
    [SerializeField] private GameObject goblinPrefab;
    [SerializeField] private string mapScenePath = "Assets/_GAME/Scenes/Map.unity";
    [Tooltip("Ký hiệu của các đòn, theo thứ tự (đã học sẵn). Ký hiệu model không có bị bỏ qua.")]
    [SerializeField] private string[] signs = { "B", "O", "A", "L", "Y", "C" };
    [SerializeField] private int goblinHp = 30;
    [SerializeField] private float popupAttackSeconds = 14f;
    [SerializeField] private int popupAttackDamage = 10;

    private GameContext ctx;
    private GameFlows flows;
    private Transform player;
    private ElevationManager elevation;
    private GameObject goblin;
    private int spawned;
    private string[] fightSigns = new string[0];

    /// <summary>The running demo (debug menu: Tools > SignQuest > Combat > Debug).</summary>
    public static CombatDemo Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
        var scene = SceneManager.GetSceneByPath(mapScenePath);
        if (scene.IsValid() && scene.isLoaded) return;
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(mapScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
#else
        SceneManager.LoadSceneAsync(Path.GetFileNameWithoutExtension(mapScenePath), LoadSceneMode.Additive);
#endif
    }

    private void Start()
    {
        var input = SignInputService.Instance;
        if (input == null || catalog == null)
        {
            Debug.LogError("[CombatDemo] Cần prefab SignInput và SignCatalog trong scene (chạy lại builder)", this);
            enabled = false;
            return;
        }
        var book = catalog.Build();
        var progress = new PlayerProgress(book);
        fightSigns = signs.Select(s => book.Resolve(s, null)).Where(s => s != null).Distinct().ToArray();
        if (fightSigns.Length == 0) fightSigns = book.Usable(SignKind.Letter).Take(5).Select(s => s.Glyph).ToArray();
        foreach (var glyph in fightSigns) progress.Add(glyph); // learned already: no lesson in the middle of the test
        var events = new GameEvents();
        string dir = Path.Combine(Application.persistentDataPath, "SignQuest");
        ctx = new GameContext
        {
            Input = input,
            Catalog = book,
            Progress = progress,
            Queue = new SignQueue(progress, book),
            Events = events,
            Quests = new QuestLog(progress, events, new List<QuestData>()),
            Log = new LearningLog(Path.Combine(dir, "combat_demo_log.jsonl")),
            Videos = videos,
            After = (seconds, action) => StartCoroutine(After(seconds, action)),
        };
        flows = new GameFlows { Lessons = new LessonFlow(ctx, learn), Practice = new PracticeFlow(ctx, practice) };
        flows.Encounter = new EncounterFlow(ctx, encounter, flows.Lessons, flows.Practice);
        CombatStage.Context = ctx;
        Debug.Log("[CombatDemo] Ký hiệu trận: " + string.Join(", ", fightSigns));
    }

    // ---- debug hooks (menu items, screenshots) ----

    /// <summary>Puts Pim next to the goblin and starts the sign fight.</summary>
    public void DebugEngage()
    {
        if (goblin == null || player == null) return;
        player.position = goblin.transform.position + Vector3.left * 1.6f;
        goblin.GetComponent<MonsterSpot>().Interact(ctx, flows);
    }

    /// <summary>Puts Pim inside the goblin's reach so it winds up and swings.</summary>
    public void DebugProvoke()
    {
        if (goblin == null || player == null) return;
        player.position = goblin.transform.position + Vector3.left * 1.2f;
    }

    public void DebugTimeOut() => flows?.Encounter.DebugTimeOut();

    public bool DebugForce(int score) => flows != null && flows.Encounter.TryForceScore(score);

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
        if (CombatStage.Context == ctx) CombatStage.Context = null;
        flows?.Dispose();
    }

    private void Update()
    {
        if (ctx == null) return;
        flows.Encounter.Tick(Time.unscaledDeltaTime);
        flows.Practice.Tick();

        if (player == null)
        {
            var go = GameObject.Find("Player");
            if (go == null) return;
            player = go.transform;
            elevation = FindFirstObjectByType<ElevationManager>();
            SpawnGoblin();
            interaction.Init(ctx, flows, player);
            CombatBootstrap.Scan();
            Toast.Show("Demo combat: lại gần goblin · Space lướt né vùng đỏ · E để đánh bằng ký hiệu");
        }

        var k = Keyboard.current;
        if (k == null) return;
        if (k.digit1Key.wasPressedThisFrame) flows.Encounter.TryForceScore(40);
        if (k.digit2Key.wasPressedThisFrame) flows.Encounter.TryForceScore(68);
        if (k.digit3Key.wasPressedThisFrame) flows.Encounter.TryForceScore(82);
        if (k.digit4Key.wasPressedThisFrame) flows.Encounter.TryForceScore(96);
        if (k.f5Key.wasPressedThisFrame) flows.Encounter.TryForce(true);
        if (k.f6Key.wasPressedThisFrame) flows.Encounter.TryForce(false);
        if (k.rKey.wasPressedThisFrame && !GameplayInput.Blocked)
        {
            SpawnGoblin();
            interaction.Rescan();
        }
    }

    private void SpawnGoblin()
    {
        if (goblin != null) Destroy(goblin);
        if (goblinPrefab == null)
        {
            Debug.LogError("[CombatDemo] Thiếu prefab goblin", this);
            return;
        }
        spawned++;
        var at = SpawnPoint();
        goblin = Instantiate(goblinPrefab, at, Quaternion.identity);
        goblin.name = "Goblin_Demo" + spawned;
        goblin.transform.localScale = Vector3.one * 0.75f; // as the content scene's goblins
        var spot = goblin.AddComponent<MonsterSpot>();
        spot.Setup("Goblin", "Đánh Goblin", "defeat:goblin-demo-" + spawned, 2f);
        spot.SetupFight(fightSigns, new string[0], "demo combat");
        spot.SetupStats(goblinHp, popupAttackSeconds, popupAttackDamage, 2, 20, 5);
        goblin.AddComponent<GoblinBrain>();
    }

    /// <summary>A free spot 3.5–5 units from Pim on his height level (falls back to his right).</summary>
    private Vector3 SpawnPoint()
    {
        Vector2 p = player.position;
        int level = elevation != null ? elevation.CurrentLevel : 0;
        var filter = new ContactFilter2D { useTriggers = false };
        var hits = new Collider2D[4];
        for (float r = 4f; r <= 6f; r += 1f)
        for (int i = 0; i < 16; i++)
        {
            float a = i / 16f * Mathf.PI * 2f;
            var c = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            if (elevation != null && (!elevation.IsWalkable(c, level) || !elevation.IsWalkable(c + Vector2.right * 0.4f, level) ||
                                      !elevation.IsWalkable(c - Vector2.right * 0.4f, level)))
                continue;
            int n = Physics2D.OverlapCircle(c, 0.35f, filter, hits);
            bool free = true;
            for (int j = 0; j < n; j++)
                if (hits[j] != null && (elevation == null || !elevation.IsLevelCollider(hits[j])) && hits[j].GetComponentInParent<Player>() == null)
                    free = false;
            if (free) return c;
        }
        return p + Vector2.right * 3f;
    }

    private void OnGUI()
    {
        if (ctx == null) return;
        var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 13, richText = true };
        GUI.Box(new Rect(10, Screen.height - 150, 330, 140),
            "<b>COMBAT DEMO</b>\n" +
            "WASD đi · <b>Space</b> lướt né · <b>E</b> vào trận\n" +
            "Trong trận: ký bằng camera · Tab gợi ý · Esc thoát\n" +
            "<b>1</b> Tịt · <b>2</b> Thường · <b>3</b> Mạnh · <b>4</b> Perfect\n" +
            "F5 / F6 đúng / sai · <b>R</b> goblin mới · <b>H</b> hồi máu\n" +
            $"HP Pim: {ctx.Progress.Hp} / {ctx.Progress.HpMax} · Ký hiệu: {string.Join(" ", fightSigns)}", style);
    }

    private static IEnumerator After(float seconds, System.Action action)
    {
        yield return new WaitForSecondsRealtime(seconds);
        action();
    }
}
