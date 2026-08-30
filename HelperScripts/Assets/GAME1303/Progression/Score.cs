using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// GAME 1303 — score, combo, and high score. (Ex 9)
///
/// SETUP
///   One in the scene, on your GameManager. Pickups call Score.Add(10) or hook
///   TriggerZone -> Score.AddTen() in the Inspector.
///
/// THE DESIGN QUESTION
///   comboWindow. A short window (1s) makes combos about speed and rewards
///   aggression. A long one (5s) makes them about not making mistakes. That single
///   number decides how your players will play.
/// </summary>
[AddComponentMenu("GAME 1303/Progression/Score")]
public class Score : MonoBehaviour
{
    [System.Serializable] public class IntEvent : UnityEvent<int> { }

    public static Score Instance { get; private set; }

    [Header("Combo")]
    [Tooltip("Seconds to score again before the combo resets. Short = a speed game. Long = a consistency game.")]
    public float comboWindow = 2f;
    [Tooltip("Each combo step multiplies points by this much. 0.5 means x1, x1.5, x2 ...")]
    public float comboStep = 0.5f;
    [Tooltip("Cap so the multiplier does not run away.")]
    public int maxCombo = 8;

    [Header("High score")]
    [Tooltip("Saves the best score between sessions using PlayerPrefs.")]
    public bool saveHighScore = true;
    public string highScoreKey = "GAME1303_HighScore";

    [Header("Events")]
    public IntEvent OnScoreChanged;
    public IntEvent OnComboChanged;
    public UnityEvent OnNewHighScore;

    public int Current { get; private set; }
    public int Combo { get; private set; }
    public int HighScore { get; private set; }

    float _comboExpiry;

    void Awake()
    {
        Instance = this;
        HighScore = saveHighScore ? PlayerPrefs.GetInt(highScoreKey, 0) : 0;
    }

    void Start() { OnScoreChanged.Invoke(Current); }

    void Update()
    {
        if (Combo > 0 && Time.time > _comboExpiry)
        {
            Combo = 0;
            OnComboChanged.Invoke(Combo);
        }
    }

    /// <summary>Add points, with the combo multiplier applied.</summary>
    public static void Add(int basePoints)
    {
        if (Instance == null) return;
        Instance.AddLocal(basePoints);
    }

    public void AddLocal(int basePoints)
    {
        Combo = Mathf.Min(Combo + 1, maxCombo);
        _comboExpiry = Time.time + comboWindow;

        float multiplier = 1f + (Combo - 1) * comboStep;
        Current += Mathf.RoundToInt(basePoints * multiplier);

        OnScoreChanged.Invoke(Current);
        OnComboChanged.Invoke(Combo);
        SoundPlayer.Play("score");

        if (Current > HighScore)
        {
            HighScore = Current;
            if (saveHighScore)
            {
                PlayerPrefs.SetInt(highScoreKey, HighScore);
                PlayerPrefs.Save();
            }
            OnNewHighScore.Invoke();
        }
    }

    // Inspector-friendly wrappers — UnityEvents cannot pass an int from the editor
    // without extra work, so these give you ready-made buttons to hook triggers to.
    public void AddOne()     { AddLocal(1); }
    public void AddFive()    { AddLocal(5); }
    public void AddTen()     { AddLocal(10); }
    public void AddFifty()   { AddLocal(50); }
    public void AddHundred() { AddLocal(100); }

    public void ResetScore()
    {
        Current = 0;
        Combo = 0;
        OnScoreChanged.Invoke(Current);
        OnComboChanged.Invoke(Combo);
    }

    public void ClearHighScore()
    {
        HighScore = 0;
        PlayerPrefs.DeleteKey(highScoreKey);
    }
}
