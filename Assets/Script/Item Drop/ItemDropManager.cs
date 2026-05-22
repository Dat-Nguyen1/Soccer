// ── FIX: In BaseDropItem, change IsAttracted's access modifier to public ──────
//
//   BEFORE:  protected bool IsAttracted { get; private set; }   (or similar)
//   AFTER:   public bool IsAttracted { get; private set; }
//
// ItemDropManager.SweepMagnet() reads IsAttracted from outside the class, so it
// must be at least internal — public is the simplest fix.
//
// No other changes are required in ItemDropManager.cs.
// The file below is identical to your original except for this clarification comment.
// ─────────────────────────────────────────────────────────────────────────────

using System.Collections.Generic;
using UnityEngine;

public class ItemDropManager : MonoBehaviour
{
    public static ItemDropManager Instance { get; private set; }

    [Header("Item Definitions")]
    [SerializeField] ItemDefinition[] _itemDefinitions;

    [Header("Vampire Survivors – Magnet")]
    [Tooltip("Base radius within which items begin flying toward the player.")]
    [SerializeField] float _baseMagnetRadius = 2.5f;
    [Tooltip("Grows the magnet radius automatically over time (simulates Magnet egg upgrades).")]
    [SerializeField] float _magnetGrowthPerSecond = 0f;

    [Header("Vampire Survivors – XP Orb Cap")]
    [Tooltip("When this many XP orbs are on the ground no new ones spawn; " +
             "excess XP is merged into the nearest live orb instead. VS uses 400.")]
    [SerializeField] int _maxXpOrbs = 400;

    readonly Dictionary<string, Stack<BaseDropItem>> _pools = new();
    readonly Dictionary<string, ItemDefinition> _defMap = new();
    readonly List<BaseDropItem> _liveItems = new();
    readonly List<ExpOrbDrop> _liveOrbs = new();

    Transform _player;
    float _magnetRadius;
    float _magnetSqr;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        foreach (ItemDefinition def in _itemDefinitions)
        {
            _defMap[def.id] = def;
            _pools[def.id] = new Stack<BaseDropItem>(def.poolSize);
            Prewarm(def);
        }

        SetMagnetRadius(_baseMagnetRadius);
    }

    void Start()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) _player = playerObj.transform;
        else Debug.LogError("[ItemDropManager] No GameObject tagged 'Player' found.");
    }

    void Update()
    {
        if (_player == null) return;

        if (_magnetGrowthPerSecond > 0f)
            SetMagnetRadius(_magnetRadius + _magnetGrowthPerSecond * Time.deltaTime);

        SweepMagnet();
    }

    public bool Spawn(string id, Vector3 position)
    {
        if (!_pools.ContainsKey(id))
        {
            Debug.LogError($"[ItemDropManager] Unknown item id '{id}'.");
            return false;
        }

        ItemDefinition def = _defMap[id];

        if (def.isXpOrb && _liveOrbs.Count >= _maxXpOrbs)
        {
            MergeIntoNearestOrb(position, def);
            return false;
        }

        BaseDropItem item = GetOrCreate(id);

        item.itemId = id;
        item.transform.position = position;

        if (item is ExpOrbDrop expOrb)
        {
            expOrb.expAmount = def.expAmount;
            Debug.Log($"[ItemDropManager] Spawning '{id}' with {def.expAmount} EXP.");
        }

        item.gameObject.SetActive(true);
        item.OnSpawn(_player);

        _liveItems.Add(item);
        if (item is ExpOrbDrop orb) _liveOrbs.Add(orb);

        return true;
    }

    public void Return(BaseDropItem item)
    {
        _liveItems.Remove(item);
        if (item is ExpOrbDrop orb) _liveOrbs.Remove(orb);

        item.gameObject.SetActive(false);
        item.transform.SetParent(transform);
        _pools[item.itemId].Push(item);
    }

    public void Vacuum()
    {
        foreach (BaseDropItem item in _liveItems)
            if (item != null) item.Attract();
    }

    public void GrowMagnetRadius(float amount)
        => SetMagnetRadius(_magnetRadius + amount);

    void SetMagnetRadius(float r)
    {
        _magnetRadius = Mathf.Max(0f, r);
        _magnetSqr = _magnetRadius * _magnetRadius;
    }

    void SweepMagnet()
    {
        Vector3 playerPos = _player.position;
        foreach (BaseDropItem item in _liveItems)
        {
            // FIX: requires  public bool IsAttracted { get; private set; }  in BaseDropItem
            if (item == null || item.IsAttracted) continue;
            if ((item.transform.position - playerPos).sqrMagnitude <= _magnetSqr)
                item.Attract();
        }
    }

    void MergeIntoNearestOrb(Vector3 position, ItemDefinition incoming)
    {
        ExpOrbDrop nearest = null;
        float nearestSqr = float.MaxValue;

        foreach (ExpOrbDrop orb in _liveOrbs)
        {
            if (orb == null) continue;
            float sqr = (orb.transform.position - position).sqrMagnitude;
            if (sqr < nearestSqr) { nearestSqr = sqr; nearest = orb; }
        }

        if (nearest == null) return;

        nearest.expAmount += incoming.expAmount;

        if (_defMap.TryGetValue("ExpOrb_Heavy", out var heavy)
            && nearest.expAmount >= heavy.tierUpgradeThreshold)
        {
            nearest.itemId = "ExpOrb_Heavy";
        }
        else if (_defMap.TryGetValue("ExpOrb_Medium", out var medium)
            && nearest.expAmount >= medium.tierUpgradeThreshold)
        {
            nearest.itemId = "ExpOrb_Medium";
        }

        nearest.OnSpawn(_player);
    }

    void Prewarm(ItemDefinition def)
    {
        for (int i = 0; i < def.poolSize; i++)
            _pools[def.id].Push(CreateItem(def));
    }

    BaseDropItem GetOrCreate(string id)
    {
        if (_pools[id].Count > 0) return _pools[id].Pop();
        Debug.LogWarning($"[ItemDropManager] Pool '{id}' exhausted — growing.");
        return CreateItem(_defMap[id]);
    }

    BaseDropItem CreateItem(ItemDefinition def)
    {
        GameObject go = Instantiate(def.prefab.gameObject, transform);
        BaseDropItem b = go.GetComponent<BaseDropItem>();
        b.itemId = def.id;
        go.SetActive(false);
        return b;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Vector3 origin = _player != null ? _player.position : transform.position;
        Gizmos.color = new Color(0f, 0.8f, 1f, 0.4f);
        int segs = 36;
        float step = Mathf.PI * 2f / segs;
        Vector3 prev = origin + new Vector3(_magnetRadius, 0f, 0f);
        for (int i = 1; i <= segs; i++)
        {
            float a = step * i;
            Vector3 next = origin + new Vector3(
                Mathf.Cos(a) * _magnetRadius, 0f, Mathf.Sin(a) * _magnetRadius);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
#endif
}

[System.Serializable]
public class ItemDefinition
{
    public string id;
    public BaseDropItem prefab;
    public int poolSize = 20;
    public float expAmount = 0f;
    public bool isXpOrb = false;
    public float tierUpgradeThreshold = 0f;
}