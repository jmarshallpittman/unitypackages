using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// GAME 1303 — remembers where the player was so failure costs seconds instead of minutes.
///
/// WHAT IT DOES
///   When the player touches it, records the position. GameStateManager sends the
///   player back here on failure if respawnAtCheckpoint is ticked.
///
/// HOW TO USE IT
///   Add a trigger collider and this script. Place them where you want failure to
///   stop hurting — usually just after something hard.
///
/// THE DESIGN QUESTION
///   Checkpoint spacing IS your difficulty curve. Far apart makes each attempt
///   precious; close together makes players willing to try the risky thing.
///   Decide which player you want, then place accordingly.
/// </summary>
[AddComponentMenu("GAME 1303/Core/Checkpoint")]
public class Checkpoint : MonoBehaviour
{
    /// <summary>Where the most recently touched checkpoint was. Static, so it survives a respawn.</summary>
    public static Vector3 LastPosition { get; private set; }

    /// <summary>The checkpoint currently active, if you need to highlight it.</summary>
    public static Checkpoint Active { get; private set; }

    [Tooltip("Only this tag activates the checkpoint.")]
    public string requiredTag = "Player";

    [Tooltip("Offset from this object's position where the player actually reappears.")]
    public Vector3 spawnOffset = Vector3.zero;

    [Tooltip("Fires the first time this checkpoint is reached. Good for a sound or a flag animation.")]
    public UnityEvent OnActivated;

    bool _claimed;

    void Awake()
    {
        // Before any checkpoint is touched, "last checkpoint" means the level start.
        if (Active == null) LastPosition = transform.position + spawnOffset;
    }

    void OnTriggerEnter2D(Collider2D other) { TryClaim(other.gameObject); }
    void OnTriggerEnter(Collider other)     { TryClaim(other.gameObject); }

    void TryClaim(GameObject other)
    {
        if (_claimed) return;
        if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag)) return;

        _claimed = true;
        Active = this;
        LastPosition = transform.position + spawnOffset;
        OnActivated.Invoke();
    }

    /// <summary>Call when loading a new scene so an old checkpoint does not leak into it.</summary>
    public static void ResetAll()
    {
        Active = null;
        LastPosition = Vector3.zero;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = _claimed ? Color.green : new Color(1f, 0.8f, 0f, 0.8f);
        Gizmos.DrawWireSphere(transform.position + spawnOffset, 0.4f);
        Gizmos.DrawLine(transform.position, transform.position + spawnOffset);
    }
}
