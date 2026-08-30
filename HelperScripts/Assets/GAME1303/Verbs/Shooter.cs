using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// GAME 1303 — VERB: fire a projectile. (Ex 2)
///
/// SETUP
///   On the player: this script, plus an input action named "Fire" (Button).
///   Assign projectilePrefab — a prefab with a Collider2D (Is Trigger) and the
///   Projectile script on it.
///
/// THE DESIGN QUESTION
///   fireRate and canMoveWhileFiring together decide what kind of game this is.
///   Fast fire + free movement = a power fantasy. Slow fire + rooted = every shot
///   is a decision. Neither is better; they are different games.
///
/// THE TRAP
///   Set the projectile's lifetime. At 0 they never despawn, and after two minutes
///   you have four thousand of them and a frozen editor.
/// </summary>
[AddComponentMenu("GAME 1303/Verbs/Shooter")]
public class Shooter : MonoBehaviour
{
    [Header("Projectile")]
    public GameObject projectilePrefab;
    [Tooltip("Where shots appear. Leave empty to fire from the player's centre.")]
    public Transform muzzle;
    public float projectileSpeed = 14f;

    [Header("Rate")]
    [Tooltip("Shots per second. This is a rate limit, not an auto-fire.")]
    public float fireRate = 4f;
    [Tooltip("Hold the button to keep firing, or require a press per shot.")]
    public bool automatic = false;

    [Header("Aim")]
    [Tooltip("Aim at the mouse pointer. Off = fire in the direction the player faces.")]
    public bool aimAtPointer = true;
    [Tooltip("Random spread in degrees. A little makes rapid fire feel alive; a lot feels broken.")]
    [Range(0f, 30f)] public float spread = 0f;

    [Header("Feel")]
    [Tooltip("Push the player backwards on each shot. Try 2 on a shotgun.")]
    public float recoil = 0f;
    public float shakeAmount = 0.08f;

    float _cooldown;
    bool _holding;
    Rigidbody2D _rb;

    void Awake() { _rb = GetComponent<Rigidbody2D>(); }

    void OnFire(InputValue value)
    {
        _holding = value.isPressed;
        if (value.isPressed && !automatic) TryFire();
    }

    void Update()
    {
        _cooldown -= Time.deltaTime;
        if (automatic && _holding) TryFire();
    }

    void TryFire()
    {
        if (_cooldown > 0f) return;
        if (projectilePrefab == null)
        {
            Debug.LogWarning("[Shooter] No projectilePrefab assigned.", this);
            return;
        }

        _cooldown = 1f / Mathf.Max(fireRate, 0.01f);

        Vector3 origin = muzzle != null ? muzzle.position : transform.position;
        Vector2 dir = AimDirection();

        if (spread > 0f)
            dir = Quaternion.Euler(0f, 0f, Random.Range(-spread, spread)) * dir;

        GameObject shot = Instantiate(projectilePrefab, origin, Quaternion.identity);

        var proj = shot.GetComponent<Projectile>();
        if (proj != null) proj.Launch(dir, projectileSpeed, gameObject);
        else
        {
            var rb = shot.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = dir * projectileSpeed;
        }

        if (recoil > 0f && _rb != null) _rb.AddForce(-dir * recoil, ForceMode2D.Impulse);
        ScreenShake.Shake(shakeAmount, 0.06f);
        SoundPlayer.Play("shoot");
    }

    Vector2 AimDirection()
    {
        if (aimAtPointer && Mouse.current != null && Camera.main != null)
        {
            Vector3 screen = Mouse.current.position.ReadValue();
            screen.z = Mathf.Abs(Camera.main.transform.position.z - transform.position.z);
            Vector3 world = Camera.main.ScreenToWorldPoint(screen);
            Vector2 d = (Vector2)(world - transform.position);
            if (d.sqrMagnitude > 0.001f) return d.normalized;
        }
        return transform.localScale.x < 0 ? Vector2.left : Vector2.right;
    }
}
