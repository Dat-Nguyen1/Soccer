// EffectDefinition.cs — the asset IS the key
using UnityEngine;

[CreateAssetMenu(fileName = "EffectDef", menuName = "Effects/Effect Definition")]
public class EffectDefinition : ScriptableObject
{
    [Header("Prefab")]
    public ParticleSystem prefab;

    [Header("Pool")]
    [Min(1)] public int poolSize = 8;
    [Min(1)] public int maxSize = 32;

    [Header("Transform")]
    public bool alignToNormal = false;
    public Vector3 rotationOffset = Vector3.zero;

    [Header("Scaling")]
    [Range(0.1f, 10f)] public float baseScale = 1f;

    [Header("Audio")]
    public AudioClip sound;
    [Range(0f, 1f)] public float volume = 0.8f;
}