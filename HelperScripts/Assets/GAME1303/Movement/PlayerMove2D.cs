using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// GAME 1303 — 2D player movement. The script you will spend the most time tuning.
///
/// WHAT IT DOES
///   Reads the Move and Jump actions from the New Input System and drives a
///   Rigidbody2D. Works in side-scrolling mode (gravity, jump, ground check) or
///   top-down mode (no gravity, free movement in both axes).
///
/// SETUP
///   On your Player GameObject:
///     - Rigidbody2D        Freeze Rotation Z, Interpolate = Interpolate
///     - Collider2D         wrapping the sprite
///     - Player Input       Actions = PlayerControls, Default Map = Gameplay,
///                          BEHAVIOR = SEND MESSAGES        <-- this one matters
///     - PlayerMove2D       this script
///
///   "Send Messages" is what makes an action named Move call OnMove() below.
///   The action name IS the wiring. Any other Behavior and nothing happens.
///
/// WHAT TO TUNE FIRST
///   acceleration, not moveSpeed. Speed changes how far you go; acceleration
///   changes how the game FEELS. High speed + low acceleration = ice.
///   Low speed + high acceleration = responsive and heavy.
/// </summary>
[AddComponentMenu("GAME 1303/Movement/Player Move 2D")]
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMove2D : MonoBehaviour
{
    public enum Mode { SideScroll, TopDown }

    [Header("Mode")]
    public Mode mode = Mode.SideScroll;

    [Header("Movement")]
    [Tooltip("Top speed in units per second.")]
    public float moveSpeed = 6.5f;
    [Tooltip("How fast you reach top speed. THE feel value. Try 5 and then 50.")]
    public float acceleration = 25f;
    [Tooltip("How fast you stop. Higher than acceleration feels crisp; lower feels slippery.")]
    public float deceleration = 30f;

    [Header("Jump — side-scroll only")]
    [Tooltip("Peak height in units, roughly. Measured against your Rigidbody2D gravity scale.")]
    public float jumpHeight = 3.2f;
    [Tooltip("Grace period to still jump just AFTER walking off a ledge. Players think they pressed in time; this makes them right.")]
    [Range(0f, 0.3f)] public float coyoteTime = 0.12f;
    [Tooltip("Grace period for a jump pressed just BEFORE landing. Buffers the input instead of eating it.")]
    [Range(0f, 0.3f)] public float jumpBuffer = 0.12f;
    [Tooltip("Gravity multiplier while falling. Above 1 makes the fall snappier than the rise — almost every good platformer does this.")]
    public float fallMultiplier = 1.8f;
    [Tooltip("Release the jump button early to cut the jump short.")]
    public bool variableJumpHeight = true;

    [Header("Ground check")]
    public LayerMask groundLayers = ~0;
    [Tooltip("Distance below the collider that still counts as grounded.")]
    public float groundCheckDistance = 0.08f;

    [Header("Dash — optional (Ex 2)")]
    public bool enableDash = false;
    public float dashSpeed = 22f;
    [Tooltip("How long the dash lasts. Short = a decision. Long = a movement option.")]
    public float dashDuration = 0.15f;
    public float dashCooldown = 0.6f;
    [Tooltip("Can the player steer mid-dash? OFF makes the dash a commitment. This is a design choice, not a setting.")]
    public bool steerableDash = false;

    // --- runtime state -------------------------------------------------------
    Rigidbody2D _rb;
    Collider2D _col;
    Vector2 _moveInput;
    Vector2 _dashDirection;
    Vector2 _lastFacing = Vector2.right;

    float _coyoteCounter;
    float _bufferCounter;
    float _dashTimeLeft;
    float _dashCooldownLeft;

    public bool IsGrounded { get; private set; }
    public bool IsDashing => _dashTimeLeft > 0f;

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _col = GetComponent<Collider2D>();

        if (mode == Mode.TopDown) _rb.gravityScale = 0f;
        _rb.freezeRotation = true;
        _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    // ---------------------------------------------------------------- input
    // These are called BY NAME by the Input System when Behavior = Send Messages.
    // An action called "Move" calls OnMove. Rename the action and this breaks.

    void OnMove(InputValue value)
    {
        _moveInput = value.Get<Vector2>();
        if (_moveInput.sqrMagnitude > 0.01f) _lastFacing = _moveInput.normalized;
    }

    void OnJump(InputValue value)
    {
        if (mode != Mode.SideScroll) return;

        if (value.isPressed)
        {
            _bufferCounter = jumpBuffer;    // remember the press; Update decides if it lands
        }
        else if (variableJumpHeight && _rb.linearVelocity.y > 0f)
        {
            // Released early — cut the rise short for a shorter hop.
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.y * 0.5f);
        }
    }

    void OnDash(InputValue value)
    {
        if (!enableDash || !value.isPressed) return;
        if (_dashCooldownLeft > 0f || IsDashing) return;

        _dashDirection = _moveInput.sqrMagnitude > 0.01f ? _moveInput.normalized : _lastFacing;
        _dashTimeLeft = dashDuration;
        _dashCooldownLeft = dashCooldown;

        ScreenShake.Shake(0.12f, 0.08f);
        SoundPlayer.Play("dash");
    }

    // ---------------------------------------------------------------- loop

    void Update()
    {
        IsGrounded = CheckGrounded();

        if (IsGrounded) _coyoteCounter = coyoteTime;
        else _coyoteCounter -= Time.deltaTime;

        _bufferCounter -= Time.deltaTime;
        _dashCooldownLeft -= Time.deltaTime;

        // A buffered jump fires the moment both the press and the ground are valid.
        if (_bufferCounter > 0f && _coyoteCounter > 0f)
        {
            DoJump();
            _bufferCounter = 0f;
            _coyoteCounter = 0f;
        }
    }

    void FixedUpdate()
    {
        // Physics happens in FixedUpdate. Input is read in Update. Keep it that way.
        if (IsDashing)
        {
            _dashTimeLeft -= Time.fixedDeltaTime;
            Vector2 dir = steerableDash && _moveInput.sqrMagnitude > 0.01f
                ? _moveInput.normalized
                : _dashDirection;
            _rb.linearVelocity = dir * dashSpeed;
            return;                                   // dash overrides normal movement
        }

        if (mode == Mode.TopDown) MoveTopDown();
        else MoveSideScroll();
    }

    void MoveSideScroll()
    {
        float targetX = _moveInput.x * moveSpeed;
        float rate = Mathf.Abs(targetX) > 0.01f ? acceleration : deceleration;
        float newX = Mathf.MoveTowards(_rb.linearVelocity.x, targetX, rate * Time.fixedDeltaTime);

        float newY = _rb.linearVelocity.y;
        if (newY < 0f) newY += Physics2D.gravity.y * _rb.gravityScale * (fallMultiplier - 1f) * Time.fixedDeltaTime;

        _rb.linearVelocity = new Vector2(newX, newY);
    }

    void MoveTopDown()
    {
        Vector2 target = _moveInput * moveSpeed;
        float rate = _moveInput.sqrMagnitude > 0.01f ? acceleration : deceleration;
        _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, target, rate * Time.fixedDeltaTime);
    }

    void DoJump()
    {
        // Convert a desired height into a launch velocity: v = sqrt(2 * g * h)
        float g = Mathf.Abs(Physics2D.gravity.y * _rb.gravityScale);
        float velocity = Mathf.Sqrt(2f * g * Mathf.Max(jumpHeight, 0.01f));
        _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, velocity);
        SoundPlayer.Play("jump");
    }

    bool CheckGrounded()
    {
        if (mode == Mode.TopDown) return true;
        if (_col == null) return false;

        Bounds b = _col.bounds;
        Vector2 origin = new Vector2(b.center.x, b.min.y);
        Vector2 size = new Vector2(b.size.x * 0.9f, 0.05f);

        return Physics2D.BoxCast(origin, size, 0f, Vector2.down, groundCheckDistance, groundLayers);
    }

    void OnDrawGizmosSelected()
    {
        var col = GetComponent<Collider2D>();
        if (col == null) return;
        Gizmos.color = Application.isPlaying && IsGrounded ? Color.green : Color.red;
        Bounds b = col.bounds;
        Gizmos.DrawWireCube(new Vector3(b.center.x, b.min.y - groundCheckDistance * 0.5f, 0f),
                            new Vector3(b.size.x * 0.9f, groundCheckDistance, 0.1f));
    }
}
