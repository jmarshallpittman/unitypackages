using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// GAME 1303 — 3D and VR player movement, built on CharacterController.
///
/// WHAT IT DOES
///   Camera-relative movement, jump, and gravity for 3D tracks. For VR it adds a
///   locomotion mode switch (smooth vs teleport) and a comfort vignette hook.
///
/// SETUP
///   On your Player GameObject:
///     - CharacterController   sized to your character
///     - Player Input          Behavior = SEND MESSAGES
///     - PlayerMove3D          this script
///     - Assign cameraTransform (usually your Main Camera or XR head)
///
/// VR NOTE
///   Comfort is graded in this course. Smooth locomotion without a vignette makes
///   a meaningful number of people ill. If you choose Smooth, turn on
///   useComfortVignette and keep acceleration high so speed changes are brief.
/// </summary>
[AddComponentMenu("GAME 1303/Movement/Player Move 3D")]
[RequireComponent(typeof(CharacterController))]
public class PlayerMove3D : MonoBehaviour
{
    public enum Locomotion { Smooth, Teleport }

    [Header("Movement")]
    public float moveSpeed = 5f;
    [Tooltip("How fast you reach top speed. The feel value, same as in 2D.")]
    public float acceleration = 25f;
    public float deceleration = 30f;
    [Tooltip("Degrees per second when turning with the stick. 0 = no stick turning.")]
    public float turnSpeed = 180f;

    [Header("Jump & gravity")]
    public float jumpHeight = 1.4f;
    public float gravityScale = 2f;
    [Range(0f, 0.3f)] public float coyoteTime = 0.12f;

    [Header("Camera")]
    [Tooltip("Movement is relative to this. Leave empty to use Camera.main.")]
    public Transform cameraTransform;

    [Header("VR")]
    public Locomotion locomotionMode = Locomotion.Smooth;
    [Tooltip("Darkens the periphery while moving. Strongly recommended for smooth locomotion.")]
    public bool useComfortVignette = true;
    [Tooltip("Distance per teleport hop when locomotionMode is Teleport.")]
    public float teleportDistance = 2.5f;

    CharacterController _cc;
    Vector2 _moveInput;
    Vector3 _velocity;
    float _verticalVelocity;
    float _coyoteCounter;

    public bool IsGrounded => _cc.isGrounded;
    /// <summary>0–1, how hard the player is currently moving. Drive your vignette from this.</summary>
    public float MoveIntensity { get; private set; }

    void Awake()
    {
        _cc = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
    }

    void OnMove(InputValue value) { _moveInput = value.Get<Vector2>(); }

    void OnJump(InputValue value)
    {
        if (!value.isPressed) return;
        if (_coyoteCounter <= 0f) return;

        float g = Mathf.Abs(Physics.gravity.y * gravityScale);
        _verticalVelocity = Mathf.Sqrt(2f * g * Mathf.Max(jumpHeight, 0.01f));
        _coyoteCounter = 0f;
        SoundPlayer.Play("jump");
    }

    void OnTeleport(InputValue value)
    {
        if (locomotionMode != Locomotion.Teleport || !value.isPressed) return;
        Vector3 dir = InputToWorld();
        if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
        _cc.Move(dir.normalized * teleportDistance);
        SoundPlayer.Play("teleport");
    }

    void Update()
    {
        if (_cc.isGrounded)
        {
            _coyoteCounter = coyoteTime;
            if (_verticalVelocity < 0f) _verticalVelocity = -2f;   // stick to the floor
        }
        else _coyoteCounter -= Time.deltaTime;

        Vector3 target = locomotionMode == Locomotion.Teleport
            ? Vector3.zero
            : InputToWorld() * moveSpeed;

        float rate = target.sqrMagnitude > 0.01f ? acceleration : deceleration;
        _velocity = Vector3.MoveTowards(_velocity, target, rate * Time.deltaTime);

        MoveIntensity = Mathf.Clamp01(_velocity.magnitude / Mathf.Max(moveSpeed, 0.01f));

        _verticalVelocity += Physics.gravity.y * gravityScale * Time.deltaTime;

        Vector3 motion = _velocity;
        motion.y = _verticalVelocity;
        _cc.Move(motion * Time.deltaTime);

        if (turnSpeed > 0f && _velocity.sqrMagnitude > 0.05f && locomotionMode == Locomotion.Smooth)
        {
            Quaternion look = Quaternion.LookRotation(new Vector3(_velocity.x, 0f, _velocity.z));
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * Time.deltaTime);
        }
    }

    /// <summary>Turns the 2D stick input into a world direction relative to where the camera looks.</summary>
    Vector3 InputToWorld()
    {
        if (cameraTransform == null) return new Vector3(_moveInput.x, 0f, _moveInput.y);

        Vector3 fwd = cameraTransform.forward; fwd.y = 0f; fwd.Normalize();
        Vector3 right = cameraTransform.right; right.y = 0f; right.Normalize();
        return fwd * _moveInput.y + right * _moveInput.x;
    }
}
