using System.Collections;
using Assets.HeroEditor4D.Common.Scripts.CharacterScripts;
using Assets.HeroEditor4D.Common.Scripts.Enums;
using SignQuest;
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

    [Header("Combat")]
    [Tooltip("Thời gian giữ thế Ready trước khi ra chiêu (giây).")]
    [SerializeField] private float readyDuration = 0.3f;
    [Tooltip("Thời gian chờ tối đa cho một đòn đánh, phòng khi Animator không tắt cờ Action.")]
    [SerializeField] private float attackTimeout = 2f;

    public PlayerState State { get; private set; } = PlayerState.Idle;

    private static readonly int SpeedParam = Animator.StringToHash("Speed");

    private Rigidbody2D rb;
    private Vector2 input;
    private Vector2 moveDirection;
    private float currentSpeed;
    private float moveTimer;
    private float stillTimer;
    private Vector2 lastDiagonal;
    private float turnTimer;
    private bool isAttacking;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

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

        if (!isAttacking) UpdateMovementState();
        UpdateStillTimer();
        UpdateAnimationSpeed();
    }

    private void FixedUpdate()
    {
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
        rb.linearVelocity = moveDirection * currentSpeed;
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
        if (keyboard == null || GameplayInput.Blocked)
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

        if (keyboard == null || isAttacking || GameplayInput.Blocked) return;

        if (keyboard.oKey.wasPressedThisFrame)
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

        switch (state)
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
