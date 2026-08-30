using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// GAME 1303 — VERB: pick up, carry, and throw. (Ex 2)
///
/// WHAT IT DOES
///   Finds the nearest object tagged Grabbable within grabRange, holds it in front
///   of the player, and throws it on a second press.
///
/// SETUP
///   On the player: this script. Add an input action named "Grab" (Button).
///   On each object: Rigidbody2D + Collider2D + the tag "Grabbable".
///
/// THE DESIGN QUESTION
///   Can the player move at full speed while carrying? If yes, carrying is free and
///   the puzzle is only about routing. If no (lower carrySpeedMultiplier), carrying
///   is a cost and the puzzle is about when to put it down. Both work. Choose.
/// </summary>
[AddComponentMenu("GAME 1303/Verbs/Grabber")]
public class Grabber : MonoBehaviour
{
    [Header("Grab")]
    [Tooltip("How far in front the pickup check reaches, in units.")]
    public float grabRange = 1.5f;
    [Tooltip("Where the held object sits, relative to the player.")]
    public Vector2 holdOffset = new Vector2(0.8f, 0.2f);
    [Tooltip("Only objects with this tag can be picked up.")]
    public string grabbableTag = "Grabbable";

    [Header("Throw")]
    [Tooltip("Impulse applied on release. 0 = a gentle drop.")]
    public float throwForce = 12f;
    [Tooltip("Upward bias on the throw so objects arc instead of sliding.")]
    public float throwArc = 0.35f;

    [Header("Feel")]
    [Tooltip("ON stops the held object fighting the player's collider. Leave on unless you want physics chaos.")]
    public bool disablePhysicsWhileHeld = true;
    [Tooltip("Movement speed while carrying, as a fraction. 1 = no penalty. THE design value.")]
    [Range(0.2f, 1f)] public float carrySpeedMultiplier = 1f;

    Rigidbody2D _held;
    PlayerMove2D _move;
    float _baseSpeed;

    public bool IsHolding => _held != null;

    void Awake()
    {
        _move = GetComponent<PlayerMove2D>();
        if (_move != null) _baseSpeed = _move.moveSpeed;
    }

    void OnGrab(InputValue value)
    {
        if (!value.isPressed) return;
        if (IsHolding) Release();
        else TryGrab();
    }

    void TryGrab()
    {
        // OverlapCircleAll returns everything nearby; we keep the closest valid one.
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, grabRange);
        Rigidbody2D best = null;
        float bestDistance = float.MaxValue;

        foreach (var hit in hits)
        {
            if (!hit.CompareTag(grabbableTag)) continue;
            var rb = hit.attachedRigidbody;
            if (rb == null) continue;

            float d = Vector2.Distance(transform.position, hit.transform.position);
            if (d < bestDistance) { bestDistance = d; best = rb; }
        }

        if (best == null) return;

        _held = best;
        if (disablePhysicsWhileHeld) _held.bodyType = RigidbodyType2D.Kinematic;
        _held.transform.SetParent(transform);

        if (_move != null) _move.moveSpeed = _baseSpeed * carrySpeedMultiplier;
        SoundPlayer.Play("grab");
    }

    void Release()
    {
        _held.transform.SetParent(null);
        if (disablePhysicsWhileHeld) _held.bodyType = RigidbodyType2D.Dynamic;

        // Throw in the direction the player is facing, with a little lift.
        float facing = Mathf.Sign(transform.localScale.x == 0 ? 1f : transform.localScale.x);
        Vector2 dir = new Vector2(facing, throwArc).normalized;
        _held.linearVelocity = dir * throwForce;

        _held = null;
        if (_move != null) _move.moveSpeed = _baseSpeed;
        SoundPlayer.Play("throw");
    }

    void LateUpdate()
    {
        if (!IsHolding) return;
        // Keep the held object pinned to the offset, ignoring its own physics.
        _held.transform.position = transform.position + (Vector3)holdOffset;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, grabRange);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position + (Vector3)holdOffset, 0.15f);
    }
}
