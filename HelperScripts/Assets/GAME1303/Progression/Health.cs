using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// GAME 1303 — hit points, damage, and death. (Ex 9)
///
/// SETUP
///   On the player or an enemy. Hook the events in the Inspector:
///     OnDamaged  -> HitFlash.Flash(), SoundPlayer, camera shake
///     OnDeath    -> GameStateManager.Lose()  (on the player)
///                   or Destroy / spawn an effect (on an enemy)
///
/// THE VALUE THAT MATTERS
///   invulnerabilityTime. Without it, standing inside a hazard drains your whole
///   health bar in three frames and players cannot tell what killed them. 0.5s is
///   a sane default. This is the most common "my game is broken" bug in the course.
/// </summary>
[AddComponentMenu("GAME 1303/Progression/Health")]
public class Health : MonoBehaviour
{
    [System.Serializable] public class IntEvent : UnityEvent<int> { }

    [Header("Hit points")]
    public int maxHealth = 3;

    [Tooltip("Seconds of immunity after a hit. Below ~0.3 and overlapping hazards kill instantly.")]
    [Range(0f, 3f)] public float invulnerabilityTime = 0.5f;

    [Tooltip("Destroy this GameObject when it dies. Turn OFF for the player.")]
    public bool destroyOnDeath = false;

    [Header("Events")]
    [Tooltip("Passes the NEW current health.")]
    public IntEvent OnHealthChanged;
    public UnityEvent OnDamaged;
    public UnityEvent OnHealed;
    public UnityEvent OnDeath;

    public int Current { get; private set; }
    public bool IsDead => Current <= 0;
    public bool IsInvulnerable => _invulnerableUntil > Time.time;
    /// <summary>0–1. Bind your health bar to this.</summary>
    public float Normalized => maxHealth > 0 ? (float)Current / maxHealth : 0f;

    float _invulnerableUntil;

    void Awake()
    {
        Current = maxHealth;
    }

    void Start()
    {
        OnHealthChanged.Invoke(Current);   // let the UI show the starting value
    }

    /// <summary>Call from a Projectile, a hazard TriggerZone, or an enemy.</summary>
    public void TakeDamage(int amount)
    {
        if (IsDead || IsInvulnerable || amount <= 0) return;

        Current = Mathf.Max(0, Current - amount);
        _invulnerableUntil = Time.time + invulnerabilityTime;

        OnHealthChanged.Invoke(Current);
        OnDamaged.Invoke();
        SoundPlayer.Play("hurt");

        if (Current <= 0) Die();
    }

    /// <summary>Inspector-friendly single-point version, for hooking straight to a TriggerZone.</summary>
    public void TakeOneDamage() { TakeDamage(1); }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;

        Current = Mathf.Min(maxHealth, Current + amount);
        OnHealthChanged.Invoke(Current);
        OnHealed.Invoke();
        SoundPlayer.Play("heal");
    }

    /// <summary>Kill it outright, ignoring invulnerability. For kill volumes and instant hazards.</summary>
    public void Kill()
    {
        if (IsDead) return;
        Current = 0;
        OnHealthChanged.Invoke(0);
        Die();
    }

    /// <summary>Restore to full. Called by GameStateManager on checkpoint respawn.</summary>
    public void Revive()
    {
        Current = maxHealth;
        _invulnerableUntil = Time.time + invulnerabilityTime;
        OnHealthChanged.Invoke(Current);
    }

    void Die()
    {
        OnDeath.Invoke();
        SoundPlayer.Play("death");
        if (destroyOnDeath) Destroy(gameObject);
    }
}
