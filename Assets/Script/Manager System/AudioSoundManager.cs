using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Data-driven, pooled audio manager.
/// API mirrors EffectManager — use SoundDefinition assets to drive all audio.
///
/// Usage:
///   AudioSoundManager.Play(mySoundDef, transform.position);
///   AudioSoundManager.PlayAttached(mySoundDef, transform);
///   AudioSoundManager.Play2D(mySoundDef);          // UI / music
/// </summary>
public class AudioSoundManager : MonoBehaviour
{
    public static AudioSoundManager Instance { get; private set; }

    // ── Internal pool state ──────────────────────────────────────────────────
    readonly Dictionary<SoundDefinition, Queue<AudioSource>> _pools = new();
    readonly Dictionary<SoundDefinition, int> _active = new();

    // ── Lifecycle ────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ── Public static API ────────────────────────────────────────────────────

    /// <summary>Play a one-shot 3-D (or 2-D) sound at a world position.</summary>
    public static void Play(
        SoundDefinition def,
        Vector3 position,
        float volumeMult = 1f,
        float pitchMult = 1f)
    {
        Instance?.Spawn(def, position, null, volumeMult, pitchMult);
    }

    /// <summary>Play a non-spatial (2-D) sound — handy for UI / music stings.</summary>
    public static void Play2D(
        SoundDefinition def,
        float volumeMult = 1f,
        float pitchMult = 1f)
    {
        if (Instance == null) return;
        var src = Instance.GetFromPool(def);
        if (src == null) return;

        src.transform.SetParent(Instance.transform, false);
        src.spatialBlend = 0f;   // force 2-D regardless of def
        Instance.LaunchSource(def, src, volumeMult, pitchMult);
    }

    /// <summary>Play a sound parented to a Transform (follows moving objects).</summary>
    public static void PlayAttached(
        SoundDefinition def,
        Transform parent,
        Vector3 localOffset = default,
        float volumeMult = 1f,
        float pitchMult = 1f)
    {
        if (Instance == null) return;
        var src = Instance.GetFromPool(def);
        if (src == null) return;

        src.transform.SetParent(parent, false);
        src.transform.localPosition = localOffset;
        Instance.LaunchSource(def, src, volumeMult, pitchMult);
    }

    // ── Internal helpers ─────────────────────────────────────────────────────

    void Spawn(SoundDefinition def, Vector3 pos, Transform parent, float volMult, float pitchMult)
    {
        if (def == null) return;
        var src = GetFromPool(def);
        if (src == null) return;

        src.transform.SetParent(parent ?? transform, true);
        src.transform.position = pos;
        src.spatialBlend = def.spatialBlend ? 1f : 0f;

        LaunchSource(def, src, volMult, pitchMult);
    }

    void LaunchSource(SoundDefinition def, AudioSource src, float volMult, float pitchMult)
    {
        var clip = def.GetClip();
        if (clip == null)
        {
            ReturnSourceToPool(def, src);
            return;
        }

        src.clip = clip;
        src.volume = def.volume * volMult;
        src.pitch = Random.Range(def.pitchMin, def.pitchMax) * pitchMult;
        src.dopplerLevel = def.dopplerLevel;
        src.minDistance = def.minDistance;
        src.maxDistance = def.maxDistance;
        src.loop = false;
        src.gameObject.SetActive(true);
        src.Play();

        _active[def]++;

        // Return to pool once the clip finishes (+0.1 s safety buffer).
        // Use clip.length / |pitch| so pitch-shifted sounds still return on time.
        float playLength = clip.length / Mathf.Max(0.01f, Mathf.Abs(src.pitch));
        StartCoroutine(ReturnToPool(def, src, playLength + 0.1f));
    }

    AudioSource GetFromPool(SoundDefinition def)
    {
        if (def == null) return null;

        if (!_pools.ContainsKey(def))
        {
            _pools[def] = new Queue<AudioSource>();
            _active[def] = 0;
            for (int i = 0; i < def.poolSize; i++)
                _pools[def].Enqueue(CreateSource(def));
        }

        if (_pools[def].Count > 0)
            return _pools[def].Dequeue();

        if (_active[def] < def.maxSize)
            return CreateSource(def);

        Debug.LogWarning($"[AudioSoundManager] Pool cap reached for '{def.name}'. Skipped.");
        return null;
    }

    IEnumerator ReturnToPool(SoundDefinition def, AudioSource src, float delay)
    {
        yield return new WaitForSeconds(delay);

        // Mirror EffectManager FIX 2: always decrement, even if src was destroyed.
        _active[def] = Mathf.Max(0, _active[def] - 1);

        if (src == null) yield break;

        src.Stop();
        src.clip = null;
        src.gameObject.SetActive(false);
        src.transform.SetParent(transform, false);
        _pools[def].Enqueue(src);
    }

    void ReturnSourceToPool(SoundDefinition def, AudioSource src)
    {
        if (src == null) return;
        src.Stop();
        src.clip = null;
        src.gameObject.SetActive(false);
        src.transform.SetParent(transform, false);
        _pools[def].Enqueue(src);
    }

    AudioSource CreateSource(SoundDefinition def)
    {
        var go = new GameObject($"[Pool] {def.name}")
        {
            transform = { parent = transform }
        };
        go.SetActive(false);

        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = def.spatialBlend ? 1f : 0f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = def.minDistance;
        src.maxDistance = def.maxDistance;
        src.dopplerLevel = def.dopplerLevel;
        return src;
    }
}