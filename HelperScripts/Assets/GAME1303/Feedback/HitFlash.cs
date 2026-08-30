using System.Collections;
using UnityEngine;

/// <summary>
/// GAME 1303 — flash a sprite white when it gets hit. (Ex 4)
///
/// WHAT IT DOES
///   The cheapest, most effective piece of juice there is. One frame of white on
///   impact does more for readability than any particle effect.
///
/// SETUP
///   On anything with a SpriteRenderer. Call Flash() — or let Health call it
///   automatically by hooking OnDamaged to it in the Inspector.
/// </summary>
[AddComponentMenu("GAME 1303/Feedback/Hit Flash")]
public class HitFlash : MonoBehaviour
{
    [Tooltip("What colour to flash. White reads as impact; red reads as damage.")]
    public Color flashColor = Color.white;

    [Tooltip("Seconds. Keep it SHORT. 0.05 is usually right; anything over 0.2 looks broken.")]
    [Range(0.01f, 0.5f)] public float flashDuration = 0.06f;

    [Tooltip("How many times to blink. 1 for a hit, 3+ for invulnerability.")]
    public int flashCount = 1;

    SpriteRenderer[] _renderers;
    Color[] _originals;
    Coroutine _running;

    void Awake()
    {
        _renderers = GetComponentsInChildren<SpriteRenderer>();
        _originals = new Color[_renderers.Length];
        for (int i = 0; i < _renderers.Length; i++) _originals[i] = _renderers[i].color;
    }

    /// <summary>Hook this to Health.OnDamaged in the Inspector.</summary>
    public void Flash()
    {
        if (_running != null) StopCoroutine(_running);
        _running = StartCoroutine(FlashRoutine());
    }

    IEnumerator FlashRoutine()
    {
        for (int n = 0; n < Mathf.Max(1, flashCount); n++)
        {
            SetColor(flashColor);
            yield return new WaitForSeconds(flashDuration);
            RestoreColors();
            if (n < flashCount - 1) yield return new WaitForSeconds(flashDuration);
        }
        _running = null;
    }

    void SetColor(Color c)
    {
        foreach (var r in _renderers) if (r != null) r.color = c;
    }

    void RestoreColors()
    {
        for (int i = 0; i < _renderers.Length; i++)
            if (_renderers[i] != null) _renderers[i].color = _originals[i];
    }
}
