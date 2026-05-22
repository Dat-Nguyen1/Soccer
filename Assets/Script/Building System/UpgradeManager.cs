using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages all turret merge logic at runtime.
///
/// At Start(), it reads every recipe from the UpgradeDatabase and builds an
/// O(1) dictionary keyed on an order-independent (TurretData, TurretData) pair.
/// Adding new combinations only requires a new UpgradeRecipe asset in the database —
/// no code changes needed.
///
/// Merge flow (called by BuildingPlacementController.Place):
///   1. Player drops turretA onto a slot occupied by turretB.
///   2. BuildingPlacementController calls UpgradeManager.TryGetResult(dataA, dataB).
///   3. If a recipe exists, it destroys both turrets and spawns the result prefab.
///   4. If no recipe exists, placement is rejected.
///
/// TurretData identity:
///   Each placed turret's WeaponBuildingBase holds a reference to its TurretData SO.
///   This is the stable key used for recipe lookups — not the GameObject name or any string.
/// </summary>
public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    // ─────────────────────────────────────────────────────────────────────────
    #region Inspector Fields

    [Header("Database")]
    [Tooltip("ScriptableObject containing every UpgradeRecipe in the game.")]
    [SerializeField] UpgradeDatabase _database;

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Private State

    // Key is order-independent: (A,B) and (B,A) both map to the same entry.
    // Built once at Start() from the database — O(1) lookup at runtime.
    Dictionary<(TurretData, TurretData), TurretData> _lookup;

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Unity Lifecycle

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildLookup();
    }

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Public API

    /// <summary>
    /// Returns the output TurretData for combining <paramref name="a"/> and <paramref name="b"/>,
    /// or null if no recipe exists for that combination.
    ///
    /// Order-independent: TryGetResult(rifle, flame) == TryGetResult(flame, rifle).
    /// </summary>
    public TurretData TryGetResult(TurretData a, TurretData b)
    {
        if (a == null || b == null) return null;
        _lookup.TryGetValue(MakeKey(a, b), out TurretData result);
        return result;
    }

    /// <summary>
    /// Convenience method: resolves the merge, destroys both input GameObjects,
    /// and spawns the result prefab at <paramref name="spawnPos"/>.
    ///
    /// Returns the spawned GameObject, or null if no recipe matched.
    /// The caller (BuildingPlacementController) is responsible for placing the
    /// result into the correct slot after this returns.
    /// </summary>
    public GameObject TryMerge(TurretData dataA, GameObject goA,
                                TurretData dataB, GameObject goB,
                                Vector3 spawnPos, Quaternion spawnRot)
    {
        TurretData result = TryGetResult(dataA, dataB);
        if (result == null || result.prefab == null)
        {
            Debug.LogWarning($"[UpgradeManager] No recipe for " +
                             $"'{dataA?.turretName}' + '{dataB?.turretName}'.");
            return null;
        }

        // Destroy both inputs before spawning the result.
        if (goA != null) Destroy(goA);
        if (goB != null) Destroy(goB);

        return Instantiate(result.prefab, spawnPos, spawnRot);
    }

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Lookup Building

    void BuildLookup()
    {
        _lookup = new Dictionary<(TurretData, TurretData), TurretData>();

        if (_database == null)
        {
            Debug.LogError("[UpgradeManager] No UpgradeDatabase assigned.");
            return;
        }

        foreach (var recipe in _database.recipes)
        {
            if (recipe == null) { Debug.LogWarning("[UpgradeManager] Null recipe in database — skipped."); continue; }
            if (recipe.inputA == null) { Debug.LogWarning($"[UpgradeManager] Recipe '{recipe.name}' has null inputA — skipped."); continue; }
            if (recipe.inputB == null) { Debug.LogWarning($"[UpgradeManager] Recipe '{recipe.name}' has null inputB — skipped."); continue; }
            if (recipe.output == null) { Debug.LogWarning($"[UpgradeManager] Recipe '{recipe.name}' has null output — skipped."); continue; }

            var key = MakeKey(recipe.inputA, recipe.inputB);
            if (_lookup.ContainsKey(key))
            {
                Debug.LogWarning($"[UpgradeManager] Duplicate recipe for " +
                                 $"'{recipe.inputA.turretName}' + '{recipe.inputB.turretName}' — " +
                                 $"'{recipe.name}' was ignored.");
                continue;
            }

            _lookup[key] = recipe.output;
        }

        Debug.Log($"[UpgradeManager] Built lookup with {_lookup.Count} recipes.");
    }

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Helpers

    /// <summary>
    /// Produces a canonical (order-independent) key by sorting the two TurretData
    /// references by their instance ID. This guarantees (A,B) == (B,A).
    /// </summary>
    static (TurretData, TurretData) MakeKey(TurretData a, TurretData b)
    {
        return a.GetInstanceID() < b.GetInstanceID() ? (a, b) : (b, a);
    }

    #endregion
}