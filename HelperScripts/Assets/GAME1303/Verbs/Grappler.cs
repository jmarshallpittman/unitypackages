using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// GAME 1303 — VERB: attach to an anchor and pull toward it. (Ex 2)
///
/// SETUP
///   On the player: this script + a LineRenderer (2 positions, a bright material).
///   On each anchor point: a Collider2D and the tag "Anchor".
///
/// THE DESIGN QUESTION
///   releaseOnArrive decides whether this is a traversal tool or a movement engine.
///   Releasing on arrival makes it a hop between points. Staying attached and
///   swinging makes it a momentum game — much harder to level-design for, much
///   more satisfying when it works.
/// </summary>
[AddComponentMenu("GAME 1303/Verbs/Grappler")]
[RequireComponent(typeof(LineRenderer))]
public class Grappler : MonoBehaviour
{
    [Header("Grapple")]
    public float maxRange = 8f;
    public string anchorTag = "Anchor";
    [Tooltip("How fast you are pulled toward the anchor.")]
    public float pullSpeed = 18f;

    [Header("Rules")]
    [Tooltip("Let go automatically when you arrive. OFF gives you swinging.")]
    public bool releaseOnArrive = true;
    [Tooltip("How close counts as arrived.")]
    public float arriveDistance = 0.6f;
    [Tooltip("Layers that block the grapple line.")]
    public LayerMask obstacleLayers = 0;

    LineRenderer _line;
    Rigidbody2D _rb;
    Transform _anchor;

    public bool IsAttached => _anchor != null;

    void Awake()
    {
        _line = GetComponent<LineRenderer>();
        _rb = GetComponent<Rigidbody2D>();
        _line.positionCount = 2;
        _line.enabled = false;
    }

    void OnGrapple(InputValue value)
    {
        if (value.isPressed) TryAttach();
        else Detach();               // release the button, release the rope
    }

    void TryAttach()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, maxRange);
        Transform best = null;
        float bestDistance = float.MaxValue;

        foreach (var hit in hits)
        {
            if (!hit.CompareTag(anchorTag)) continue;

            Vector2 to = hit.transform.position - transform.position;
            if (obstacleLayers != 0 &&
                Physics2D.Raycast(transform.position, to.normalized, to.magnitude, obstacleLayers))
                continue;

            if (to.magnitude < bestDistance) { bestDistance = to.magnitude; best = hit.transform; }
        }

        if (best == null) return;

        _anchor = best;
        _line.enabled = true;
        SoundPlayer.Play("grapple");
    }

    void Detach()
    {
        _anchor = null;
        _line.enabled = false;
    }

    void FixedUpdate()
    {
        if (!IsAttached || _rb == null) return;

        Vector2 to = (Vector2)_anchor.position - _rb.position;

        if (releaseOnArrive && to.magnitude < arriveDistance) { Detach(); return; }

        _rb.linearVelocity = to.normalized * pullSpeed;
    }

    void LateUpdate()
    {
        if (!IsAttached) return;
        _line.SetPosition(0, transform.position);
        _line.SetPosition(1, _anchor.position);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.7f);
        Gizmos.DrawWireSphere(transform.position, maxRange);
    }
}
