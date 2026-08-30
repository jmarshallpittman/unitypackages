using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// GAME 1303 — VERB: use the thing you are looking at. (Ex 2)
///
/// WHAT IT DOES
///   Watches for Interactable objects in range, focuses the nearest one, and
///   triggers it when the player presses Interact. Draws the prompt on screen.
///
/// SETUP
///   On the player: this script, plus an input action named "Interact" (Button).
///
/// The on-screen prompt here is deliberately ugly OnGUI text. You replace it with
/// a real UI Toolkit element in Ex 7 — that replacement is part of the exercise.
/// </summary>
[AddComponentMenu("GAME 1303/Verbs/Interactor")]
public class Interactor : MonoBehaviour
{
    [Tooltip("How close the player must be.")]
    public float interactRange = 1.8f;

    [Tooltip("Draw a temporary prompt on screen. Turn this off once you build real UI.")]
    public bool showPrompt = true;

    Interactable _focused;

    public Interactable Focused => _focused;

    void Update()
    {
        Interactable nearest = FindNearest();

        if (nearest != _focused)
        {
            if (_focused != null) _focused.Unfocus();
            _focused = nearest;
            if (_focused != null) _focused.Focus();
        }
    }

    void OnInteract(InputValue value)
    {
        if (!value.isPressed || _focused == null) return;
        _focused.Interact();
    }

    Interactable FindNearest()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, interactRange);
        Interactable best = null;
        float bestDistance = float.MaxValue;

        foreach (var hit in hits)
        {
            var it = hit.GetComponent<Interactable>();
            if (it == null || !it.CanInteract) continue;

            float d = Vector2.Distance(transform.position, hit.transform.position);
            if (d < bestDistance) { bestDistance = d; best = it; }
        }
        return best;
    }

    void OnGUI()
    {
        if (!showPrompt || _focused == null) return;

        var style = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(0, Screen.height - 120, Screen.width, 40), $"[E]  {_focused.prompt}", style);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
}
