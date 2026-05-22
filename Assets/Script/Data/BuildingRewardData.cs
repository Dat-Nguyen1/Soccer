using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Equipment/BuildingRewardData", fileName = "New BuildingRewardData")]
public class BuildingRewardData : ScriptableObject
{
    [Header("Card Display")]
    public string displayName;
    [TextArea(2, 4)]
    public string description;
    public Sprite icon;

    [Header("Building")]
    public GameObject itemPrefab;
    public EquipmentCategory category;
    public Material ghostMaterial;

    [Header("Costs")]
    public int scrapCost;
    public int logCost;      // 0 = free
    public int energyCost;   // 0 = free, negative = generates energy

    [Header("Gains")]
    [Tooltip("e.g. 'Health +50', 'Range +3' — displayed in green on the card")]
    public List<string> gainLines = new();
}

public enum EquipmentCategory
{
    Weapon,
    Platform,
    Structure,
    Utility,
    Armour,
}