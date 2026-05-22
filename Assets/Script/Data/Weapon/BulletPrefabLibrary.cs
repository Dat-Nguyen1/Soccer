using System;
using UnityEngine;

/// <summary>
/// A project-wide lookup table from <see cref="WeaponUpgradeData.AmmoType"/> to the
/// matching <see cref="BulletPrefab"/> asset.
///
/// Create one instance via:
///   Assets → Create → Tower Defense → Bullet Prefab Library
///
/// Assign it to <see cref="WeaponManager"/> so every turret can resolve ammo overrides
/// without hard-referencing specific prefabs in every WeaponUpgradeData asset.
/// </summary>
[CreateAssetMenu(fileName = "BulletPrefabLibrary",
                 menuName = "Tower Defense/Bullet Prefab Library")]
public class BulletPrefabLibrary : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public WeaponUpgradeData.AmmoType ammoType;
        public BulletPrefab bulletPrefab;
    }

    public Entry[] entries;

    /// <summary>Returns the BulletPrefab for the given ammo type, or null if not mapped.</summary>
    public BulletPrefab Get(WeaponUpgradeData.AmmoType type)
    {
        if (entries == null) return null;
        foreach (var e in entries)
            if (e.ammoType == type) return e.bulletPrefab;
        return null;
    }
}