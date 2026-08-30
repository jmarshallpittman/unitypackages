using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// GAME 1303 — spawns things over time, and gets harder as it goes. (Ex 9)
///
/// WHAT IT DOES
///   Spawns a prefab on a timer, in waves, or on a trigger. Uses an ObjectPool if
///   one is attached.
///
/// THE VALUE THAT MATTERS
///   rampRate IS YOUR DIFFICULTY CURVE. It is not a technical setting — it is the
///   single number that decides whether your game feels like a gentle warm-up or an
///   immediate wall. Graph it before you tune it (Ex 9).
/// </summary>
[AddComponentMenu("GAME 1303/Progression/Spawner")]
public class Spawner : MonoBehaviour
{
    public enum Mode { Continuous, Waves, Manual }

    [Header("What")]
    public GameObject prefab;
    [Tooltip("Optional. If present, spawned objects are recycled instead of created.")]
    public ObjectPool pool;

    [Header("When")]
    public Mode mode = Mode.Continuous;
    [Tooltip("Seconds between spawns at the start.")]
    public float spawnInterval = 2f;
    [Tooltip("How many per wave (Waves mode).")]
    public int waveSize = 5;
    [Tooltip("Seconds between waves.")]
    public float waveInterval = 6f;
    [Tooltip("Start spawning as soon as the scene runs.")]
    public bool startAutomatically = true;

    [Header("Difficulty ramp")]
    [Tooltip("YOUR DIFFICULTY CURVE. Fraction the interval shrinks per spawn. 0 = flat, 0.02 = a gentle climb, 0.1 = brutal within a minute.")]
    [Range(0f, 0.2f)] public float rampRate = 0.02f;
    [Tooltip("The fastest it is ever allowed to get. Without a floor, ramping eventually spawns every frame.")]
    public float minimumInterval = 0.35f;

    [Header("Where")]
    [Tooltip("Spawn points. Empty = spawn at this object's position.")]
    public Transform[] spawnPoints;
    [Tooltip("Random offset around the chosen point.")]
    public Vector2 randomOffset = Vector2.zero;

    [Header("Limits")]
    [Tooltip("Stop spawning past this many alive at once. 0 = no limit.")]
    public int maxAlive = 0;

    [Header("Events")]
    public UnityEvent OnSpawn;
    public UnityEvent OnWaveComplete;

    public bool IsRunning { get; private set; }
    public int SpawnedTotal { get; private set; }
    public float CurrentInterval { get; private set; }

    float _timer;
    int _aliveCount;
    int _inWave;

    void Awake()
    {
        CurrentInterval = spawnInterval;
        if (pool == null) pool = GetComponent<ObjectPool>();
    }

    void Start()
    {
        if (startAutomatically && mode != Mode.Manual) StartSpawning();
    }

    public void StartSpawning() { IsRunning = true; _timer = CurrentInterval; }
    public void StopSpawning()  { IsRunning = false; }

    public void ResetSpawner()
    {
        SpawnedTotal = 0;
        _aliveCount = 0;
        _inWave = 0;
        CurrentInterval = spawnInterval;
    }

    void Update()
    {
        if (!IsRunning || mode == Mode.Manual) return;

        _timer -= Time.deltaTime;
        if (_timer > 0f) return;

        if (maxAlive > 0 && _aliveCount >= maxAlive) { _timer = 0.25f; return; }

        SpawnOne();

        if (mode == Mode.Waves)
        {
            _inWave++;
            if (_inWave >= waveSize)
            {
                _inWave = 0;
                _timer = waveInterval;
                OnWaveComplete.Invoke();
                return;
            }
            _timer = 0.15f;              // quick succession inside a wave
        }
        else
        {
            // Apply the ramp: each spawn shortens the next gap a little.
            CurrentInterval = Mathf.Max(minimumInterval, CurrentInterval * (1f - rampRate));
            _timer = CurrentInterval;
        }
    }

    /// <summary>Spawn one now. Hook this to a TriggerZone for Manual mode.</summary>
    public void SpawnOne()
    {
        if (prefab == null && pool == null) return;

        Vector3 position = ChoosePosition();

        GameObject go = pool != null
            ? pool.Get(position, Quaternion.identity)
            : Instantiate(prefab, position, Quaternion.identity);

        if (go == null) return;

        SpawnedTotal++;
        _aliveCount++;

        // Track death so maxAlive stays accurate.
        var health = go.GetComponent<Health>();
        if (health != null) health.OnDeath.AddListener(() => _aliveCount = Mathf.Max(0, _aliveCount - 1));

        OnSpawn.Invoke();
    }

    Vector3 ChoosePosition()
    {
        Vector3 basePosition = transform.position;
        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            Transform t = spawnPoints[Random.Range(0, spawnPoints.Length)];
            if (t != null) basePosition = t.position;
        }

        return basePosition + new Vector3(
            Random.Range(-randomOffset.x, randomOffset.x),
            Random.Range(-randomOffset.y, randomOffset.y),
            0f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.8f);
        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            foreach (var t in spawnPoints)
            {
                if (t == null) continue;
                Gizmos.DrawWireCube(t.position,
                    new Vector3(randomOffset.x * 2f + 0.3f, randomOffset.y * 2f + 0.3f, 0.1f));
            }
        }
        else
        {
            Gizmos.DrawWireSphere(transform.position, 0.3f);
        }
    }
}
