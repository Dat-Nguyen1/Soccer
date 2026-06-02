using UnityEngine;

[CreateAssetMenu(fileName = "New SoundDefinition", menuName = "Audio/Sound Definition")]
public class SoundDefinition : ScriptableObject
{
    [Header("Clips")]
    [Tooltip("One clip is chosen at random each play; add duplicates to weight them.")]
    public AudioClip[] clips;

    [Header("Volume & Pitch")]
    [Range(0f, 1f)] public float volume = 1f;
    [Range(0.1f, 3f)] public float pitchMin = 0.9f;
    [Range(0.1f, 3f)] public float pitchMax = 1.1f;

    [Header("Spatial")]
    public bool spatialBlend = true;   // true = 3-D, false = 2-D (UI / music)
    [Range(0f, 1f)] public float dopplerLevel = 0f;
    public float minDistance = 1f;
    public float maxDistance = 30f;

    [Header("Pool")]
    [Tooltip("Number of AudioSources pre-warmed at startup.")]
    public int poolSize = 4;
    [Tooltip("Hard cap — prevents spam from flooding the scene.")]
    public int maxSize = 12;

    /// <summary>Returns a random clip, or null when the array is empty.</summary>
    public AudioClip GetClip()
    {
        if (clips == null || clips.Length == 0) return null;
        return clips[Random.Range(0, clips.Length)];
    }
}