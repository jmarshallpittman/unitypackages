using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// GAME 1303 — anything the player can use. (Ex 2, and the backbone of the Narrative track)
///
/// SETUP
///   On any object with a Collider2D: this script. Then hook OnInteract in the
///   Inspector to whatever should happen — open a door, play a line, toggle a light.
///   No code required.
///
/// The prompt string is what an Interactor shows when you are close enough.
/// Write it as a verb phrase: "Open", "Read the note", "Pull lever".
/// </summary>
[AddComponentMenu("GAME 1303/Verbs/Interactable")]
public class Interactable : MonoBehaviour
{
    [Tooltip("Shown when the player is in range. Write it as a verb: \"Open\", \"Read\".")]
    public string prompt = "Interact";

    [Tooltip("Can this be used more than once?")]
    public bool repeatable = true;

    [Tooltip("Fires when the player interacts. Wire this in the Inspector.")]
    public UnityEvent OnInteract;

    [Tooltip("Fires when the player comes in range / leaves range. Good for a highlight.")]
    public UnityEvent OnFocused;
    public UnityEvent OnUnfocused;

    bool _spent;

    public bool CanInteract => repeatable || !_spent;

    /// <summary>Called by Interactor. You can also call it from a TriggerZone.</summary>
    public void Interact()
    {
        if (!CanInteract) return;
        _spent = true;
        OnInteract.Invoke();
        SoundPlayer.Play("interact");
    }

    public void Focus()   { OnFocused.Invoke(); }
    public void Unfocus() { OnUnfocused.Invoke(); }
}
