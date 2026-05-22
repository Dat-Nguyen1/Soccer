// GeneratorBuilding.cs  — unchanged, shown for completeness
using UnityEngine;

/// <summary>
/// Wind-turbine generator: blades spin while placed and grant an energy buff.
/// </summary>
public class GeneratorBuilding : BuffEquipmentBase
{
    [Header("Generator Animation")]
    [SerializeField] Transform fanRoot;
    [SerializeField] float fanSpeedDeg = 240f;

    protected override PartAnimationConfig[] GetAnimationConfigs()
    {
        if (fanRoot == null) return null;
        return new[]
        {
            new PartAnimationConfig
            {
                part          = fanRoot,
                animationType = PartAnimationConfig.AnimationType.ContinuousRotation,
                rotationSpeed = new Vector3(0f, 0f, fanSpeedDeg)
            }
        };
    }
}