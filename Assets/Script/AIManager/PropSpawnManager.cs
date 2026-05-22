using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Defines one type of spawnable prop (crate, barrel, chest, etc.)
/// </summary>
[System.Serializable]
public class PropDefinition
{
    public string id;
    public GameObject prefab;
    public int prewarmCount = 10;
    public int maxAlive = 20;
    [Tooltip("How far from the player props can spawn.")]
    public float minSpawnRadius = 6f;
    public float maxSpawnRadius = 20f;
    [Tooltip("Weighted chance to pick this type when spawning.")]
    public float spawnWeight = 1f;
}

/// <summary>
/// Spawns and recycles world props (crates, barrels, etc.) using PoolSystem.
///
/// • Fills the world on Start, then refills on a timer (respawn loop).
/// • LeashCheck teleports props that wander beyond _teleportRadius back
///   to a fresh position near the player — same idea as EnemySpawnManager.
///
/// Usage:
///   • Assign prop types in the Inspector.
///   • CrateProp calls ReturnProp() on itself when destroyed.
/// </summary>
public class PropSpawnManager : MonoBehaviour
{
    public static PropSpawnManager Instance { get; private set; }

    [Header("Prop Types")]
    [SerializeField] List<PropDefinition> _propTypes = new();

    [Header("Spawn Settings")]
    [SerializeField] int _spawnOnStart = 20;
    [SerializeField] int _globalMaxAlive = 40;

    [Header("Respawn Loop")]
    [SerializeField] float _respawnInterval = 10f;

    [Header("Leash")]
    [Tooltip("Props beyond this distance from the player are teleported to a new position near them.")]
    [SerializeField] float _teleportRadius = 30f;

    // ── Runtime ───────────────────────────────────────────────────────────────

    readonly List<GameObject> _active = new();
    readonly Dictionary<string, int> _alivePerType = new();
    readonly Dictionary<GameObject, PropDefinition> _instanceMap = new();

    Transform _player;

    // ── Unity ─────────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) _player = p.transform;
        else Debug.LogWarning("[PropSpawnManager] Player not found — spawning at world origin.");

        foreach (PropDefinition def in _propTypes)
        {
            if (def.prefab == null) continue;
            PoolSystem.Instance.Prewarm(def.prefab, def.prewarmCount);
            _alivePerType[def.id] = 0;
        }

        SpawnBatch(_spawnOnStart);
        StartCoroutine(RespawnLoop());
    }

    void Update()
    {
        LeashCheck();
    }

    // ── Respawn loop ──────────────────────────────────────────────────────────

    IEnumerator RespawnLoop()
    {
        var wait = new WaitForSeconds(_respawnInterval);
        while (true)
        {
            yield return wait;
            int missing = _globalMaxAlive - _active.Count;
            if (missing > 0) SpawnBatch(missing);
        }
    }

    // ── Leash check ───────────────────────────────────────────────────────────

    void LeashCheck()
    {
        if (_player == null) return;
        float radiusSq = _teleportRadius * _teleportRadius;

        for (int i = _active.Count - 1; i >= 0; i--)
        {
            GameObject obj = _active[i];
            if (obj == null) { _active.RemoveAt(i); continue; }

            if ((obj.transform.position - _player.position).sqrMagnitude <= radiusSq)
                continue;

            // Prop is too far — reposition it near the player
            if (_instanceMap.TryGetValue(obj, out PropDefinition def))
            {
                Vector3 newPos = RandomRingPosition(_player.position, def.minSpawnRadius, def.maxSpawnRadius);
                obj.transform.position = newPos;
            }
        }
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>Spawn <paramref name="count"/> props around the player.</summary>
    public void SpawnBatch(int count)
    {
        for (int i = 0; i < count; i++)
            TrySpawnOne();
    }

    /// <summary>
    /// Called by CrateProp (or any prop) when it is ready to be recycled.
    /// </summary>
    public void ReturnProp(GameObject obj)
    {
        if (obj == null) return;

        if (_instanceMap.TryGetValue(obj, out PropDefinition def))
        {
            _alivePerType[def.id] = Mathf.Max(0, _alivePerType[def.id] - 1);
            _instanceMap.Remove(obj);
        }

        _active.Remove(obj);
        PoolSystem.Instance?.Return(obj);
    }

    // ── Spawn one ─────────────────────────────────────────────────────────────

    void TrySpawnOne()
    {
        if (_active.Count >= _globalMaxAlive) return;

        PropDefinition def = PickDefinition();
        if (def == null) return;

        Vector3 center = _player != null ? _player.position : Vector3.zero;
        Vector3 pos = RandomRingPosition(center, def.minSpawnRadius, def.maxSpawnRadius);

        GameObject obj = PoolSystem.Instance.Get(def.prefab, pos, Quaternion.identity);
        if (obj == null) return;

        _active.Add(obj);
        _instanceMap[obj] = def;
        _alivePerType[def.id]++;
    }

    // ── Pick ──────────────────────────────────────────────────────────────────

    PropDefinition PickDefinition()
    {
        float totalWeight = 0f;
        foreach (PropDefinition def in _propTypes)
            if (IsEligible(def)) totalWeight += def.spawnWeight;

        if (totalWeight <= 0f) return null;

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;

        foreach (PropDefinition def in _propTypes)
        {
            if (!IsEligible(def)) continue;
            cumulative += def.spawnWeight;
            if (roll <= cumulative) return def;
        }

        return null;
    }

    bool IsEligible(PropDefinition def) =>
        def.prefab != null &&
        _alivePerType.GetValueOrDefault(def.id) < def.maxAlive;

    // ── Helper ────────────────────────────────────────────────────────────────

    static Vector3 RandomRingPosition(Vector3 center, float minR, float maxR)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float radius = Random.Range(minR, maxR);
        return center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
    }
}