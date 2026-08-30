using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// GAME 1303 — the single source of truth for what the game is currently doing.
///
/// WHAT IT DOES
///   Holds the game in exactly one state (Playing / Paused / Won / Lost) and tells
///   everything else when that changes. Triggers, health, and timers call Win() and
///   Lose(); the UI, audio, and gameplay scripts listen. Nothing else should be
///   deciding whether the game is over.
///
/// HOW TO USE IT
///   Put ONE of these in your scene, on an empty GameObject named "GameManager".
///   Hook TriggerZone events to Win() and Lose() in the Inspector — no code needed.
///
/// THE VALUE THAT MATTERS
///   restartDelay. It is the difference between Super Meat Boy and Dark Souls.
///   Under 0.3s failure feels blameless; over 1.5s it feels dreadful. Both are
///   valid designs. Pick one on purpose.
/// </summary>
[AddComponentMenu("GAME 1303/Core/Game State Manager")]
public class GameStateManager : MonoBehaviour
{
    public enum State { Playing, Paused, Won, Lost }

    /// <summary>The one in the scene. Other scripts reach it with GameStateManager.Instance.</summary>
    public static GameStateManager Instance { get; private set; }

    [Header("Restart")]
    [Tooltip("Key that restarts while you are developing. Remove or change for your final build.")]
    public Key restartKey = Key.R;
    [Tooltip("Seconds between failing and playing again. THE consequence dial — tune this deliberately.")]
    [Range(0f, 3f)] public float restartDelay = 0f;

    [Header("Lives")]
    [Tooltip("0 = disabled. Above 0, Lose() spends a life and only ends the game at zero.")]
    public int lives = 0;

    [Header("Respawn")]
    [Tooltip("Send the player to the last Checkpoint instead of reloading the whole scene.")]
    public bool respawnAtCheckpoint = false;
    [Tooltip("Drag your player here if using checkpoint respawn. Leave empty to find by tag.")]
    public Transform player;

    [Header("Debug")]
    [Tooltip("Draws the current state on screen. Your temporary UI until Ex 7 (UI Toolkit).")]
    public bool showDebugState = true;

    [Header("Events — wire these in the Inspector")]
    public UnityEvent OnWin;
    public UnityEvent OnLose;
    public UnityEvent OnRestart;
    public UnityEvent OnPause;
    public UnityEvent OnResume;

    /// <summary>Fires on every state change. Subscribe from code: GameStateManager.Instance.OnStateChanged += ...</summary>
    public event Action<State> OnStateChanged;

    public State Current { get; private set; } = State.Playing;
    public int LivesRemaining { get; private set; }

    int _startingLives;
    float _restartTimer = -1f;

    void Awake()
    {
        // Last one in wins. Two managers in a scene is always a mistake, so say so.
        if (Instance != null && Instance != this)
            Debug.LogWarning("[GameStateManager] More than one in the scene. There should be exactly one.", this);
        Instance = this;

        _startingLives = lives;
        LivesRemaining = lives;

        if (player == null)
        {
            var found = GameObject.FindGameObjectWithTag("Player");
            if (found != null) player = found.transform;
        }
    }

    void Update()
    {
        // Manual restart key. Uses the NEW Input System — Keyboard.current, not Input.GetKey.
        if (Keyboard.current != null && Keyboard.current[restartKey].wasPressedThisFrame)
            Restart();

        // Delayed automatic restart after a loss.
        if (_restartTimer > 0f)
        {
            _restartTimer -= Time.unscaledDeltaTime;   // unscaled so it still runs at timeScale 0
            if (_restartTimer <= 0f)
            {
                _restartTimer = -1f;
                if (respawnAtCheckpoint) RespawnAtCheckpoint();
                else Restart();
            }
        }
    }

    // ---------------------------------------------------------------- state changes

    /// <summary>Call from a goal trigger. Ends the game in the player's favour.</summary>
    public void Win()
    {
        if (Current != State.Playing) return;   // ignore a second goal touch
        SetState(State.Won);
        OnWin.Invoke();
    }

    /// <summary>Call from a hazard, a kill volume, or Health.OnDeath.</summary>
    public void Lose()
    {
        if (Current != State.Playing) return;

        // Lives mode: spend one and keep playing until they run out.
        if (_startingLives > 0)
        {
            LivesRemaining--;
            if (LivesRemaining > 0)
            {
                _restartTimer = Mathf.Max(restartDelay, 0.01f);
                return;
            }
        }

        SetState(State.Lost);
        OnLose.Invoke();

        if (restartDelay > 0f || respawnAtCheckpoint)
            _restartTimer = Mathf.Max(restartDelay, 0.01f);
    }

    /// <summary>Reloads the current scene from the top.</summary>
    public void Restart()
    {
        Time.timeScale = 1f;    // always clear the pause before loading, or the new scene is frozen
        OnRestart.Invoke();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>Moves the player back to the last Checkpoint without reloading the scene.</summary>
    public void RespawnAtCheckpoint()
    {
        if (player == null)
        {
            Debug.LogWarning("[GameStateManager] respawnAtCheckpoint is on but no player is assigned.", this);
            Restart();
            return;
        }

        player.position = Checkpoint.LastPosition;

        // Stop any inherited momentum, or the player arrives already falling.
        var rb2d = player.GetComponent<Rigidbody2D>();
        if (rb2d != null) rb2d.linearVelocity = Vector2.zero;
        var rb3d = player.GetComponent<Rigidbody>();
        if (rb3d != null) rb3d.linearVelocity = Vector3.zero;

        var health = player.GetComponent<Health>();
        if (health != null) health.Revive();

        SetState(State.Playing);
    }

    public void TogglePause()
    {
        if (Current == State.Playing) Pause();
        else if (Current == State.Paused) Resume();
    }

    public void Pause()
    {
        if (Current != State.Playing) return;
        Time.timeScale = 0f;
        SetState(State.Paused);
        OnPause.Invoke();
    }

    public void Resume()
    {
        if (Current != State.Paused) return;
        Time.timeScale = 1f;
        SetState(State.Playing);
        OnResume.Invoke();
    }

    /// <summary>Quits the application. In the editor this does nothing visible — that is expected.</summary>
    public void Quit()
    {
        Time.timeScale = 1f;
        Application.Quit();
    }

    public void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    void SetState(State next)
    {
        if (Current == next) return;
        Current = next;
        OnStateChanged?.Invoke(next);
    }

    // ---------------------------------------------------------------- debug display

    void OnGUI()
    {
        if (!showDebugState) return;

        var style = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
        style.normal.textColor = Current switch
        {
            State.Won    => Color.green,
            State.Lost   => Color.red,
            State.Paused => Color.yellow,
            _            => Color.white
        };

        string text = Current.ToString().ToUpper();
        if (_startingLives > 0) text += $"   lives {LivesRemaining}";
        if (Current != State.Playing) text += $"\n[{restartKey}] restart";

        GUI.Label(new Rect(20, 20, 600, 120), text, style);
    }
}
