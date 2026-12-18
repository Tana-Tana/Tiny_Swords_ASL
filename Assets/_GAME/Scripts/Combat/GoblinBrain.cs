using System.Collections.Generic;
using Assets.HeroEditor4D.Common.Scripts.CharacterScripts;
using Assets.HeroEditor4D.Common.Scripts.Enums;
using DG.Tweening;
using SignQuest;
using SignQuest.Game;
using SignQuest.Audio;
using UnityEngine;

/// <summary>
/// A goblin's life on the map. It strolls around its spot on its own height level only (never walks off a cliff edge or
/// up one), notices Pim on the same level, runs at him and always winds up first: a red zone grows on the ground for
/// <see cref="windUp"/> seconds, then the swing hits whoever is still inside and not dashing. While it winds up or
/// swings the E prompt is off; right after the swing it stands still for a moment, the opening to start the sign fight.
/// Everything stops while a popup is open or a sign fight is on (it then just faces Pim).
/// Added at runtime to every goblin MonsterSpot by <see cref="CombatBootstrap"/>.
/// </summary>
[DisallowMultipleComponent]
public sealed class GoblinBrain : MonoBehaviour
{
    public enum Mode { Idle, Wander, Notice, Chase, WindUp, Swing, Recover, Return, Fight, Dead }

    [Header("Đi loanh quanh")]
    [SerializeField] private float wanderRadius = 2.5f;
    [SerializeField] private float walkSpeed = 0.9f;
    [SerializeField] private Vector2 idleSeconds = new Vector2(1f, 2.5f);

    [Header("Phát hiện / đuổi")]
    [SerializeField] private float aggroRadius = 3.5f;
    [Tooltip("Pim chạy xa chỗ của goblin quá khoảng này thì goblin bỏ đuổi, về chỗ.")]
    [SerializeField] private float leashRadius = 7f;
    [SerializeField] private float runSpeed = 2.1f;
    [SerializeField] private float noticeSeconds = 0.45f;

    [Header("Đòn đánh (luôn có vùng báo trước)")]
    [SerializeField] private float attackRange = 1.4f;
    [SerializeField] private float attackReach = 2.1f;
    [Tooltip("Thời gian vùng đỏ to dần trước khi chém: đủ để người chơi thấy và lướt ra.")]
    [SerializeField] private float windUp = 1f;
    [SerializeField] private float hitDelay = 0.12f;
    [SerializeField] private float recoverSeconds = 1.2f;
    [Tooltip("Nghỉ sau mỗi đòn (đứng thở, không đuổi đánh): khoảng trống để Pim ấn E vào trận.")]
    [SerializeField] private float restSeconds = 3f;
    [SerializeField] private int damage = 10;

    [SerializeField] private float footRadius = 0.16f;

    private const int DashHintTimes = 3;
    private static int dashHintsShown;

    private Mode mode = Mode.Idle;
    private float timer;
    private Vector2 home;
    private Vector2 target;
    private int level = int.MinValue;
    private bool hitResolved;
    private float blockedTime;
    private Character4D character;
    private AnimationManager anim;
    private MonsterSpot spot;
    private ElevationManager elevation;
    private Player player;
    private AttackTelegraph telegraph;
    private CharacterState animState = (CharacterState)(-1);
    private SpriteRenderer[] renderers;
    private Color[] baseColors;
    private Tween flashTween;
    private readonly Collider2D[] overlap = new Collider2D[8];

    public Mode Current => mode;
    /// <summary>Winding up or swinging: Pim should dodge now, not start a sign fight.</summary>
    public bool Attacking => mode == Mode.WindUp || mode == Mode.Swing;
    public Player Player => player;

    // Domain reload is off in this project (Enter Play Mode Options): statics survive between Play sessions.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForPlayMode() => dashHintsShown = 0;

    private void Awake()
    {
        character = GetComponentInChildren<Character4D>(true);
        anim = character != null && character.AnimationManager != null ? character.AnimationManager : GetComponentInChildren<AnimationManager>(true);
        spot = GetComponent<MonsterSpot>();
        home = transform.position;
        if (spot != null) spot.EngageBlocked = () => Attacking;
    }

    private void OnEnable()
    {
        CombatStage.EngagedChanged += OnEngaged;
        Enter(Mode.Idle, Random.Range(idleSeconds.x, idleSeconds.y)); // also back from Dead (a daily goblin returns)
        animState = (CharacterState)(-1);
        RestoreColors();
    }

    private void OnDisable()
    {
        // Beaten and put away by its MonsterSpot: the world brings it back after a while.
        if (mode == Mode.Dead && spot != null && !GoblinRespawn.Quitting && gameObject.scene.isLoaded) GoblinRespawn.Schedule(this, spot);
        CombatStage.EngagedChanged -= OnEngaged;
        if (telegraph != null) telegraph.Cancel();
        flashTween?.Kill();
        RestoreColors();
    }

    private void OnDestroy()
    {
        if (telegraph != null) Destroy(telegraph.gameObject);
    }

    // ---- fight hooks (sign fight director) ----

    private void OnEngaged(Transform monster)
    {
        if (mode == Mode.Dead) return;
        if (monster == transform)
        {
            CancelAttack();
            Enter(Mode.Fight, 0f);
            SetAnim(CharacterState.Ready);
        }
        else if (monster == null && mode == Mode.Fight)
        {
            Enter(Mode.Recover, restSeconds); // left the fight: a breather before it attacks again
        }
    }

    public void FaceTowards(Vector3 point)
    {
        Face((Vector2)(point - transform.position));
    }

    /// <summary>A sign blow lands: hit animation, red flash, squash and a push away from <paramref name="from"/>.</summary>
    public void TakeHit(Vector3 from, float knockback, float flashSeconds = 0.3f)
    {
        Sound.Play(SoundKeys.GoblinHurt);
        if (anim != null) anim.Hit();
        Flash(new Color(1f, 0.32f, 0.32f, 1f), flashSeconds);
        var visual = character != null ? character.transform : transform;
        visual.DOKill(true);
        visual.DOPunchScale(new Vector3(0.22f, -0.18f, 0f) * visual.localScale.x, 0.28f, 7);
        Vector2 dir = ((Vector2)(transform.position - from)).normalized;
        if (dir == Vector2.zero) dir = Vector2.right;
        Vector2 to = (Vector2)transform.position + dir * knockback;
        for (int i = 0; i < 4 && !CanStand(to); i++) to = Vector2.Lerp(transform.position, to, 0.5f);
        if (CanStand(to)) transform.DOMove(new Vector3(to.x, to.y, transform.position.z), 0.2f).SetEase(Ease.OutCubic);
    }

    public void Die()
    {
        CancelAttack();
        Sound.Play(SoundKeys.GoblinDie);
        Enter(Mode.Dead, 0f);
        if (anim != null) anim.Die();
        animState = CharacterState.Death;
    }

    /// <summary>Back from the dead at its home spot (respawn): standing, full colour, idle.</summary>
    public void Revive()
    {
        transform.DOKill();
        transform.position = new Vector3(home.x, home.y, transform.position.z);
        Sound.Play(SoundKeys.GoblinRespawn);
        Enter(Mode.Idle, Random.Range(idleSeconds.x, idleSeconds.y));
        animState = (CharacterState)(-1);
        SetAnim(CharacterState.Idle);
        RestoreColors();
    }

    public Vector3 Home => home;

    /// <summary>Stands and breathes for <paramref name="seconds"/> (no attack): Pim's window to press E.</summary>
    public void Rest(float seconds)
    {
        if (mode == Mode.Dead) return;
        CancelAttack();
        Enter(Mode.Recover, seconds);
    }

    /// <summary>The goblin's swing in a cutscene (the sign fight's timer ran out): attack animation and slam FX.</summary>
    public void CinematicSwing(Vector3 at)
    {
        FaceTowards(at);
        if (anim != null) anim.Attack();
        Sound.Play(SoundKeys.GoblinSwing);
        CombatFx.Spawn("goblin.slam", at, 1.2f);
        CombatFx.Spawn("goblin.dust", at, 1.2f);
    }

    /// <summary>Fades the whole goblin out (after the death animation).</summary>
    public void FadeOut(float seconds)
    {
        if (renderers == null)
        {
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].color;
        }
        flashTween?.Kill();
        float a = 1f;
        flashTween = DOTween.To(() => a, v =>
        {
            a = v;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].color = new Color(baseColors[i].r, baseColors[i].g, baseColors[i].b, baseColors[i].a * v);
        }, 0f, seconds).SetLink(gameObject);
    }

    // ---- main loop ----

    private void Update()
    {
        if (mode == Mode.Dead || !Resolve()) return;
        if (mode == Mode.Fight)
        {
            if (player != null) FaceTowards(player.transform.position);
            return;
        }
        if (GameplayInput.Blocked || CombatStage.Engaged != null || SignStrikeDirector.Busy)
        {
            if (Attacking) CancelAttack();
            if (mode == Mode.Wander || mode == Mode.Chase || mode == Mode.Return) SetAnim(CharacterState.Idle);
            return;
        }

        float dt = Time.deltaTime;
        timer -= dt;
        switch (mode)
        {
            case Mode.Idle:
                SetAnim(CharacterState.Idle);
                if (SeesPlayer()) Notice();
                else if (timer <= 0f)
                {
                    if (PickWanderPoint(out target)) Enter(Mode.Wander, 6f);
                    else timer = 1f;
                }
                break;

            case Mode.Wander:
                if (SeesPlayer()) Notice();
                else if (timer <= 0f || MoveTo(target, walkSpeed, CharacterState.Walk) != Step.Moving)
                    Enter(Mode.Idle, Random.Range(idleSeconds.x, idleSeconds.y));
                break;

            case Mode.Notice:
                if (timer <= 0f) Enter(Mode.Chase, 0f);
                break;

            case Mode.Chase:
                Chase(dt);
                break;

            case Mode.WindUp:
                FaceTowards(player.transform.position);
                if (timer <= 0f) Swing();
                break;

            case Mode.Swing:
                if (!hitResolved && timer <= recoverSeconds) ResolveHit();
                if (timer <= 0f) Enter(Mode.Recover, restSeconds);
                break;

            case Mode.Recover:
                SetAnim(CharacterState.Ready);
                FaceTowards(player.transform.position);
                if (timer <= 0f)
                {
                    if (SeesPlayer() && WithinLeash()) Enter(Mode.Chase, 0f);
                    else Enter(Mode.Return, 0f);
                }
                break;

            case Mode.Return:
                if (SeesPlayer() && Vector2.Distance(player.transform.position, home) < leashRadius * 0.8f) Notice();
                else if (MoveTo(home, walkSpeed, CharacterState.Walk) != Step.Moving)
                    Enter(Mode.Idle, Random.Range(idleSeconds.x, idleSeconds.y));
                break;
        }
    }

    private bool Resolve()
    {
        if (player == null)
        {
            var go = GameObject.Find("Player");
            if (go != null) player = go.GetComponent<Player>();
            if (player == null) return false;
        }
        if (elevation == null) elevation = FindFirstObjectByType<ElevationManager>();
        if (level == int.MinValue)
        {
            if (elevation == null) return false;
            level = elevation.LevelAt(transform.position);
            home = transform.position;
        }
        if (telegraph == null) telegraph = AttackTelegraph.Create();
        return true;
    }

    private void Enter(Mode next, float seconds)
    {
        if (next != mode && next == Mode.Notice) Sound.Play(SoundKeys.GoblinNotice);
        else if (next != mode && next == Mode.Swing) Sound.Play(SoundKeys.GoblinSwing);
        mode = next;
        timer = seconds;
        blockedTime = 0f;
    }

    private void Notice()
    {
        Enter(Mode.Notice, noticeSeconds);
        FaceTowards(player.transform.position);
        SetAnim(CharacterState.Ready);
        CombatFx.Spawn("notice", transform.position + Vector3.up * 1.65f, 1f, 1.2f);
        transform.DOKill(true);
        transform.DOPunchPosition(Vector3.up * 0.25f, 0.35f, 1, 0f);
    }

    private void Chase(float dt)
    {
        Vector2 me = transform.position;
        Vector2 pim = player.transform.position;
        if (!SameLevel() || !WithinLeash() || Vector2.Distance(me, pim) > aggroRadius * 2f)
        {
            Enter(Mode.Return, 0f);
            return;
        }
        if (Vector2.Distance(me, pim) <= attackRange)
        {
            WindUp();
            return;
        }
        // Stop a little short of Pim's feet, on the side the goblin comes from.
        Vector2 goal = pim + (me - pim).normalized * (attackRange * 0.8f);
        if (MoveTo(goal, runSpeed, CharacterState.Run) == Step.Blocked)
        {
            SetAnim(CharacterState.Ready);
            FaceTowards(pim);
            blockedTime += dt;
            if (blockedTime > 1.5f) Enter(Mode.Return, 0f);
        }
        else
        {
            blockedTime = 0f;
        }
    }

    private void WindUp()
    {
        Enter(Mode.WindUp, windUp);
        FaceTowards(player.transform.position);
        SetAnim(CharacterState.Ready);
        telegraph.Play(transform.position, attackReach, windUp);
        var visual = character != null ? character.transform : transform;
        visual.DOKill(true);
        visual.DOShakePosition(windUp, new Vector3(0.035f, 0.02f, 0f), 25, 90f, false, true);
        if (dashHintsShown < DashHintTimes && SignStrikeDirector.Instance != null)
        {
            dashHintsShown++;
            SignStrikeDirector.Instance.Hud.WorldHint(player.transform, Vector3.up * 1.4f, "Space · Lướt né!", new Color32(0x7F, 0xD8, 0xFF, 0xFF), 1.3f);
        }
    }

    private void Swing()
    {
        Enter(Mode.Swing, recoverSeconds + hitDelay);
        hitResolved = false;
        if (anim != null) anim.Attack();
    }

    private void ResolveHit()
    {
        hitResolved = true;
        bool inside = telegraph.Contains(player.transform.position) && SameLevel();
        telegraph.Release();
        var director = SignStrikeDirector.Instance;
        // The slam itself: dust and a shock on the ground, whether it lands or not.
        CombatFx.Spawn("goblin.slam", telegraph.transform.position, attackReach / 1.3f);
        CombatFx.Spawn("goblin.dust", telegraph.transform.position, attackReach / 1.3f);
        director?.WorldShake(inside ? 0.22f : 0.12f, 0.25f);
        if (!inside) return;
        if (player.Invulnerable)
        {
            director?.OnWorldDodge(player);
            return;
        }
        int lost = CombatStage.DamagePlayer(damage);
        director?.OnWorldHit(player, transform.position, lost > 0 ? lost : damage);
    }

    private void CancelAttack()
    {
        if (telegraph != null) telegraph.Cancel();
        var visual = character != null ? character.transform : transform;
        visual.DOKill(true);
    }

    // ---- senses & terrain ----

    private bool SameLevel() => elevation == null || elevation.CurrentLevel == level;

    private bool WithinLeash() => Vector2.Distance(player.transform.position, home) <= leashRadius;

    private bool SeesPlayer() =>
        player != null && player.isActiveAndEnabled && !player.Airborne && SameLevel() &&
        Vector2.Distance(transform.position, player.transform.position) <= aggroRadius;

    private enum Step { Moving, Arrived, Blocked }

    private Step MoveTo(Vector2 goal, float speed, CharacterState moving)
    {
        Vector2 pos = transform.position;
        Vector2 d = goal - pos;
        float dist = d.magnitude;
        if (dist < 0.04f) return Step.Arrived;
        Vector2 step = d / dist * Mathf.Min(speed * Time.deltaTime, dist);
        Vector2 next = pos + step;
        if (!CanStand(next))
        {
            // Slide along whichever axis is still free (round a corner of a cliff or a house).
            var alongX = pos + new Vector2(step.x, 0f);
            var alongY = pos + new Vector2(0f, step.y);
            if (Mathf.Abs(step.x) > 1e-4f && CanStand(alongX)) next = alongX;
            else if (Mathf.Abs(step.y) > 1e-4f && CanStand(alongY)) next = alongY;
            else return Step.Blocked;
        }
        transform.position = new Vector3(next.x, next.y, transform.position.z);
        Face(d);
        SetAnim(moving);
        return Step.Moving;
    }

    private bool PickWanderPoint(out Vector2 point)
    {
        Vector2 me = transform.position;
        for (int i = 0; i < 10; i++)
        {
            point = home + Random.insideUnitCircle * wanderRadius;
            if (Vector2.Distance(point, me) < 0.5f) continue;
            if (CanStand(point) && PathClear(me, point)) return true;
        }
        point = me;
        return false;
    }

    private bool PathClear(Vector2 from, Vector2 to)
    {
        float length = Vector2.Distance(from, to);
        int steps = Mathf.CeilToInt(length / 0.25f);
        for (int i = 1; i <= steps; i++)
            if (!CanStand(Vector2.Lerp(from, to, i / (float)steps)))
                return false;
        return true;
    }

    /// <summary>The goblin's feet fit at <paramref name="p"/>: walkable ground of its own level all round, no prop.</summary>
    private bool CanStand(Vector2 p)
    {
        if (elevation != null)
        {
            if (!elevation.IsWalkable(p, level)) return false;
            if (!elevation.IsWalkable(p + new Vector2(footRadius, 0f), level) || !elevation.IsWalkable(p - new Vector2(footRadius, 0f), level))
                return false;
            if (!elevation.IsWalkable(p + new Vector2(0f, footRadius), level)) return false;
        }
        var filter = new ContactFilter2D { useTriggers = false };
        int count = Physics2D.OverlapCircle(p + Vector2.up * 0.05f, footRadius, filter, overlap);
        for (int i = 0; i < count; i++)
        {
            var c = overlap[i];
            if (c == null || c.transform.IsChildOf(transform)) continue;
            if (elevation != null && elevation.IsLevelCollider(c)) continue;
            if (c.GetComponentInParent<Player>() != null || c.GetComponentInParent<GoblinBrain>() != null) continue;
            return false;
        }
        return true;
    }

    // ---- looks ----

    private void Face(Vector2 dir)
    {
        if (character == null || dir.sqrMagnitude < 1e-5f) return;
        var cardinal = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y) ? new Vector2(Mathf.Sign(dir.x), 0f) : new Vector2(0f, Mathf.Sign(dir.y));
        character.SetDirection(cardinal);
    }

    private void SetAnim(CharacterState state)
    {
        if (anim == null || animState == state) return;
        animState = state;
        anim.SetState(state);
    }

    private void Flash(Color tint, float seconds)
    {
        if (renderers == null)
        {
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
            baseColors = new Color[renderers.Length];
        }
        if (flashTween == null || !flashTween.IsActive())
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) baseColors[i] = renderers[i].color;
        flashTween?.Kill();
        float t = 1f;
        flashTween = DOTween.To(() => t, v =>
        {
            t = v;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].color = Color.Lerp(baseColors[i], baseColors[i] * tint, v);
        }, 0f, seconds).SetEase(Ease.InQuad).SetLink(gameObject).OnKill(RestoreColors);
    }

    private void RestoreColors()
    {
        if (renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].color = baseColors[i];
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? (Vector3)home : transform.position;
        Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.6f);
        Gizmos.DrawWireSphere(center, wanderRadius);
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, aggroRadius);
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, attackReach);
    }
}
