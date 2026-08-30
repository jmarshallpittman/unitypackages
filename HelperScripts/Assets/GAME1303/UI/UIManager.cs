using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// GAME 1303 — every screen in your game, in one place. UI TOOLKIT. (Ex 7)
///
/// WHAT IT DOES
///   Owns one UXML document containing all five screens and shows exactly one at a
///   time, following GameStateManager. Also live-binds the HUD to Health and Score.
///
/// SETUP
///   1. On an empty GameObject named "UI", add a UIDocument component.
///   2. Assign GameUI.uxml as its Source Asset and GameUI.uss as the style sheet.
///   3. Add this script to the same object.
///   4. Assign health and score references (or leave empty to find them by tag).
///
/// WE USE UI TOOLKIT, NOT uGUI CANVAS. No Canvas, no RectTransform, no Text
/// components. The Screen Layout milestone requires it.
///
/// THE ELEMENT NAMES MATTER
///   This script finds elements by the names below. If you rename one in UI Builder,
///   rename it here too — or it silently stops updating, which is exactly what a
///   hard-coded HUD looks like to a grader.
/// </summary>
[AddComponentMenu("GAME 1303/UI/UI Manager")]
[RequireComponent(typeof(UIDocument))]
public class UIManager : MonoBehaviour
{
    // These strings must match the name= attributes in GameUI.uxml.
    const string TITLE  = "title-screen";
    const string HUD    = "hud";
    const string PAUSE  = "pause-screen";
    const string WIN    = "win-screen";
    const string LOSE   = "lose-screen";

    [Header("Behaviour")]
    [Tooltip("Show the title screen on load. Turn OFF while you are iterating on gameplay.")]
    public bool startAtTitle = true;

    [Tooltip("Follow GameStateManager automatically. Leave ON unless you are driving screens yourself.")]
    public bool followGameState = true;

    [Header("Data sources — leave empty to auto-find")]
    public Health playerHealth;
    public Score score;

    UIDocument _document;
    VisualElement _root;
    readonly Dictionary<string, VisualElement> _screens = new Dictionary<string, VisualElement>();

    Label _scoreLabel, _comboLabel, _finalScoreLabel;
    VisualElement _healthBarFill;

    void Awake()
    {
        _document = GetComponent<UIDocument>();
    }

    void OnEnable()
    {
        _root = _document.rootVisualElement;

        // Cache every screen by name.
        foreach (string name in new[] { TITLE, HUD, PAUSE, WIN, LOSE })
        {
            var element = _root.Q<VisualElement>(name);
            if (element == null)
                Debug.LogWarning($"[UIManager] No element named '{name}' in the UXML. Check UI Builder.", this);
            else
                _screens[name] = element;
        }

        _scoreLabel      = _root.Q<Label>("score-label");
        _comboLabel      = _root.Q<Label>("combo-label");
        _finalScoreLabel = _root.Q<Label>("final-score-label");
        _healthBarFill   = _root.Q<VisualElement>("health-bar-fill");

        WireButtons();
        FindSources();
        SubscribeToData();

        if (followGameState && GameStateManager.Instance != null)
            GameStateManager.Instance.OnStateChanged += HandleStateChanged;

        ShowScreen(startAtTitle ? TITLE : HUD);
        if (startAtTitle) Time.timeScale = 0f;   // hold the game until Start is pressed
    }

    void OnDisable()
    {
        if (followGameState && GameStateManager.Instance != null)
            GameStateManager.Instance.OnStateChanged -= HandleStateChanged;
    }

    // ---------------------------------------------------------------- screens

    /// <summary>Show one screen and hide the rest. Names: title-screen, hud, pause-screen, win-screen, lose-screen.</summary>
    public void ShowScreen(string screenName)
    {
        foreach (var pair in _screens)
            pair.Value.style.display = pair.Key == screenName ? DisplayStyle.Flex : DisplayStyle.None;

        // The HUD stays visible behind the pause screen — it reads as "the game is
        // still there, just stopped", which is what a pause should feel like.
        if (screenName == PAUSE && _screens.ContainsKey(HUD))
            _screens[HUD].style.display = DisplayStyle.Flex;

        if (screenName == WIN || screenName == LOSE) UpdateFinalScore();
    }

    void HandleStateChanged(GameStateManager.State state)
    {
        switch (state)
        {
            case GameStateManager.State.Playing: ShowScreen(HUD);   break;
            case GameStateManager.State.Paused:  ShowScreen(PAUSE); break;
            case GameStateManager.State.Won:     ShowScreen(WIN);   break;
            case GameStateManager.State.Lost:    ShowScreen(LOSE);  break;
        }
    }

    // ---------------------------------------------------------------- buttons

    void WireButtons()
    {
        // Every button in the UXML is found by name and given a job here.
        // Every button name is unique. Q<Button>() returns only the FIRST match, so
        // two buttons sharing a name leaves the second one dead — which reads to a
        // grader as a dead end, and costs a point in the Screen Layout milestone.
        Bind("start-button",          StartGame);
        Bind("quit-button",           Quit);

        Bind("resume-button",         Resume);
        Bind("pause-restart-button",  RestartGame);
        Bind("pause-menu-button",     BackToTitle);

        Bind("play-again-button",     RestartGame);
        Bind("win-menu-button",       BackToTitle);

        Bind("retry-button",          RestartGame);
        Bind("lose-menu-button",      BackToTitle);
    }

    void Bind(string buttonName, System.Action action)
    {
        var button = _root.Q<Button>(buttonName);
        if (button != null) button.clicked += action;
    }

    void StartGame()
    {
        Time.timeScale = 1f;
        ShowScreen(HUD);
    }

    void Resume()      { if (GameStateManager.Instance != null) GameStateManager.Instance.Resume(); }
    void RestartGame() { if (GameStateManager.Instance != null) GameStateManager.Instance.Restart(); }
    void Quit()        { if (GameStateManager.Instance != null) GameStateManager.Instance.Quit(); }

    void BackToTitle()
    {
        Time.timeScale = 0f;
        ShowScreen(TITLE);
    }

    // ---------------------------------------------------------------- live data

    void FindSources()
    {
        if (playerHealth == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerHealth = player.GetComponent<Health>();
        }
        if (score == null) score = Score.Instance ?? FindFirstObjectByType<Score>();
    }

    void SubscribeToData()
    {
        // THIS is what makes the HUD "live" rather than hard-coded. The grader will
        // check that the bar actually moves when you take damage.
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged.AddListener(UpdateHealthBar);
            UpdateHealthBar(playerHealth.Current);
        }

        if (score != null)
        {
            score.OnScoreChanged.AddListener(UpdateScore);
            score.OnComboChanged.AddListener(UpdateCombo);
            UpdateScore(score.Current);
            UpdateCombo(score.Combo);
        }
    }

    void UpdateHealthBar(int current)
    {
        if (_healthBarFill == null || playerHealth == null) return;
        _healthBarFill.style.width = Length.Percent(playerHealth.Normalized * 100f);
    }

    void UpdateScore(int value)
    {
        if (_scoreLabel != null) _scoreLabel.text = value.ToString("N0");
    }

    void UpdateCombo(int combo)
    {
        if (_comboLabel == null) return;
        _comboLabel.text = combo > 1 ? $"x{combo}" : "";
    }

    void UpdateFinalScore()
    {
        if (_finalScoreLabel != null && score != null)
            _finalScoreLabel.text = $"{score.Current:N0}   best {score.HighScore:N0}";
    }
}
