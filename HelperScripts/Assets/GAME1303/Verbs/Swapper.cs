using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// GAME 1303 — VERB: trade places with an object. (Ex 2)
///
/// WHAT IT DOES
///   Finds the nearest object with swapTargetTag inside swapRange and exchanges
///   positions with it. The foundation of a lot of very good puzzle games.
///
/// THE DESIGN QUESTION
///   requireLineOfSight is the whole design. With it OFF you can swap through
///   walls, which makes the puzzle about range and positioning. With it ON the
///   puzzle becomes about sightlines and cover. Pick one and build levels for it.
/// </summary>
[AddComponentMenu("GAME 1303/Verbs/Swapper")]
public class Swapper : MonoBehaviour
{
    [Header("Swap")]
    public float swapRange = 6f;
    public string swapTargetTag = "Swappable";
    [Tooltip("Seconds before you can swap again. 0 = spam it.")]
    public float swapCooldown = 0.4f;

    [Header("Rules")]
    [Tooltip("ON = walls block swapping. This single toggle defines your whole puzzle design.")]
    public bool requireLineOfSight = false;
    [Tooltip("Layers that block line of sight when the above is on.")]
    public LayerMask obstacleLayers = 0;

    [Header("Feel")]
    [Tooltip("Carry your momentum through the swap, or arrive stopped.")]
    public bool preserveVelocity = false;
    public GameObject swapEffect;

    float _cooldownLeft;
    Rigidbody2D _rb;

    void Awake() { _rb = GetComponent<Rigidbody2D>(); }
    void Update() { _cooldownLeft -= Time.deltaTime; }

    void OnSwap(InputValue value)
    {
        if (!value.isPressed || _cooldownLeft > 0f) return;

        Transform target = FindTarget();
        if (target == null) return;

        _cooldownLeft = swapCooldown;

        Vector3 mine = transform.position;
        Vector3 theirs = target.position;

        if (swapEffect != null)
        {
            Instantiate(swapEffect, mine, Quaternion.identity);
            Instantiate(swapEffect, theirs, Quaternion.identity);
        }

        transform.position = theirs;
        target.position = mine;

        if (!preserveVelocity && _rb != null) _rb.linearVelocity = Vector2.zero;

        ScreenShake.Shake(0.1f, 0.08f);
        SoundPlayer.Play("swap");
    }

    Transform FindTarget()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, swapRange);
        Transform best = null;
        float bestDistance = float.MaxValue;

        foreach (var hit in hits)
        {
            if (!hit.CompareTag(swapTargetTag)) continue;

            if (requireLineOfSight)
            {
                Vector2 to = hit.transform.position - transform.position;
                if (Physics2D.Raycast(transform.position, to.normalized, to.magnitude, obstacleLayers))
                    continue;   // something is in the way
            }

            float d = Vector2.Distance(transform.position, hit.transform.position);
            if (d < bestDistance) { bestDistance = d; best = hit.transform; }
        }
        return best;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.6f, 0.3f, 1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, swapRange);
    }
}
