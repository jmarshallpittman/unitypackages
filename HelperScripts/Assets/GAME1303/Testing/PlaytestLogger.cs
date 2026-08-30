using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// GAME 1303 — turns playtesting from impressions into data. (Ex 10)
///
/// WHAT IT DOES
///   Writes timestamped events to a text file on disk. After three testers you have
///   three logs, and "the second jump is too hard" stops being an opinion and starts
///   being a number.
///
/// SETUP
///   One in the scene. It logs session start/end and deaths automatically if you
///   hook Health.OnDeath to LogDeath(). Add your own with
///   PlaytestLogger.Log("reached room 3").
///
/// WHERE THE FILE GOES
///   Application.persistentDataPath. Press the "Log Path" button in the Inspector
///   context menu, or read the path printed in the Console on start.
///     Windows: C:/Users/YOU/AppData/LocalLow/CompanyName/ProductName/
///
/// The Ex 10 rubric asks for playtest evidence. This file IS the evidence.
/// </summary>
[AddComponentMenu("GAME 1303/Testing/Playtest Logger")]
public class PlaytestLogger : MonoBehaviour
{
    public static PlaytestLogger Instance { get; private set; }

    [Header("Session")]
    [Tooltip("Name or number of the tester. Change this between testers so logs do not blur together.")]
    public string testerName = "tester-01";

    [Tooltip("Write a new file per session rather than appending to one.")]
    public bool newFilePerSession = true;

    [Header("Automatic logging")]
    public bool logSessionStartEnd = true;
    public bool logSceneChanges = true;
    [Tooltip("Log a line every N seconds so you can see where time actually went.")]
    public float heartbeatSeconds = 30f;

    [Header("Console")]
    [Tooltip("Also print to the Unity console while you develop.")]
    public bool echoToConsole = true;

    string _path;
    float _sessionStart;
    float _nextHeartbeat;
    readonly List<string> _buffer = new List<string>();

    public float SessionTime => Time.time - _sessionStart;

    void Awake()
    {
        Instance = this;
        _sessionStart = Time.time;

        string stamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string file = newFilePerSession
            ? $"playtest_{testerName}_{stamp}.txt"
            : $"playtest_{testerName}.txt";
        _path = Path.Combine(Application.persistentDataPath, file);

        if (logSessionStartEnd)
        {
            Write($"=== SESSION START  tester={testerName}  {System.DateTime.Now} ===");
            Write($"scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
        }

        Debug.Log($"[PlaytestLogger] Writing to:\n{_path}");
    }

    void Update()
    {
        if (heartbeatSeconds > 0f && Time.time >= _nextHeartbeat)
        {
            _nextHeartbeat = Time.time + heartbeatSeconds;
            if (SessionTime > 1f) Write($"still playing  t={SessionTime:F0}s");
        }
    }

    /// <summary>Log anything, from anywhere. PlaytestLogger.Log("opened the red door")</summary>
    public static void Log(string message)
    {
        if (Instance == null) { Debug.Log($"[Playtest] {message}"); return; }
        Instance.Write(message);
    }

    // Inspector-friendly wrappers so you can hook these to UnityEvents with no code.
    public void LogDeath()          { Write("DEATH"); }
    public void LogWin()            { Write("WIN"); }
    public void LogLevelComplete()  { Write("LEVEL COMPLETE"); }
    public void LogCheckpoint()     { Write("CHECKPOINT"); }
    public void LogCustom(string s) { Write(s); }

    void Write(string message)
    {
        string line = $"[{SessionTime,7:F1}s]  {message}";
        _buffer.Add(line);
        if (echoToConsole) Debug.Log($"[Playtest] {line}");
        Flush();
    }

    void Flush()
    {
        try
        {
            var sb = new StringBuilder();
            foreach (string l in _buffer) sb.AppendLine(l);
            File.WriteAllText(_path, sb.ToString());
        }
        catch (IOException e)
        {
            Debug.LogWarning($"[PlaytestLogger] Could not write log: {e.Message}");
        }
    }

    void OnApplicationQuit()
    {
        if (logSessionStartEnd) Write($"=== SESSION END  total={SessionTime:F0}s ===");
    }

    [ContextMenu("Print Log Path")]
    void PrintPath() { Debug.Log(_path); }
}
