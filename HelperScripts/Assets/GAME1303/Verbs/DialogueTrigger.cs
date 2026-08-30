using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// GAME 1303 — shows a sequence of text beats. (Ex 6 — Story in the World)
///
/// WHAT IT DOES
///   Plays a list of lines one at a time, either on a timer or advanced by input.
///   Fires an event per line and one at the end, so you can move a camera, open a
///   door, or change the music partway through a conversation.
///
/// SETUP
///   Two ways to use it:
///     - As a walk-into trigger: add a Collider2D with IS TRIGGER, set playOnEnter.
///     - As a use-it object: add an Interactable and hook OnInteract -> Play().
///
/// THE DESIGN NOTE
///   Environmental storytelling beats a wall of text. Three short beats attached to
///   things the player chose to look at will land harder than twelve lines that
///   play automatically. The line limit in Ex 6 is a feature, not a restriction.
/// </summary>
[AddComponentMenu("GAME 1303/Verbs/Dialogue Trigger")]
public class DialogueTrigger : MonoBehaviour
{
    public enum Advance { Timed, OnInput }

    [System.Serializable] public class StringEvent : UnityEvent<string> { }

    [Header("The beats")]
    [Tooltip("One line per element. Keep them short — two lines of screen text maximum.")]
    [TextArea(1, 3)] public string[] beats;

    [Header("Playback")]
    public Advance advanceMode = Advance.Timed;
    [Tooltip("Seconds per beat in Timed mode.")]
    public float displayDuration = 3f;
    [Tooltip("Blank pause between beats. A short gap reads as a breath.")]
    public float gapDuration = 0.25f;
    [Tooltip("Play once and never again. Usually what you want for story beats.")]
    public bool playOnce = true;

    [Header("Trigger")]
    [Tooltip("Start automatically when the player walks in. Off = call Play() yourself.")]
    public bool playOnEnter = true;
    public string requiredTag = "Player";

    [Header("Debug display")]
    [Tooltip("Draws the current line on screen. Replace with real UI in Ex 7.")]
    public bool showDebugText = true;

    [Header("Events")]
    [Tooltip("Fires per line, passing the text. Hook your UI label here.")]
    public StringEvent OnBeat;
    public UnityEvent OnStarted;
    public UnityEvent OnFinished;

    public bool IsPlaying { get; private set; }
    public int CurrentBeat { get; private set; } = -1;

    bool _spent;
    bool _advanceRequested;
    string _visibleText = "";

    void OnTriggerEnter2D(Collider2D other) { TryAutoPlay(other.gameObject); }
    void OnTriggerEnter(Collider other)     { TryAutoPlay(other.gameObject); }

    void TryAutoPlay(GameObject other)
    {
        if (!playOnEnter) return;
        if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag)) return;
        Play();
    }

    /// <summary>Start the sequence. Hook an Interactable's OnInteract to this.</summary>
    public void Play()
    {
        if (IsPlaying) return;
        if (playOnce && _spent) return;
        if (beats == null || beats.Length == 0) return;

        _spent = true;
        StartCoroutine(PlayRoutine());
    }

    /// <summary>Call from an input action or a button in OnInput mode.</summary>
    public void Advance() { _advanceRequested = true; }

    public void Stop()
    {
        StopAllCoroutines();
        IsPlaying = false;
        _visibleText = "";
    }

    IEnumerator PlayRoutine()
    {
        IsPlaying = true;
        OnStarted.Invoke();

        for (int i = 0; i < beats.Length; i++)
        {
            CurrentBeat = i;
            _visibleText = beats[i];
            OnBeat.Invoke(beats[i]);
            SoundPlayer.Play("dialogue");

            if (advanceMode == Advance.Timed)
            {
                yield return new WaitForSeconds(displayDuration);
            }
            else
            {
                _advanceRequested = false;
                // Wait until something calls Advance().
                while (!_advanceRequested) yield return null;
            }

            _visibleText = "";
            if (gapDuration > 0f) yield return new WaitForSeconds(gapDuration);
        }

        CurrentBeat = -1;
        IsPlaying = false;
        OnFinished.Invoke();
    }

    void OnGUI()
    {
        if (!showDebugText || string.IsNullOrEmpty(_visibleText)) return;

        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        style.normal.textColor = Color.white;

        float w = Screen.width * 0.7f;
        GUI.Label(new Rect((Screen.width - w) * 0.5f, Screen.height - 160f, w, 100f), _visibleText, style);
    }
}
