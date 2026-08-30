using UnityEngine;

/// <summary>
/// GAME 1303 — camera shake. (Ex 4)
///
/// SETUP
///   Put this on your Main Camera. Anything can then call
///   ScreenShake.Shake(0.2f, 0.1f) — amplitude in world units, duration in seconds.
///
/// THE MISTAKE EVERYONE MAKES
///   Shaking ten times too hard. Amplitude 0.1 is a solid hit. Amplitude 1.0 is a
///   building collapsing. If your shake is noticeable as "shake", it is too big —
///   good shake is felt, not seen.
///
/// If you are using Cinemachine (Ex 8), use an Impulse Source instead. This script
/// exists so you have shake before you get there.
/// </summary>
[AddComponentMenu("GAME 1303/Feedback/Screen Shake")]
public class ScreenShake : MonoBehaviour
{
    public static ScreenShake Instance { get; private set; }

    [Tooltip("Multiplies every shake request. Set to 0 to disable shake globally — a real accessibility option.")]
    [Range(0f, 2f)] public float globalScale = 1f;

    [Tooltip("How quickly a shake settles. Higher = snappier.")]
    public float damping = 12f;

    Vector3 _origin;
    float _amplitude;
    float _timeLeft;

    void Awake()
    {
        Instance = this;
        _origin = transform.localPosition;
    }

    /// <summary>Shake from anywhere. amplitude in world units, duration in seconds.</summary>
    public static void Shake(float amplitude, float duration)
    {
        if (Instance == null) return;
        Instance.ShakeLocal(amplitude, duration);
    }

    public void ShakeLocal(float amplitude, float duration)
    {
        // Keep the strongest shake rather than stacking them into a seizure.
        _amplitude = Mathf.Max(_amplitude, amplitude * globalScale);
        _timeLeft = Mathf.Max(_timeLeft, duration);
    }

    void LateUpdate()
    {
        if (_timeLeft > 0f)
        {
            _timeLeft -= Time.unscaledDeltaTime;
            Vector2 offset = Random.insideUnitCircle * _amplitude;
            transform.localPosition = _origin + (Vector3)offset;
            _amplitude = Mathf.Lerp(_amplitude, 0f, damping * Time.unscaledDeltaTime);
        }
        else
        {
            _amplitude = 0f;
            transform.localPosition = Vector3.Lerp(transform.localPosition, _origin, damping * Time.unscaledDeltaTime);
        }
    }
}
