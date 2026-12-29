using System;
using System.Collections;
using Assets.HeroEditor4D.Common.Scripts.CharacterScripts;
using Assets.HeroEditor4D.Common.Scripts.Enums;
using SignQuest;
using SignQuest.Audio;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class Player : MonoBehaviour
{
    public enum PlayerState { Idle, Walk, Run, Ready, Attack }

    [Header("References")]
    [SerializeField] private Character4D character;
    [SerializeField] private AnimationManager animationManager;

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float runSpeed = 4f;
    [Tooltip("Thời gian giữ phím di chuyển trước khi chuyển từ Walk sang Run (giây).")]
    [SerializeField] private float runDelay = 1.5f;
    [Tooltip("Gia tốc khi bắt đầu đi (đơn vị/giây²).")]
    [SerializeField] private float acceleration = 20f;
    [Tooltip("Gia tốc khi tăng từ tốc độ Walk lên Run (đơn vị/giây²). Nhỏ hơn acceleration để chuyển sang chạy từ từ.")]
    [SerializeField] private float runAcceleration = 6f;
    [Tooltip("Gia tốc hãm khi dừng (đơn vị/giây²).")]
    [SerializeField] private float deceleration = 30f;
    [Tooltip("Thả phím ngắn hơn khoảng này (lúc đổi phím) thì không tính là dừng (giây).")]
    [SerializeField] private float stopGraceTime = 0.08f;
    [Tooltip("Khi thả 1 trong 2 phím chéo, hướng còn lại phải giữ bao lâu mới đổi hướng mặt (giây). Tránh lật hướng khi thả 2 phím lệch nhau vài frame.")]
    [SerializeField] private float turnDelay = 0.08f;
    [Tooltip("Đi thẳng vào mép vách mà lối trống (cầu thang, khe 1 ô) lệch sang bên trong khoảng này thì tự trượt ngang để lọt vào lối (đơn vị world).")]
    [SerializeField] private float cornerAssist = 0.4f;

    [Header("Combat")]
    [Tooltip("Thời gian giữ thế Ready trước khi ra chiêu (giây).")]
    [SerializeField] private float readyDuration = 0.3f;
    [Tooltip("Thời gian chờ tối đa cho một đòn đánh, phòng khi Animator không tắt cờ Action.")]
    [SerializeField] private float attackTimeout = 2f;

    [Header("Dash (Space)")]
    [Tooltip("Quãng lướt (đơn vị world).")]
    [SerializeField] private float dashDistance = 2.2f;
    [SerializeField] private float dashDuration = 0.18f;
    [SerializeField] private float dashCooldown = 0.7f;
    [Tooltip("Thời gian bất tử tính từ lúc bắt đầu lướt: đòn quái trúng lúc này thì trượt.")]
    [SerializeField] private float dashInvulnerable = 0.28f;

    public PlayerState State { get; private set; } = PlayerState.Idle;

    /// <summary>Đang lướt (Space).</summary>
    public bool Dashing => impulseTimer > 0f && impulseIsDash;
    /// <summary>Đòn của quái không trúng (đang lướt).</summary>
    public bool Invulnerable => invulnerableTimer > 0f;
    /// <summary>Bắt đầu lướt theo hướng (đã chuẩn hoá).</summary>
    public event Action<Vector2> Dashed;

    public Character4D Character => character;
    public AnimationManager Animations => animationManager;

    /// <summary>Đang nhảy khỏi mép vách (PlayerElevation tự dời vị trí): bỏ qua input, vận tốc và đòn đánh.</summary>
    public bool Airborne { get; set; }

    /// <summary>Stands still (no walking) while set, e.g. while channelling a heal; dash still works.</summary>
    public bool Rooted { get; set; }

    public bool IsMoving => State == PlayerState.Walk || State == PlayerState.Run;
    public Vector2 MoveDirection => moveDirection;
    public Collider2D Feet => feet;

    private static readonly int SpeedParam = Animator.StringToHash("Speed");

    private Rigidbody2D rb;
    private Collider2D feet;
    private readonly RaycastHit2D[] castHits = new RaycastHit2D[8];
    private Vector2 input;
    private Vector2 moveDirection;
    private float currentSpeed;
    private float moveTimer;
    private float stillTimer;
    private Vector2 lastDiagonal;
    private float turnTimer;
    private bool isAttacking;
    private Vector2 impulse;
    private float impulseTimer;
    private bool impulseIsDash;
    private float invulnerableTimer;
    private float dashCooldownTimer;
    private float stepTimer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        foreach (var c in GetComponents<Collider2D>())
        {
            if (!c.isTrigger) feet = c;
        }

        if (character == null) character = GetComponent<Character4D>();
        if (animationManager == null) animationManager = GetComponent<AnimationManager>();
    }

    private void Start()
    {
        Face(Vector2.down);
        animationManager.SetState(CharacterState.Idle);
    }

    private void Update()
    {
        ReadInput();
        HandleActionKeys();
        if (invulnerableTimer > 0f) invulnerableTimer -= Time.deltaTime;
        if (dashCooldownTimer > 0f) dashCooldownTimer -= Time.deltaTime;

        if (!isAttacking && !Airborne) UpdateMovementState();
        UpdateStillTimer();
        UpdateAnimationSpeed();
        UpdateFootsteps();
    }

    /// <summary>A footstep sound on a fixed beat while walking or running (no animation events needed).</summary>
    private void UpdateFootsteps()
    {
        if (!IsMoving || Airborne)
        {
            stepTimer = 0f;
            return;
        }
        stepTimer -= Time.deltaTime;
        if (stepTimer > 0f) return;
        Sound.Play(SoundKeys.PlayerStep);
        stepTimer = State == PlayerState.Run ? 0.28f : 0.38f;
    }

    private void FixedUpdate()
    {
        if (Airborne) return;

        // Lướt / bị đánh bật: vận tốc cố định trong một khoảng ngắn, bỏ qua input; va vách thì dừng như đi bộ.
        if (impulseTimer > 0f)
        {
            rb.linearVelocity = impulse;
            impulseTimer -= Time.fixedDeltaTime;
            if (impulseTimer <= 0f)
            {
                rb.linearVelocity = Vector2.zero;
                currentSpeed = Mathf.Min(currentSpeed, walkSpeed);
            }
            return;
        }

        var targetSpeed = State switch
        {
            PlayerState.Walk => walkSpeed,
            PlayerState.Run => runSpeed,
            _ => 0f
        };

        // Chỉ tăng/giảm dần độ lớn vận tốc, còn hướng đi đổi ngay theo input,
        // để khi đổi hướng nhân vật không bị trượt lùi ngược với hướng mặt.
        float rate;

        if (targetSpeed < currentSpeed) rate = deceleration;
        else if (currentSpeed >= walkSpeed) rate = runAcceleration;
        else rate = acceleration;

        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.fixedDeltaTime);
        rb.linearVelocity = (moveDirection + CornerNudge()) * currentSpeed;
    }

    /// <summary>
    /// Đi thẳng theo 1 trục mà bị vách chặn, nhưng lệch sang bên tối đa cornerAssist là có lối trống
    /// (vd. chân cầu thang rộng 1 ô) thì trả về hướng trượt ngang về phía lối đó. Đi chéo đã tự trượt dọc vách nên bỏ qua.
    /// </summary>
    private Vector2 CornerNudge()
    {
        if (!feet || cornerAssist <= 0f || currentSpeed <= 0f) return Vector2.zero;

        var ax = Mathf.Abs(moveDirection.x);
        var ay = Mathf.Abs(moveDirection.y);
        if (Mathf.Min(ax, ay) > 0.3f) return Vector2.zero;

        var dir = ax > ay ? new Vector2(Mathf.Sign(moveDirection.x), 0f) : new Vector2(0f, Mathf.Sign(moveDirection.y));
        if (!Blocked(dir, Vector2.zero)) return Vector2.zero;

        var side = new Vector2(dir.y, -dir.x);

        for (var d = 0.1f; d <= cornerAssist + 0.001f; d += 0.1f)
        {
            if (!Blocked(dir, side * d)) return side;
            if (!Blocked(dir, -side * d)) return -side;
        }

        return Vector2.zero;
    }

    /// <summary>Chân đang bị vách / prop chặn theo hướng dir.</summary>
    public bool PushingAgainst(Vector2 dir) => feet && Blocked(dir, Vector2.zero);

    private bool Blocked(Vector2 dir, Vector2 offset)
    {
        var bounds = feet.bounds;
        var filter = new ContactFilter2D { useTriggers = false };
        var count = Physics2D.BoxCast((Vector2)bounds.center + offset, (Vector2)bounds.size * 0.95f, 0f, dir, filter, castHits, 0.05f);

        for (var i = 0; i < count; i++)
        {
            if (castHits[i].rigidbody != rb) return true;
        }

        return false;
    }

    /// <summary>
    /// Đồng bộ tốc độ anim Walk với tốc độ di chuyển thật lúc mới bắt đầu đi. Run luôn phát đủ tốc độ ngay khi chuyển.
    /// </summary>
    private void UpdateAnimationSpeed()
    {
        var animSpeed = State == PlayerState.Walk ? Mathf.Clamp(currentSpeed / walkSpeed, 0.6f, 1f) : 1f;

        // Tham số Speed cũng nhân tốc độ các anim tấn công, nên ngoài Walk luôn trả về 1.
        character.Animator.SetFloat(SpeedParam, animSpeed);
    }

    private void ReadInput()
    {
        var keyboard = Keyboard.current;

        // Popup đang mở (GameplayInput bị khoá) thì đứng yên.
        if (keyboard == null || GameplayInput.Blocked || Rooted)
        {
            input = Vector2.zero;
            return;
        }

        var x = 0f;
        var y = 0f;

        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) y -= 1f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) y += 1f;

        input = new Vector2(x, y).normalized;
    }

    private void HandleActionKeys()
    {
        var keyboard = Keyboard.current;

        if (keyboard == null || isAttacking || Airborne || GameplayInput.Blocked) return;

        if (keyboard.spaceKey.wasPressedThisFrame)
        {
            TryDash();
        }
        else if (keyboard.oKey.wasPressedThisFrame)
        {
            StartCoroutine(AttackRoutine());
        }
        else if (keyboard.iKey.wasPressedThisFrame)
        {
            SetState(PlayerState.Ready);
        }
        else if (keyboard.uKey.wasPressedThisFrame)
        {
            SetState(PlayerState.Idle);
        }
    }

    /// <summary>Lướt theo hướng đang đi (đứng yên: hướng đang nhìn). False khi đang hồi chiêu / đang bị đánh bật.</summary>
    public bool TryDash()
    {
        if (dashCooldownTimer > 0f || impulseTimer > 0f || Airborne || isAttacking) return false;
        var dir = input != Vector2.zero ? input : (character && character.Direction != Vector2.zero ? character.Direction : Vector2.down);
        dir.Normalize();
        impulse = dir * (dashDistance / Mathf.Max(0.01f, dashDuration));
        impulseTimer = dashDuration;
        impulseIsDash = true;
        invulnerableTimer = dashInvulnerable;
        dashCooldownTimer = dashCooldown;
        if (dir.x != 0f || dir.y != 0f) Face(ToCardinal(dir));
        Sound.Play(SoundKeys.PlayerDash);
        Dashed?.Invoke(dir);
        return true;
    }

    /// <summary>Bị đánh bật lùi `distance` theo `direction` trong `duration` giây (không bất tử).</summary>
    public void Knockback(Vector2 direction, float distance, float duration = 0.15f)
    {
        if (Airborne || direction == Vector2.zero) return;
        impulse = direction.normalized * (distance / Mathf.Max(0.01f, duration));
        impulseTimer = duration;
        impulseIsDash = false;
    }

    /// <summary>Quay mặt về phía `direction` (4 hướng), cho cinematic / khi vào trận.</summary>
    public void FaceTowards(Vector2 direction)
    {
        if (direction.sqrMagnitude < 1e-4f) return;
        Face(ToCardinal(Mathf.Abs(direction.x) >= Mathf.Abs(direction.y) ? new Vector2(direction.x, 0f) : new Vector2(0f, direction.y)));
    }

    private void UpdateMovementState()
    {
        if (input == Vector2.zero)
        {
            // Ready giữ nguyên khi đứng yên; chỉ Walk/Run mới chuyển về Idle, sau một khoảng trễ ngắn
            // để lúc đổi phím (có vài frame không nhấn gì) không bị nháy sang Idle.
            if ((State == PlayerState.Walk || State == PlayerState.Run) && stillTimer >= stopGraceTime)
            {
                moveTimer = 0f;
                SetState(PlayerState.Idle);
            }

            return;
        }

        var wasMoving = State == PlayerState.Walk || State == PlayerState.Run;

        moveDirection = input;
        UpdateFacing(wasMoving);

        moveTimer += Time.deltaTime;
        SetState(moveTimer >= runDelay ? PlayerState.Run : PlayerState.Walk);
    }

    private void UpdateFacing(bool wasMoving)
    {
        var desired = ToCardinal(input);
        var signs = new Vector2(input.x == 0f ? 0f : Mathf.Sign(input.x), input.y == 0f ? 0f : Mathf.Sign(input.y));
        var isDiagonal = signs.x != 0f && signs.y != 0f;

        // Đang đi chéo rồi thả 1 phím (input còn lại là 1 thành phần của hướng chéo trước đó):
        // chờ turnDelay mới quay, vì thường người chơi đang thả nốt phím còn lại để dừng.
        var releasedOneAxis = wasMoving && !isDiagonal && lastDiagonal != Vector2.zero
                              && (signs.x == 0f || signs.x == lastDiagonal.x)
                              && (signs.y == 0f || signs.y == lastDiagonal.y);

        if (isDiagonal) lastDiagonal = signs;
        else if (!releasedOneAxis) lastDiagonal = Vector2.zero;

        if (!releasedOneAxis || desired == character.Direction)
        {
            turnTimer = 0f;
            Face(desired);
            return;
        }

        turnTimer += Time.deltaTime;

        if (turnTimer >= turnDelay)
        {
            lastDiagonal = Vector2.zero;
            Face(desired);
        }
    }

    private void UpdateStillTimer()
    {
        stillTimer = input == Vector2.zero ? stillTimer + Time.deltaTime : 0f;
    }

    private IEnumerator AttackRoutine()
    {
        isAttacking = true;
        Sound.Play(SoundKeys.PlayerAttack);
        moveTimer = 0f;

        if (State != PlayerState.Ready)
        {
            SetState(PlayerState.Ready);
            yield return new WaitForSeconds(readyDuration);
        }

        SetState(PlayerState.Attack);
        animationManager.Attack();

        // AnimationManager bật cờ Action, SoloState trên state tấn công tắt nó khi clip chạy xong.
        yield return null;

        var elapsed = 0f;

        while (animationManager.IsAction && elapsed < attackTimeout)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        isAttacking = false;
        SetState(PlayerState.Idle);
    }

    private void SetState(PlayerState state)
    {
        if (State == state) return;

        State = state;
        RefreshAnimation();
    }

    /// <summary>Đặt lại anim theo State hiện tại (vd. sau anim Jump lúc lên/xuống tầng).</summary>
    public void RefreshAnimation()
    {
        switch (State)
        {
            case PlayerState.Idle:
                animationManager.SetState(CharacterState.Idle);
                break;
            case PlayerState.Walk:
                animationManager.SetState(CharacterState.Walk);
                break;
            case PlayerState.Run:
                animationManager.SetState(CharacterState.Run);
                break;
            case PlayerState.Ready:
            case PlayerState.Attack:
                animationManager.SetState(CharacterState.Ready);
                break;
        }
    }

    private void Face(Vector2 direction)
    {
        character.SetDirection(direction);
    }

    /// <summary>
    /// Quy input về 4 hướng. Khi đi chéo luôn ưu tiên trái/phải.
    /// </summary>
    private static Vector2 ToCardinal(Vector2 value)
    {
        return value.x != 0f
            ? new Vector2(Mathf.Sign(value.x), 0f)
            : new Vector2(0f, Mathf.Sign(value.y));
    }
}
