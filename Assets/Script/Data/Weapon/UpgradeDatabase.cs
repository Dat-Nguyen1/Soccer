using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// ScriptableObject that holds every <see cref="UpgradeRecipe"/> in the game.
///
/// Assign all recipes here. UpgradeManager reads this asset at startup and builds
/// a fast dictionary from it — adding new combinations never requires code changes,
/// only a new UpgradeRecipe asset dragged into this list.
///
/// Create via: Assets → Create → Tower Defense → Upgrade Database
/// </summary>
[CreateAssetMenu(fileName = "UpgradeDatabase", menuName = "Tower Defense/Upgrade Database")]
public class UpgradeDatabase : ScriptableObject
{
    [Tooltip("All merge recipes in the game. Order does not matter. " +
             "Each recipe is (inputA + inputB → output). " +
             "You only need one entry per combination — A+B and B+A are treated as the same.")]
    public List<UpgradeRecipe> recipes = new();
}