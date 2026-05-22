using UnityEngine;

[CreateAssetMenu(fileName = "WeaponUpgradeData", menuName = "Tower Defense/Weapon Upgrade Data")]
public class WeaponUpgradeData : ScriptableObject
{
    // ── Ammo type enum ────────────────────────────────────────────────────────
    /// <summary>
    /// Override which bullet prefab this level uses.
    /// "Inherit" means keep whatever is already set on WeaponData.
    /// </summary>
    public enum AmmoType
    {
        Inherit,        // No change — use weaponData.bulletPrefab
        Standard,
        ArmorPiercing,
        Explosive,
        Incendiary,
        Plasma,
        Custom          // uses customBulletPrefab below
    }

    // ── Per-level config ──────────────────────────────────────────────────────
    [System.Serializable]
    public class LevelData
    {
        [Header("─ Display ─────────────────────────────────────────────")]
        [Tooltip("Short label shown in upgrade UI, e.g. 'Burst Fire' or 'Incendiary Rounds'.")]
        public string upgradeLabel = "Upgrade";
        [Tooltip("Longer description shown in tooltip / upgrade panel.")]
        [TextArea(2, 4)]
        public string upgradeDescription = "";

        [Header("─ Base Multipliers ─────────────────────────────────────")]
        [Tooltip("Multiplier applied to WeaponData.damage at this level.")]
        public float damageMultiplier = 1f;
        [Tooltip("Multiplier applied to WeaponData.fireRate at this level.")]
        public float fireRateMultiplier = 1f;
        [Tooltip("Multiplier applied to WeaponData.range at this level. 0 = no change.")]
        public float rangeMultiplier = 1f;

        [Header("─ Burst Behaviour ──────────────────────────────────────")]
        [Tooltip("How many shots per trigger pull. 1 = single shot (default). " +
                 "Overrides WeaponData.burstBeforeCooldown when > 0.")]
        [Min(0)]
        public int burstCount = 0;                  // 0 means 'use WeaponData value'

        [Tooltip("Delay (seconds) between individual shots inside a burst.")]
        [Min(0f)]
        public float burstIntervalSeconds = 0.12f;

        [Tooltip("If true the turret fires all burst shots even if the target dies mid-burst.")]
        public bool completeBurstOnTargetLoss = false;

        [Header("─ Ammo / Projectile ─────────────────────────────────────")]
        [Tooltip("Switch ammunition type at this level.")]
        public AmmoType ammoType = AmmoType.Inherit;

        [Tooltip("Used only when ammoType == Custom.")]
        public BulletPrefab customBulletPrefab;

        [Header("─ Special Behaviours ──────────────────────────────────────")]
        [Tooltip("Rocket / grenade explosion radius override. 0 = use WeaponData value.")]
        [Min(0f)]
        public float explosionRadiusOverride = 0f;

        [Tooltip("Apply a slow debuff to hit enemies (0 = disabled, 0–1 speed multiplier).")]
        [Range(0f, 1f)]
        public float slowMultiplier = 0f;

        [Tooltip("Burn damage applied per second for this many seconds (0 = no burn).")]
        [Min(0f)]
        public float burnDamagePerSecond = 0f;
        [Min(0f)]
        public float burnDuration = 0f;

        [Tooltip("If true, the projectile pierces through enemies instead of stopping.")]
        public bool piercing = false;

        [Tooltip("Number of targets the projectile can chain to (0 = no chain).")]
        [Min(0)]
        public int chainTargets = 0;

        [Tooltip("Extra projectiles spawned per shot (spread pattern). 0 = single shot.")]
        [Min(0)]
        public int extraProjectiles = 0;

        [Tooltip("Spread angle (degrees) between extra projectiles.")]
        [Min(0f)]
        public float spreadAngle = 10f;
    }

    // ── Asset data ────────────────────────────────────────────────────────────
    [Tooltip("Index 0 = level 1, index 1 = level 2, etc.")]
    public LevelData[] levels;

    public int MaxLevel => levels != null ? levels.Length : 1;

    public LevelData GetLevel(int level)
    {
        if (levels == null || levels.Length == 0) return null;
        int idx = Mathf.Clamp(level - 1, 0, levels.Length - 1);
        return levels[idx];
    }
}