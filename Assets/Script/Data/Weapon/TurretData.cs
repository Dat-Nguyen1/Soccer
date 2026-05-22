using UnityEngine;

/// <summary>
/// Identifies a single turret type (e.g. "Lv1 Rifle", "Lv2 Incendiary Rifle").
///
/// Acts as a stable identity key used by the upgrade recipe system.
/// The prefab field links to the actual GameObject that gets spawned when
/// this turret is produced by a combination or placed from the shop.
///
/// Create via: Assets → Create → Tower Defense → Turret Data
/// </summary>
[CreateAssetMenu(fileName = "TurretData", menuName = "Tower Defense/Turret Data")]
public class TurretData : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Human-readable name shown in UI (e.g. 'Lv2 Incendiary Rifle').")]
    public string turretName = "Turret";

    [Tooltip("The prefab spawned when this turret type is placed or produced by a recipe. " +
             "Must have a WeaponBuildingBase component on it.")]
    public GameObject prefab;

    [Tooltip("Icon shown in the shop, upgrade UI, and merge preview.")]
    public Sprite icon;

    [Header("Info")]
    [Tooltip("Optional description shown in tooltips or the upgrade panel.")]
    [TextArea(2, 3)]
    public string description = "";
}