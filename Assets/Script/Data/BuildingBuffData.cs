using UnityEngine;

/// <summary>
/// Data asset defining the passive stat bonuses a buff building grants.
/// Set unused stats to 0. Create via right-click → Create → BuildingBuffData.
/// </summary>
[CreateAssetMenu(fileName = "NewBuildingBuff", menuName = "Buildings/Buff Data")]
public class BuildingBuffData : ScriptableObject
{
    [Header("Stat Bonuses (set unused to 0)")]
    public int energy = 0;
    public float maxHealth = 0f;
    public float moveSpeed = 0f;

    [Tooltip("Knockback resistance granted while placed. Stacks additively, clamped to [0, 1] in PlayerMovement.")]
    [Range(0f, 1f)]
    public float knockbackResistance = 0f;
}