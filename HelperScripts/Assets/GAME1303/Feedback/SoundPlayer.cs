using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// GAME 1303 — one place for all your audio. (Ex 4)
///
/// WHAT IT DOES
///   Holds a named list of clips. Anything, anywhere, calls SoundPlayer.Play("jump")
///   and the right sound comes out. No AudioSource wiring on every object.
///
/// SETUP
///   Put ONE of these in your scene on an empty GameObject named "Audio".
///   Fill the Sounds list: name them "jump", "shoot", "hit", "win", "lose".
///   The helper scripts already call those names, so matching them means the whole
///   library starts making noise for free.
///
/// THE VALUE THAT MATTERS
///   pitchVariance. Repeated identical sounds fatigue the ear within about five
///   plays. A variance of 0.1 makes a footstep loop bearable for an hour.
///
/// REMINDER
///   Audio is 2 points of the Week 15 build rubric and the most-skipped points in
///   the course. Music plus three effects. That is the whole requirement.
/// </summary>
[AddComponentMenu("GAME 1303/Feedback/Sound Player")]
public class SoundPlayer : MonoBehaviour
{
    [System.Serializable]
    public class Sound
    {
        [Tooltip("What you type in SoundPlayer.Play(\"...\"). Lower case, no spaces.")]
        public string name = "jump";
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.8f;
        [Tooltip("Random pitch wobble per play. 0.1 is plenty. Stops repetition fatigue.")]
        [Range(0f, 0.5f)] public float pitchVariance = 0.08f;
        [Tooltip("Most simultaneous copies of this one sound. Stops a machine gun becoming a wall of noise.")]
        public int maxConcurrent = 4;
    }

    public static SoundPlayer Instance { get; private set; }

    [Header("Sound effects")]
    public List<Sound> sounds = new List<Sound>();

    [Header("Music")]
    public AudioClip musicTrack;
    [Range(0f, 1f)] public float musicVolume = 0.5f;
    public float musicFadeSeconds = 1.5f;

    [Header("Global")]
    [Range(0f, 1f)] public float masterVolume = 1f;

    readonly Dictionary<string, Sound> _lookup = new Dictionary<string, Sound>();
    readonly Dictionary<string, int> _playing = new Dictionary<string, int>();
    AudioSource _musicSource;

    void Awake()
    {
        Instance = this;

        foreach (var s in sounds)
        {
            if (string.IsNullOrEmpty(s.name)) continue;
            _lookup[s.name.ToLower()] = s;
            _playing[s.name.ToLower()] = 0;
        }

        _musicSource = gameObject.AddComponent<AudioSource>();
        _musicSource.loop = true;
        _musicSource.playOnAwake = false;
        _musicSource.volume = 0f;

        if (musicTrack != null) PlayMusic(musicTrack);
    }

    /// <summary>Play a named sound from anywhere. Silently does nothing if the name is unknown.</summary>
    public static void Play(string soundName)
    {
        if (Instance == null) return;          // no SoundPlayer in scene yet — that is fine
        Instance.PlayLocal(soundName);
    }

    public void PlayLocal(string soundName)
    {
        if (string.IsNullOrEmpty(soundName)) return;
        string key = soundName.ToLower();

        if (!_lookup.TryGetValue(key, out Sound s) || s.clip == null) return;
        if (_playing[key] >= s.maxConcurrent) return;

        // One throwaway AudioSource per shot, cleaned up when the clip ends.
        var go = new GameObject($"sfx_{key}");
        go.transform.SetParent(transform);
        var src = go.AddComponent<AudioSource>();
        src.clip = s.clip;
        src.volume = s.volume * masterVolume;
        src.pitch = 1f + Random.Range(-s.pitchVariance, s.pitchVariance);
        src.Play();

        _playing[key]++;
        StartCoroutine(CleanUp(go, key, s.clip.length / Mathf.Max(src.pitch, 0.01f)));
    }

    System.Collections.IEnumerator CleanUp(GameObject go, string key, float after)
    {
        yield return new WaitForSeconds(after);
        _playing[key] = Mathf.Max(0, _playing[key] - 1);
        Destroy(go);
    }

    public void PlayMusic(AudioClip track)
    {
        if (track == null) return;
        StopAllCoroutines();
        StartCoroutine(FadeToTrack(track));
    }

    public void StopMusic() { StartCoroutine(FadeToTrack(null)); }

    System.Collections.IEnumerator FadeToTrack(AudioClip track)
    {
        float startVolume = _musicSource.volume;
        float t = 0f;

        while (t < musicFadeSeconds && _musicSource.isPlaying)
        {
            t += Time.unscaledDeltaTime;
            _musicSource.volume = Mathf.Lerp(startVolume, 0f, t / musicFadeSeconds);
            yield return null;
        }

        if (track == null) { _musicSource.Stop(); yield break; }

        _musicSource.clip = track;
        _musicSource.Play();

        t = 0f;
        float target = musicVolume * masterVolume;
        while (t < musicFadeSeconds)
        {
            t += Time.unscaledDeltaTime;
            _musicSource.volume = Mathf.Lerp(0f, target, t / musicFadeSeconds);
            yield return null;
        }
        _musicSource.volume = target;
    }
}
