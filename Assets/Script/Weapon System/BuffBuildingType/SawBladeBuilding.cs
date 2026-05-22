// SawBladeBuilding.cs  — unchanged, shown for completeness
using UnityEngine;

/// <summary>
/// Spinning saw blade: rotates while placed and grants knockback resistance.
/// </summary>
public class SawBladeBuilding : BuffEquipmentBase
{
    [Header("Saw Blade Animation")]
    [SerializeField] Transform bladeRoot;
    [SerializeField] float bladeSpeedDeg = 360f;

    protected override PartAnimationConfig[] GetAnimationConfigs()
    {
        if (bladeRoot == null) return null;
        return new[]
        {
            new PartAnimationConfig
            {
                part          = bladeRoot,
                animationType = PartAnimationConfig.AnimationType.ContinuousRotation,
                rotationSpeed = new Vector3(0f, 0f, bladeSpeedDeg)
            }
        };
    }
}