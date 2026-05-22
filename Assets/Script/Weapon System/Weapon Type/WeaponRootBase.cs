// WeaponRootBase.cs
using UnityEngine;

/// <summary>
/// Sits on the weapon ROOT alongside UpgradeableTurret + Collider.
/// Handles placement identity — snapping into slots, pickup, IsPlaced.
/// The actual shooting logic lives on child WeaponBuildingBase components.
/// </summary>
public class WeaponRootBase : EquipmentBase
{
    protected override void OnTick(float dt)
    {
        // Ticking is handled per-level by WeaponBuildingBase children
        // Nothing needed here
    }
}