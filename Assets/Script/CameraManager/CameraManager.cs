using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Simple camera switcher.
/// ActivateOrbitCam()   → raises camB priority above camA  (reward screen)
/// RestoreDefaultCam()  → drops  camB priority below camA  (gameplay)
/// </summary>
public class CM_CameraManager : MonoBehaviour
{
    [Header("Cinemachine Cameras")]
    public CinemachineCamera camA;
    public CinemachineCamera camB;

    void Awake()
    {
        // Cinemachine runs on unscaled time — immune to any timeScale changes
        CinemachineCore.UniformDeltaTimeOverride = Time.unscaledDeltaTime;
    }

    void Update()
    {
        CinemachineCore.UniformDeltaTimeOverride = Time.unscaledDeltaTime;
    }

    /// <summary>Reward screen opens → camB wins, Cinemachine blends to it.</summary>
    public void ActivateOrbitCam()
    {
        camB.Priority = camA.Priority + 10;
    }

    /// <summary>Reward screen closes → camA wins, Cinemachine blends back.</summary>
    public void RestoreDefaultCam()
    {
        camB.Priority = camA.Priority - 10;
    }

    // Keep old names in case UIManager still references them
    public void OnRewardPanelOpened() => ActivateOrbitCam();
    public void OnRewardPanelClosed() => RestoreDefaultCam();
}