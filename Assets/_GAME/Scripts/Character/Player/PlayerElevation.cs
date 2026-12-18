using System.Collections;
using Assets.HeroEditor4D.Common.Scripts.CharacterScripts;
using Assets.HeroEditor4D.Common.Scripts.Enums;
using UnityEngine;
using UnityEngine.Rendering;

// Cảm giác lên/xuống tầng cho Player:
//   - qua cầu thang (ElevationManager đổi tầng): nảy người + anim Jump, vẫn đi tiếp bình thường.
//   - giữ phím đi vào mép tầng hiện tại (4 hướng): nhảy xuống tầng dưới theo đường cong, đáp có bụi;
//     map bật climbWalls (không cầu thang): giữ phím đi vào vách / mép tầng trên thì nhảy lên.
//   - sorting: Default (sắp theo trục Y với prop); đứng ngay phía Bắc mép tầng cao hơn thì nằm dưới tilemap tầng đó.
[RequireComponent(typeof(Player))]
public class PlayerElevation : MonoBehaviour
{
    [Header("Cầu thang")]
    [Tooltip("Độ cao nảy người khi bước lên / xuống tầng qua cầu thang (đơn vị world).")]
    [SerializeField] private float stairHopHeight = 0.22f;
    [SerializeField] private float stairHopDuration = 0.26f;

    [Header("Nhảy qua mép / vách")]
    [Tooltip("Giữ phím đi vào mép / vách bao lâu thì nhảy (giây). Tránh lỡ tay nhảy khi chỉ chạm vách.")]
    [SerializeField] private float ledgeHoldTime = 0.05f;
    [Tooltip("Nhảy xuống: đỉnh đường cong (đơn vị world), cộng thêm trên quãng rơi.")]
    [SerializeField] private float ledgeJumpHeight = 0.45f;
    [SerializeField] private float ledgeJumpDuration = 0.3f;
    [Tooltip("Nhảy lên tầng trên (ElevationManager bật climbWalls): đỉnh đường cong, cộng thêm trên quãng leo.")]
    [SerializeField] private float climbJumpHeight = 0.4f;
    [SerializeField] private float climbJumpDuration = 0.3f;

    [Header("Hiệu ứng")]
    [Tooltip("Animator bụi khi đáp (Tiny Swords/Particle FX/Dust 1).")]
    [SerializeField] private RuntimeAnimatorController landingDust;
    [SerializeField] private float dustScale = 0.6f;

    /// <summary>Above every prop / character on the actor layer (they sort by Y around 0), below combat FX.</summary>
    public const int TopOrder = 5000;

    private Player player;
    private Rigidbody2D rb;
    private SortingGroup group;
    private AnimationManager animationManager;
    private ElevationManager elevation;
    private Transform[] visuals;
    private float hopHeight;
    private float ledgeTimer;
    private Vector2Int pushing;
    private Coroutine hop;

    private void Awake()
    {
        player = GetComponent<Player>();
        rb = GetComponent<Rigidbody2D>();
        group = GetComponent<SortingGroup>();
        animationManager = GetComponent<AnimationManager>();

        // chỉ nhấc thân nhân vật, bóng (Shadow) ở lại dưới đất
        var character = GetComponent<Character4D>();
        visuals = character
            ? new[] { character.Front.transform, character.Back.transform, character.Left.transform, character.Right.transform }
            : new Transform[0];
    }

    private void Start()
    {
        elevation = FindAnyObjectByType<ElevationManager>();
        if (elevation) elevation.LevelChanged += OnLevelChanged;
    }

    private void OnDestroy()
    {
        if (elevation) elevation.LevelChanged -= OnLevelChanged;
    }

    private void FixedUpdate()
    {
        var dir = PushDirection();
        if (dir == Vector2Int.zero || dir != pushing)
        {
            pushing = dir;
            ledgeTimer = 0f;
            return;
        }

        ledgeTimer += Time.fixedDeltaTime;
        if (ledgeTimer < ledgeHoldTime) return;

        ledgeTimer = 0f;
        if (elevation.TryFindJump(rb.position, dir, player.Feet.bounds.size, out var landing, out var level))
            StartCoroutine(JumpRoutine(landing, level));
    }

    // hướng (4 hướng) đang đi thẳng vào vách / mép; đi chéo hay không bị chặn -> zero
    private Vector2Int PushDirection()
    {
        if (!elevation || player.Airborne || !player.IsMoving || !player.Feet) return Vector2Int.zero;
        var m = player.MoveDirection;
        Vector2Int dir;
        if (Mathf.Abs(m.y) >= 0.7f) dir = new Vector2Int(0, m.y > 0 ? 1 : -1);
        else if (Mathf.Abs(m.x) >= 0.7f) dir = new Vector2Int(m.x > 0 ? 1 : -1, 0);
        else return Vector2Int.zero;
        return player.PushingAgainst(dir) ? dir : Vector2Int.zero;
    }

    private void LateUpdate()
    {
        foreach (var v in visuals) v.localPosition = Vector3.up * hopHeight;

        if (!group) return;
        var (layer, order) = elevation && !player.Airborne
            ? elevation.SortingFor(transform.position, elevation.CurrentLevel)
            : (ElevationManager.ActorLayer, 0);
        // Pim is always drawn on top of everything on his own level (props, soldiers, monsters); only the tilemap of a
        // higher level in front of him (BehindOrder) still hides him.
        if (layer == ElevationManager.ActorLayer) order = TopOrder;
        if (group.sortingLayerName != layer) group.sortingLayerName = layer;
        if (group.sortingOrder != order) group.sortingOrder = order;
    }

    private void OnLevelChanged(int from, int to)
    {
        if (player.Airborne) return;   // nhảy mép vách tự lo hiệu ứng
        if (hop != null) StopCoroutine(hop);
        hop = StartCoroutine(HopRoutine(stairHopHeight, stairHopDuration, to < from));
    }

    // nảy thân lên rồi rơi về (đường parabol), vị trí thật vẫn do Player điều khiển
    private IEnumerator HopRoutine(float height, float duration, bool dustOnLand)
    {
        var jumped = player.State != Player.PlayerState.Ready && player.State != Player.PlayerState.Attack;
        if (jumped) animationManager.SetState(CharacterState.Jump);

        for (var t = 0f; t < duration; t += Time.deltaTime)
        {
            var s = t / duration;
            hopHeight = height * 4f * s * (1f - s);
            yield return null;
        }

        hopHeight = 0f;
        if (jumped) player.RefreshAnimation();
        if (dustOnLand) SpawnDust(transform.position);
        hop = null;
    }

    private IEnumerator JumpRoutine(Vector2 landing, int level)
    {
        if (hop != null) StopCoroutine(hop);
        player.Airborne = true;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;   // không va chạm / không kích trigger cầu thang lúc bay qua vách
        animationManager.SetState(CharacterState.Jump);

        var up = level > elevation.CurrentLevel;
        var from = rb.position;
        var duration = up ? climbJumpDuration : ledgeJumpDuration;
        var height = up ? climbJumpHeight : ledgeJumpHeight;
        for (var t = 0f; t < duration; t += Time.deltaTime)
        {
            var s = t / duration;
            // nhảy lên: bật nhanh rồi chậm dần khi tới mép; nhảy xuống: rơi nhanh dần
            var move = up ? 1f - (1f - s) * (1f - s) : s * s;
            transform.position = Vector2.Lerp(from, landing, move);
            hopHeight = height * 4f * s * (1f - s);
            yield return null;
        }

        hopHeight = 0f;
        transform.position = landing;
        rb.position = landing;
        elevation.SetLevel(level);
        rb.simulated = true;
        player.Airborne = false;
        player.RefreshAnimation();
        SpawnDust(landing);

        // nhún nhẹ khi chạm đất
        hop = StartCoroutine(HopRoutine(0.06f, 0.12f, false));
    }

    private void SpawnDust(Vector2 at)
    {
        if (!landingDust) return;
        var go = new GameObject("LandingDust");
        go.transform.position = at + Vector2.up * 0.02f;   // nhích lên 1 chút -> vẽ sau chân nhân vật (sort theo Y)
        go.transform.localScale = Vector3.one * dustScale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = ElevationManager.ActorLayer;
        var animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = landingDust;
        var clips = landingDust.animationClips;
        Destroy(go, clips.Length > 0 ? clips[0].length : 0.6f);
    }
}
