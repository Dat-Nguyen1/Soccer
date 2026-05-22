using UnityEngine;

/// <summary>
/// ScriptableObject asset that describes a single music track or playlist.
/// Create via: Assets → Create → Audio → Music Definition
///
/// Mirrors SoundDefinition's data-driven approach for the MusicManager.
/// </summary>
[CreateAssetMenu(menuName = "Audio/Music Definition", fileName = "MusicDef_")]
public class MusicDefinition : ScriptableObject
{
    [Header("Clips")]
    [Tooltip("One clip = single track. Multiple clips = shuffled/sequential playlist.")]
    public AudioClip[] clips;

    [Tooltip("How to advance through multiple clips.")]
    public PlaybackOrder order = PlaybackOrder.Sequential;

    [Header("Volume & Pitch")]
    [Range(0f, 1f)]
    public float volume = 1f;

    [Range(-3f, 3f)]
    public float pitch = 1f;

    [Header("Looping")]
    [Tooltip("Loop the current clip. For playlists this advances to the next clip instead.")]
    public bool loop = true;

    [Header("Fading")]
    [Tooltip("Seconds to fade in when this track starts.")]
    [Min(0f)] public float fadeInDuration = 1f;

    [Tooltip("Seconds to fade out when this track is stopped or replaced.")]
    [Min(0f)] public float fadeOutDuration = 1f;

    [Header("Intro / Loop Split (optional)")]
    [Tooltip("If set, played once before looping to loopClip. Leave null to ignore.")]
    public AudioClip introClip;

    [Header("Mixer")]
    [Tooltip("Optional AudioMixerGroup. Assign your 'Music' mixer group here.")]
    public UnityEngine.Audio.AudioMixerGroup mixerGroup;

    // ── Internal playlist state (not serialised) ─────────────────────────────

    int _lastIndex = -1;

    /// <summary>Returns the next clip according to playback order.</summary>
    public AudioClip GetNextClip()
    {
        if (clips == null || clips.Length == 0) return null;
        if (clips.Length == 1) return clips[0];

        switch (order)
        {
            case PlaybackOrder.Sequential:
                _lastIndex = (_lastIndex + 1) % clips.Length;
                return clips[_lastIndex];

            case PlaybackOrder.Random:
                int next;
                do { next = Random.Range(0, clips.Length); }
                while (next == _lastIndex && clips.Length > 1);
                _lastIndex = next;
                return clips[_lastIndex];

            case PlaybackOrder.RandomNoRepeat:
                next = Random.Range(0, clips.Length - 1);
                if (next >= _lastIndex) next++;
                _lastIndex = next;
                return clips[_lastIndex];

            default:
                return clips[0];
        }
    }

    public enum PlaybackOrder
    {
        Sequential,
        Random,
        RandomNoRepeat,
    }
}