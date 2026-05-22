using UnityEngine;
public enum WeaponFireStyle { Single, Continuous }
[CreateAssetMenu(fileName = "WeaponData", menuName = "Weapons/WeaponData")]
public class WeaponData : ScriptableObject
{
    [Header("Identity")]
    public string weaponName = "Turret";
    public WeaponFireStyle fireStyle = WeaponFireStyle.Single;
    [Header("Targeting")]
    public float range = 50f;
    public LayerMask targetLayer;
    [Header("Combat")]
    public float damage = 10f;
    public float fireRate = 2f;
    [Header("Cooldown")]
    [Tooltip("How long the turret fires continuously before entering cooldown. (Continuous only)")]
    public float fireTime = 3f;
    [Tooltip("How long the cooldown lasts before firing again.")]
    public float cooldownDuration = 5f;

    [Header("Energy")]
    [Tooltip("Energy consumed while this turret is placed and active.")]
    public int energyCost = 1;

    [Header("References")]
    public BulletPrefab bulletPrefab;
    public EquipmentData equipmentData;

    public string[] CompatibleSlotTags =>
        equipmentData != null ? equipmentData.compatibleSlotTags : new[] { "Weapon" };
    public float SnapRadius =>
        equipmentData != null ? equipmentData.snapRadius : 1.2f;
}