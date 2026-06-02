using UnityEngine;
using Unity.Cinemachine;

public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance { get; private set; }

    [Header("Cinemachine")]
    [SerializeField] private CinemachineImpulseSource impulseSource;

    [Header("Shake Settings")]
    [SerializeField] private float freezeShakeForce = 1f;
    [SerializeField] private float resumeShakeForce = 0.5f;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnEnable()
    {
        TimeStopController.OnFreezeToggled += HandleFreezeToggled;
    }

    private void OnDisable()
    {
        TimeStopController.OnFreezeToggled -= HandleFreezeToggled;
    }

    private void HandleFreezeToggled(bool isFrozen)
    {
        if (isFrozen)
            TriggerShake(freezeShakeForce);
        else
            TriggerShake(resumeShakeForce);
    }

    public void TriggerShake(float force)
    {
        if (impulseSource != null)
            impulseSource.GenerateImpulse(force);
        else
            Debug.LogWarning("[CameraShake] No CinemachineImpulseSource assigned!");
    }
}