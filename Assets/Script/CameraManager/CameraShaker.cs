using UnityEngine;
using Unity.Cinemachine;

/// <summary>
/// Wraps CinemachineImpulseSource for easy one-call screen shake.
/// Attach to any GameObject (e.g. the Player).
/// </summary>
[RequireComponent(typeof(CinemachineImpulseSource))]
public class CameraShaker : MonoBehaviour
{
    public static CameraShaker Instance { get; private set; }

    CinemachineImpulseSource _impulseSource;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        _impulseSource = GetComponent<CinemachineImpulseSource>();
    }

    /// <param name="force">Shake strength — 1f is a solid hit, 0.3f is a light nudge.</param>
    public void Shake(float force = 1f)
    {
        Vector3 direction = Random.insideUnitSphere;
        direction.z = 0f; // remove z-axis push (irrelevant for camera shake)
        _impulseSource.GenerateImpulse(direction * force);
    }
}