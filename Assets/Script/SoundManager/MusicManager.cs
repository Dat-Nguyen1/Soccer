using System.Collections;
using UnityEngine;

/// <summary>
/// Data-driven music manager.
/// Uses a dual AudioSource A/B pattern for seamless crossfading.
/// Designed to pair with AudioSoundManager.
///
/// Usage:
///   MusicManager.Play(myMusicDef);                        // crossfade to new track
///   MusicManager.Play(myMusicDef, fadeOverride: 0.5f);   // custom crossfade time
///   MusicManager.Stop();                                  // fade out current track
///   MusicManager.Pause();
///   MusicManager.Resume();
///   MusicManager.SetVolume(0.8f);                        // master music volume
/// </summary>
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    // ── Inspector ────────────────────────────────────────────────────────────

    [Header("Startup")]
    [Tooltip("Optional: music to play immediately on scene load.")]
    [SerializeField] MusicDefinition startMusic;

    [Header("Master Volume")]
    [Range(0f, 1f)]
    [SerializeField] float masterVolume = 1f;

    // ── Internal A/B sources ─────────────────────────────────────────────────

    AudioSource _sourceA;
    AudioSource _sourceB;
    AudioSource _active;    // whichever source is currently the "foreground"
    AudioSource _inactive;  // the one fading out / idle

    // ── State ────────────────────────────────────────────────────────────────

    MusicDefinition _currentDef;
    Coroutine _crossfadeRoutine;
    Coroutine _playlistRoutine;
    bool _paused;
    float _pauseTime;

    // ── Lifecycle ────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _sourceA = CreateSource("Music_A");
        _sourceB = CreateSource("Music_B");
        _active = _sourceA;
        _inactive = _sourceB;
    }

    void Start()
    {
        if (startMusic != null)
            Play(startMusic);
    }

    // ── Public static API ─────────────────────────────────────────────────────

    /// <summary>
    /// Crossfade to a new MusicDefinition.
    /// If the same definition is already playing, this is a no-op.
    /// Pass fadeOverride >= 0 to override the definition's fadeOut/fadeIn times.
    /// </summary>
    public static void Play(MusicDefinition def, float fadeOverride = -1f)
        => Instance?.PlayInternal(def, fadeOverride);

    /// <summary>Fade out and stop all music.</summary>
    public static void Stop(float fadeOverride = -1f)
        => Instance?.StopInternal(fadeOverride);

    /// <summary>Pause the active source (remembers playback position).</summary>
    public static void Pause()
        => Instance?.PauseInternal();

    /// <summary>Resume from a paused state.</summary>
    public static void Resume()
        => Instance?.ResumeInternal();

    /// <summary>
    /// Set master music volume (0–1).
    /// Affects the currently playing source immediately.
    /// </summary>
    public static void SetVolume(float volume)
    {
        if (Instance == null) return;
        Instance.masterVolume = Mathf.Clamp01(volume);
        if (Instance._currentDef != null)
            Instance._active.volume = Instance._currentDef.volume * Instance.masterVolume;
    }

    /// <summary>Is music currently playing?</summary>
    public static bool IsPlaying => Instance != null && Instance._active.isPlaying;

    /// <summary>The MusicDefinition currently in the foreground (can be null).</summary>
    public static MusicDefinition CurrentTrack => Instance?._currentDef;

    // ── Internal ──────────────────────────────────────────────────────────────

    void PlayInternal(MusicDefinition def, float fadeOverride)
    {
        if (def == null) return;

        // Same track already playing — skip.
        if (def == _currentDef && _active.isPlaying && !_paused) return;

        _paused = false;

        // Stop any in-progress crossfade / playlist coroutine.
        if (_crossfadeRoutine != null) StopCoroutine(_crossfadeRoutine);
        if (_playlistRoutine != null) StopCoroutine(_playlistRoutine);

        _crossfadeRoutine = StartCoroutine(CrossfadeTo(def, fadeOverride));
    }

    void StopInternal(float fadeOverride)
    {
        if (_crossfadeRoutine != null) StopCoroutine(_crossfadeRoutine);
        if (_playlistRoutine != null) StopCoroutine(_playlistRoutine);

        float duration = fadeOverride >= 0f
            ? fadeOverride
            : (_currentDef != null ? _currentDef.fadeOutDuration : 1f);

        _crossfadeRoutine = StartCoroutine(FadeOut(_active, duration));
        _currentDef = null;
    }

    void PauseInternal()
    {
        if (_paused || !_active.isPlaying) return;
        _paused = true;
        _pauseTime = _active.time;
        _active.Pause();
    }

    void ResumeInternal()
    {
        if (!_paused) return;
        _paused = false;
        _active.time = _pauseTime;
        _active.UnPause();
    }

    // ── Coroutines ────────────────────────────────────────────────────────────

    IEnumerator CrossfadeTo(MusicDefinition def, float fadeOverride)
    {
        _currentDef = def;

        float fadeOut = fadeOverride >= 0f ? fadeOverride : def.fadeOutDuration;
        float fadeIn = fadeOverride >= 0f ? fadeOverride : def.fadeInDuration;

        // ── Swap A/B roles ────────────────────────────────────────────────────
        (_active, _inactive) = (_inactive, _active);

        // ── Configure the new foreground source ───────────────────────────────
        AudioClip firstClip = def.introClip != null ? def.introClip : def.GetNextClip();
        if (firstClip == null)
        {
            Debug.LogWarning($"[MusicManager] No clip found in '{def.name}'.");
            (_active, _inactive) = (_inactive, _active); // swap back
            yield break;
        }

        ConfigureSource(_active, def, firstClip);
        _active.volume = 0f;
        _active.Play();

        // ── Run parallel fade-out (old) and fade-in (new) ─────────────────────
        float elapsed = 0f;
        float oldStartVolume = _inactive.volume;
        float targetVolume = def.volume * masterVolume;

        while (elapsed < Mathf.Max(fadeOut, fadeIn))
        {
            elapsed += Time.unscaledDeltaTime;

            if (fadeOut > 0f)
                _inactive.volume = Mathf.Lerp(oldStartVolume, 0f, elapsed / fadeOut);

            if (fadeIn > 0f)
                _active.volume = Mathf.Lerp(0f, targetVolume, elapsed / fadeIn);
            else
                _active.volume = targetVolume;

            yield return null;
        }

        // Snap and silence the old source.
        _active.volume = targetVolume;
        _inactive.volume = 0f;
        _inactive.Stop();
        _inactive.clip = null;

        // ── Intro → loop handoff ──────────────────────────────────────────────
        if (def.introClip != null)
        {
            yield return new WaitForSecondsRealtime(
                def.introClip.length / Mathf.Max(0.01f, Mathf.Abs(def.pitch)));

            var loopClip = def.GetNextClip();
            if (loopClip != null)
            {
                _active.clip = loopClip;
                _active.loop = def.loop;
                _active.Play();
            }
        }

        // ── Playlist: queue next clip when current finishes ───────────────────
        if (def.clips != null && def.clips.Length > 1 && !def.loop)
            _playlistRoutine = StartCoroutine(AdvancePlaylist(def));
    }

    IEnumerator AdvancePlaylist(MusicDefinition def)
    {
        while (_currentDef == def)
        {
            if (_active.clip == null) yield break;

            float remaining = _active.clip.length / Mathf.Max(0.01f, Mathf.Abs(_active.pitch))
                              - _active.time;

            yield return new WaitForSecondsRealtime(Mathf.Max(0f, remaining));

            if (_currentDef != def) yield break; // track changed while we waited

            var nextClip = def.GetNextClip();
            if (nextClip == null) yield break;

            _active.clip = nextClip;
            _active.loop = def.loop;
            _active.Play();
        }
    }

    IEnumerator FadeOut(AudioSource src, float duration)
    {
        float start = src.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            src.volume = Mathf.Lerp(start, 0f, elapsed / duration);
            yield return null;
        }

        src.volume = 0f;
        src.Stop();
        src.clip = null;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    void ConfigureSource(AudioSource src, MusicDefinition def, AudioClip clip)
    {
        src.clip = clip;
        src.loop = def.loop && def.introClip == null; // intro handles loop itself
        src.pitch = def.pitch;
        src.spatialBlend = 0f; // music is always 2-D
        src.playOnAwake = false;

        if (def.mixerGroup != null)
            src.outputAudioMixerGroup = def.mixerGroup;
    }

    AudioSource CreateSource(string label)
    {
        var go = new GameObject(label) { transform = { parent = transform } };
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.loop = true;
        return src;
    }
}