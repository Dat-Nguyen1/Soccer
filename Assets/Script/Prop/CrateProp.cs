using UnityEngine;
using System.Collections.Generic;

public class CrateProp : WorldPropItem
{
    [System.Serializable]
    public class LootEntry
    {
        [Tooltip("Must match an id in ItemDropManager's ItemDefinitions list.")]
        public string itemId;
        [Tooltip("Relative probability weight. Higher = more likely to be chosen.")]
        [Min(0f)] public float weight = 1f;
        [Tooltip("Minimum number of items spawned when this entry is chosen.")]
        [Min(1)] public int minAmount = 1;
        [Tooltip("Maximum number of items spawned when this entry is chosen.")]
        [Min(1)] public int maxAmount = 1;
    }

    [Header("Crate Drops")]
    [SerializeField] List<LootEntry> _dropList = new();

    protected override void Awake()
    {
        // If a drop list is assigned, override the parent's single _dropItemId
        // with a random pick so SpawnAndEjectDrop() uses the right id.
        if (_dropList != null && _dropList.Count > 0)
            _dropItemId = PickEntry()?.itemId ?? _dropItemId;

        base.Awake();
    }

    protected override void OnPropDestroyed()
    {
        if (_dropList != null && _dropList.Count > 0)
            SpawnExtraDrops();

        if (_normalModel != null) _normalModel.SetActive(false);
        if (_damagedModel != null) _damagedModel.SetActive(false);

        if (PropSpawnManager.Instance != null)
            PropSpawnManager.Instance.ReturnProp(gameObject);
        else
            PoolSystem.Instance?.Return(gameObject);
    }

    // Spawns amount-1 extra copies (the first was already spawned by the parent's SpawnAndEjectDrop)
    void SpawnExtraDrops()
    {
        if (ItemDropManager.Instance == null) return;

        LootEntry chosen = PickEntry();
        if (chosen == null) return;

        int amount = Random.Range(chosen.minAmount, chosen.maxAmount + 1);
        for (int i = 1; i < amount; i++) // i=1 because parent already spawned one
        {
            Vector3 offset = Random.insideUnitSphere * 0.4f;
            offset.y = 0f;
            ItemDropManager.Instance.Spawn(chosen.itemId, transform.position + offset);
        }
    }

    LootEntry PickEntry()
    {
        if (_dropList == null || _dropList.Count == 0) return null;

        float total = 0f;
        foreach (var e in _dropList) total += e.weight;
        if (total <= 0f) return null;

        float roll = Random.Range(0f, total);
        float cumulative = 0f;
        foreach (var e in _dropList)
        {
            cumulative += e.weight;
            if (roll <= cumulative) return e;
        }
        return _dropList[_dropList.Count - 1];
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (_dropList == null) return;
        foreach (var e in _dropList)
            e.maxAmount = Mathf.Max(e.minAmount, e.maxAmount);
    }
#endif
}