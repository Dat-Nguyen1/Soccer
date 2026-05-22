using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Tracks every placed <see cref="EquipmentBase"/> and ticks all
/// <see cref="WeaponBuildingBase"/> components each frame.
///
/// WeaponManager has been removed. This class is the single owner of the
/// weapon update loop, which eliminates one singleton and one empty
/// scene GameObject.
///
/// Bullets are spawned through <see cref="PoolSystem"/> directly — the
/// old per-weapon BulletPool wrapper is gone.
/// </summary>
public class PlayerBuildingManager : MonoBehaviour
{
    public static PlayerBuildingManager Instance { get; private set; }

    // ── Private state ─────────────────────────────────────────────────────────

    readonly HashSet<EquipmentBase> _placed = new();

    // Separate list for weapons so the tick loop never has to call
    // GetComponent every frame. Kept in sync with _placed.
    readonly List<WeaponBuildingBase> _weapons = new();

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Update()
    {
        // Skip weapon ticks during the build/pause phase, matching the
        // behaviour that was previously gated inside WeaponManager.Update().
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        float dt = Time.deltaTime;

        // Iterate backwards so destroyed entries can be pruned mid-loop.
        for (int i = _weapons.Count - 1; i >= 0; i--)
        {
            if (_weapons[i] == null) { _weapons.RemoveAt(i); continue; }
            _weapons[i].Tick(dt);
        }
    }

    // ── Registration ──────────────────────────────────────────────────────────

    /// <summary>
    /// Called by <see cref="EquipmentBase.Start"/> (or wherever a building
    /// is confirmed as placed). Safe to call multiple times.
    /// </summary>
    public void Register(EquipmentBase eq)
    {
        if (eq == null || !_placed.Add(eq)) return;

        // If this equipment is (or contains) a weapon, track it for ticking.
        var weapon = eq.GetComponent<WeaponBuildingBase>();
        if (weapon != null && !_weapons.Contains(weapon))
            _weapons.Add(weapon);
    }

    /// <summary>
    /// Called by <see cref="EquipmentBase.OnDestroy"/>. Safe to call if
    /// the equipment was never registered.
    /// </summary>
    public void Unregister(EquipmentBase eq)
    {
        if (eq == null) return;
        _placed.Remove(eq);

        var weapon = eq.GetComponent<WeaponBuildingBase>();
        if (weapon != null) _weapons.Remove(weapon);
    }

    // ── Queries ───────────────────────────────────────────────────────────────

    public IReadOnlyCollection<EquipmentBase> All => _placed;

    public int TotalEnergyUsed()
    {
        int total = 0;
        foreach (var eq in _placed)
        {
            var weapon = eq.GetComponent<WeaponBuildingBase>();
            if (weapon?.weaponData != null)
                total += weapon.weaponData.energyCost;
        }
        return total;
    }

    public IEnumerable<T> GetAllOfType<T>() where T : EquipmentBase => _placed.OfType<T>();
    public int CountOfType<T>() where T : EquipmentBase => _placed.OfType<T>().Count();

    // ── Global weapon controls (previously on WeaponManager) ──────────────────

    /// <summary>Freezes or unfreezes every active bullet across all pools.</summary>
    public void SetAllBulletsPaused(bool paused)
    {
        // PoolSystem doesn't have a "freeze all" concept because it's generic.
        // Weapons should check a shared pause flag in their Tick() instead,
        // or you can keep a dedicated bullet-pause flag here that BulletBehaviour reads.
        // The simplest migration: forward to WeaponBuildingBase.SetPaused if you add it.
        foreach (var w in _weapons)
            w?.SetPaused(paused); // add SetPaused(bool) to WeaponBuildingBase if needed
    }

    /// <summary>Multiplies damage on every registered weapon by <paramref name="multiplier"/>.</summary>
    public void ApplyDamageMultiplier(float multiplier)
    {
        foreach (var w in _weapons)
            if (w && w.weaponData) w.weaponData.damage *= multiplier;
    }

    /// <summary>Multiplies fire rate on every registered weapon by <paramref name="multiplier"/>.</summary>
    public void ApplyFireRateMultiplier(float multiplier)
    {
        foreach (var w in _weapons)
            if (w && w.weaponData) w.weaponData.fireRate *= multiplier;
    }
}