using UnityEngine;

/// <summary>
/// Defines a single merge rule: inputA + inputB → output.
///
/// The combination is ORDER-INDEPENDENT — (Rifle + Flame) and (Flame + Rifle)
/// both match the same recipe. This is enforced by UpgradeManager at lookup time,
/// so you only need to define each recipe once.
///
/// Examples:
///   inputA = Lv1 Rifle,      inputB = Lv1 Rifle,      output = Lv2 Rifle
///   inputA = Lv1 Rifle,      inputB = Lv1 Flamethrower, output = Lv1 Incendiary Rifle
///   inputA = Lv2 Incendiary, inputB = Lv2 Incendiary,  output = Lv3 Incendiary
///
/// Create via: Assets → Create → Tower Defense → Upgrade Recipe
/// </summary>
[CreateAssetMenu(fileName = "UpgradeRecipe", menuName = "Tower Defense/Upgrade Recipe")]
public class UpgradeRecipe : ScriptableObject
{
    [Tooltip("First turret type required for this combination.")]
    public TurretData inputA;

    [Tooltip("Second turret type required for this combination. " +
             "Can be the same as inputA for same-type upgrades.")]
    public TurretData inputB;

    [Tooltip("The turret type produced when inputA and inputB are merged.")]
    public TurretData output;
}