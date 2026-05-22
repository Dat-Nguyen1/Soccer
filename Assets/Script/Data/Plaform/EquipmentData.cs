using UnityEngine;

/// <summary>
/// ScriptableObject config shared by all equipment.
/// Weapon-specific fields (range, fireRate, etc.) live in <see cref="WeaponData"/>.
/// Create via: Assets → Create → Equipment → EquipmentData
/// </summary>
[CreateAssetMenu(menuName = "Equipment/EquipmentData", fileName = "New EquipmentData")]
public class EquipmentData : ScriptableObject
{
    [Header("Identity")]
    public string displayName = "Equipment";
    public EquipmentCategory category = EquipmentCategory.Utility;
    public Sprite icon;

    [Header("Placement")]
    [Tooltip("Which slot tags this equipment is allowed to snap into.")]
    public string[] compatibleSlotTags = { "Any" };

    [Tooltip("Snap-detection radius used by BuildingPlacementController.")]
    public float snapRadius = 1.2f;
}