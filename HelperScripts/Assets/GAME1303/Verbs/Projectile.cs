using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// GAME 1303 — the thing a Shooter fires.
///
/// SETUP
///   On a prefab: Sprite Renderer, Collider2D with IS TRIGGER ticked, this script.
///   A Rigidbody2D is optional — this script moves itself.
///
/// ALWAYS SET LIFETIME. At 0 the projectile lives forever. Two minutes of holding
/// the fire button and your scene has four thousand of them in it.
/// </summary>
[AddComponentMenu("GAME 1303/Verbs/Projectile")]
public class Projectile : MonoBehaviour
{
    [Header("Life")]
    [Tooltip("Seconds before it removes itself. NEVER leave this at 0.")]
    public float lifetime = 2.5f;
    [Tooltip("Destroy on any collision, or pass through and keep going.")]
    public bool destroyOnHit = true;

    [Header("Damage")]
    public int damage = 1;
    [Tooltip("Only objects with one of these tags take damage. Empty = everything with Health.")]
    public string[] damageTags = { "Enemy" };

    [Header("Feel")]
    [Tooltip("Spawned where the projectile dies. An impact puff sells a hit more than the hit does.")]
    public GameObject impactEffect;
    public UnityEvent OnHit;

    Vector2 _velocity;
    GameObject _owner;

    /// <summary>Called by Shooter. Also usable from your own scripts.</summary>
    public void Launch(Vector2 direction, float speed, GameObject owner = null)
    {
        _velocity = direction.normalized * speed;
        _owner = owner;

        // Point the sprite along its travel direction.
        float angle = Mathf.Atan2(_velocity.y, _velocity.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    void Start()
    {
        if (lifetime <= 0f)
            Debug.LogWarning("[Projectile] lifetime is 0 — this will never despawn.", this);
        else
            Destroy(gameObject, lifetime);
    }

    void Update()
    {
        transform.position += (Vector3)(_velocity * Time.deltaTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_owner != null && other.gameObject == _owner) return;   // never shoot yourself

        bool tagMatches = damageTags.Length == 0;
        foreach (string t in damageTags)
            if (other.CompareTag(t)) { tagMatches = true; break; }

        if (tagMatches)
        {
            var health = other.GetComponent<Health>();
            if (health != null) health.TakeDamage(damage);
        }

        OnHit.Invoke();
        if (impactEffect != null) Instantiate(impactEffect, transform.position, Quaternion.identity);
        SoundPlayer.Play("impact");

        if (destroyOnHit) Destroy(gameObject);
    }
}
