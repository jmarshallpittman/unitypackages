using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// GAME 1303 — a collider that fires Inspector events when something enters or leaves it.
///
/// WHAT IT DOES
///   Turns any trigger collider into something you can wire up without writing code.
///   Goals, hazards, doors, checkpoints, cutscene triggers, music changes, tutorial
///   popups — all of them are this script with different events attached.
///
/// HOW TO USE IT
///   1. Add a Collider2D (or Collider) and tick IS TRIGGER.
///   2. Add this script.
///   3. Set requiredTag to "Player".
///   4. Under On Enter (), click +, drag in your GameManager, and pick
///      GameStateManager -> Win() or Lose().
///
/// THE TRAP
///   A UnityEvent slot with an object but NO function selected does nothing, silently.
///   If your trigger "isn't working", check the dropdown says something other than
///   "No Function" before you check anything else.
/// </summary>
[AddComponentMenu("GAME 1303/Core/Trigger Zone")]
public class TriggerZone : MonoBehaviour
{
    [Tooltip("Only objects with this tag fire the events. Leave empty to accept anything.")]
    public string requiredTag = "Player";

    [Tooltip("Fire once and then stop. ON for goals and pickups, OFF for hazards.")]
    public bool triggerOnce = false;

    [Header("Events")]
    public UnityEvent OnEnter;
    public UnityEvent OnExit;

    [Header("Gizmo")]
    [Tooltip("Colour of the outline drawn in the Scene view so you can see invisible triggers.")]
    public Color gizmoColor = new Color(0f, 1f, 0.4f, 0.35f);

    bool _spent;

    // Unity calls the 2D and 3D versions separately, so we handle both and funnel
    // them into one place. That way the same script works for every track.
    void OnTriggerEnter2D(Collider2D other) { HandleEnter(other.gameObject); }
    void OnTriggerExit2D(Collider2D other)  { HandleExit(other.gameObject); }
    void OnTriggerEnter(Collider other)     { HandleEnter(other.gameObject); }
    void OnTriggerExit(Collider other)      { HandleExit(other.gameObject); }

    void HandleEnter(GameObject other)
    {
        if (!Accepts(other)) return;
        if (triggerOnce && _spent) return;
        _spent = true;
        OnEnter.Invoke();
    }

    void HandleExit(GameObject other)
    {
        if (!Accepts(other)) return;
        if (triggerOnce && _spent) return;
        OnExit.Invoke();
    }

    bool Accepts(GameObject other)
    {
        return string.IsNullOrEmpty(requiredTag) || other.CompareTag(requiredTag);
    }

    // Draws the trigger in the Scene view. Trigger colliders are invisible at runtime,
    // so this is the only way to see where you actually put them.
    void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;

        var box2d = GetComponent<BoxCollider2D>();
        if (box2d != null)
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box2d.offset, box2d.size);
            return;
        }

        var box3d = GetComponent<BoxCollider>();
        if (box3d != null)
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box3d.center, box3d.size);
        }
    }
}
