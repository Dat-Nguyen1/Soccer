using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns and restores world props as chunks load / unload.
/// Configured via a direct inspector list (like EnemySpawnManager) rather
/// than a PropConfig asset.
/// </summary>
public class ChunkPropSpawner : MonoBehaviour
{
    [Header("Prop Entries")]
    [SerializeField] List<PropEntry> _props = new();

    [Header("Spawn Radius")]
    [Tooltip("Scatter radius within a chunk that props can appear in.")]
    [SerializeField, Min(0.1f)] float _spawnRadius = 8f;

    [Tooltip("Chunk-grid distance from the player's starting chunk that receives " +
             "props on the very first load. 0 = only the starting chunk.")]
    [SerializeField, Min(0)] int _initialSpawnRadius = 1;

    [Header("Placement")]
    [Tooltip("Minimum world-space distance between any two props in the same chunk.")]
    [SerializeField, Min(0.1f)] float _minPropDistance = 2f;

    [Tooltip("Hard cap on props per chunk regardless of entry totals.")]
    [SerializeField, Min(1)] int _maxPropsPerChunk = 5;

    [Header("Ground Detection")]
    [SerializeField] LayerMask _groundMask = ~0;
    [SerializeField] float _raycastOriginHeight = 50f;
    [SerializeField] float _raycastMaxDistance = 100f;
    [SerializeField] int _maxPlacementAttempts = 12;

    // ── Persistent state ──────────────────────────────────────────────────────

    static readonly Dictionary<Vector2Int, List<PropState>> _chunkStates = new();
    static readonly HashSet<string> _destroyedKeys = new();
    static readonly HashSet<Vector2Int> _visitedChunks = new();
    static readonly HashSet<Vector2Int> _spawnEligible = new();

    bool _initialised;

    // ── Runtime tracking ─────────────────────────────────────────────────────

    readonly Dictionary<Vector2Int, List<GameObject>> _activeProps = new();

    // ── Unity ─────────────────────────────────────────────────────────────────

    void Awake()
    {
        if (PoolSystem.Instance == null) return;
        foreach (var entry in _props)
            if (entry.prefab != null)
                PoolSystem.Instance.Prewarm(entry.prefab, entry.preWarmCount);
    }

    void OnEnable()
    {
        ChunkManager.OnChunkSpawned += OnChunkSpawned;
        ChunkManager.OnChunkDespawned += OnChunkDespawned;
    }

    void OnDisable()
    {
        ChunkManager.OnChunkSpawned -= OnChunkSpawned;
        ChunkManager.OnChunkDespawned -= OnChunkDespawned;
    }

    // ── Chunk events ──────────────────────────────────────────────────────────

    void OnChunkSpawned(Vector2Int coord, Vector3 _worldPos)
    {
        if (!_initialised)
        {
            _initialised = true;
            for (int x = -_initialSpawnRadius; x <= _initialSpawnRadius; x++)
                for (int z = -_initialSpawnRadius; z <= _initialSpawnRadius; z++)
                    _spawnEligible.Add(new Vector2Int(coord.x + x, coord.y + z));
        }
        else
        {
            _spawnEligible.Add(coord);
        }

        if (!_spawnEligible.Contains(coord)) return;

        _activeProps[coord] = new List<GameObject>();

        if (_visitedChunks.Contains(coord))
        {
            if (_chunkStates.TryGetValue(coord, out var saved))
                RestoreChunk(coord, saved);
        }
        else
        {
            _visitedChunks.Add(coord);
            GenerateChunk(coord);
        }
    }

    void OnChunkDespawned(Vector2Int coord)
    {
        if (!_activeProps.TryGetValue(coord, out var live)) return;

        var states = new List<PropState>(live.Count);
        foreach (var prop in live)
        {
            if (prop == null) continue;

            var tracker = prop.GetComponent<PropTracker>();
            states.Add(new PropState
            {
                prefabName = StripSuffix(prop.name),
                position = prop.transform.position,
                rotation = prop.transform.rotation,
                propKey = tracker != null ? tracker.PropKey : string.Empty
            });

            PoolSystem.Instance.Return(prop);
        }

        _chunkStates[coord] = states;
        _activeProps.Remove(coord);
    }

    // ── Generation ────────────────────────────────────────────────────────────

    void GenerateChunk(Vector2Int coord)
    {
        var rng = new System.Random(coord.x * 73856093 ^ coord.y * 19349663 ^ 987654);
        float half = ChunkManager.Instance.chunkSize * 0.5f;
        float scatter = Mathf.Min(_spawnRadius, half - 1f);

        Vector3 chunkCenter = ChunkManager.Instance.GetChunkWorldPos(coord)
                            + new Vector3(half, 0f, half);

        int budget = rng.Next(2, _maxPropsPerChunk + 1);
        int spawned = 0;
        var usedPositions = new List<Vector3>(budget);

        foreach (var entry in _props)
        {
            if (spawned >= budget) break;
            if (entry.prefab == null) continue;
            if (rng.NextDouble() > entry.spawnChance) continue;

            int count = Mathf.Min(
                rng.Next(entry.minCount, entry.maxCount + 1),
                budget - spawned);

            for (int i = 0; i < count; i++)
            {
                if (spawned >= budget) break;

                string key = MakePropKey(coord, entry.prefab.name, i);
                if (_destroyedKeys.Contains(key)) continue;

                if (!TryGetPlacementPoint(chunkCenter, scatter, usedPositions, rng,
                                          out Vector3 groundPos, out float yRot))
                    continue;

                SpawnProp(coord, entry.prefab, groundPos,
                          Quaternion.Euler(0f, yRot, 0f), key);
                usedPositions.Add(groundPos);
                spawned++;
            }
        }
    }

    // ── Restore ───────────────────────────────────────────────────────────────

    void RestoreChunk(Vector2Int coord, List<PropState> states)
    {
        var lookup = BuildPrefabLookup();
        foreach (var state in states)
        {
            if (_destroyedKeys.Contains(state.propKey)) continue;

            if (!lookup.TryGetValue(state.prefabName, out var prefab))
            {
                Debug.LogWarning($"[ChunkPropSpawner] Prefab '{state.prefabName}' not in config.");
                continue;
            }
            SpawnProp(coord, prefab, state.position, state.rotation, state.propKey);
        }
    }

    // ── Core spawn ────────────────────────────────────────────────────────────

    void SpawnProp(Vector2Int coord, GameObject prefab, Vector3 pos, Quaternion rot, string key)
    {
        GameObject prop = PoolSystem.Instance.Get(prefab, pos, rot);

        prop.GetComponent<PropTracker>()?.Init(key);

        _activeProps[coord].Add(prop);
    }

    // ── Ground placement ──────────────────────────────────────────────────────

    bool TryGetPlacementPoint(
        Vector3 chunkCenter,
        float scatter,
        List<Vector3> usedPositions,
        System.Random rng,
        out Vector3 groundPos,
        out float yRot)
    {
        yRot = 0f;
        groundPos = Vector3.zero;

        for (int attempt = 0; attempt < _maxPlacementAttempts; attempt++)
        {
            float x = (float)(rng.NextDouble() * 2.0 - 1.0) * scatter;
            float z = (float)(rng.NextDouble() * 2.0 - 1.0) * scatter;
            Vector3 candidate = chunkCenter + new Vector3(x, 0f, z);

            if (TooClose(candidate, usedPositions)) continue;

            Vector3 rayOrigin = new Vector3(
                candidate.x,
                candidate.y + _raycastOriginHeight,
                candidate.z);

            if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit,
                                  _raycastMaxDistance, _groundMask))
                continue;

            groundPos = hit.point;
            yRot = (float)(rng.NextDouble() * 360.0);
            return true;
        }

        return false;
    }

    // ── Static API ────────────────────────────────────────────────────────────

    public static void MarkDestroyed(string propKey)
    {
        if (!string.IsNullOrEmpty(propKey))
            _destroyedKeys.Add(propKey);
    }

    public static void ClearAllState()
    {
        _chunkStates.Clear();
        _destroyedKeys.Clear();
        _visitedChunks.Clear();
        _spawnEligible.Clear();
    }

    // ── Utilities ─────────────────────────────────────────────────────────────

    bool TooClose(Vector3 candidate, List<Vector3> existing)
    {
        float sqrMin = _minPropDistance * _minPropDistance;
        foreach (var p in existing)
            if ((candidate - p).sqrMagnitude < sqrMin)
                return true;
        return false;
    }

    static string MakePropKey(Vector2Int coord, string prefabName, int index)
        => $"{coord.x}_{coord.y}_{prefabName}_{index}";

    static string StripSuffix(string name)
        => name.EndsWith("_pooled") ? name[..^7] : name;

    Dictionary<string, GameObject> BuildPrefabLookup()
    {
        var dict = new Dictionary<string, GameObject>();
        foreach (var entry in _props)
            if (entry.prefab != null && !dict.ContainsKey(entry.prefab.name))
                dict[entry.prefab.name] = entry.prefab;
        return dict;
    }

    // ── Gizmos ────────────────────────────────────────────────────────────────

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.25f);
        SpawnUtils.DrawCircleGizmo(transform.position, _spawnRadius);
    }
#endif

    // ── Data ──────────────────────────────────────────────────────────────────

    [System.Serializable]
    public class PropState
    {
        public string prefabName;
        public Vector3 position;
        public Quaternion rotation;
        public string propKey;
    }
}

// ── Prop entry (mirrors EnemyWaveEntry) ───────────────────────────────────────

[System.Serializable]
public class PropEntry
{
    public GameObject prefab;

    [Tooltip("0 = never spawn  |  1 = always attempt to spawn")]
    [Range(0f, 1f)] public float spawnChance = 1f;

    [Tooltip("Minimum instances to place per chunk when this entry rolls.")]
    [Min(1)] public int minCount = 1;

    [Tooltip("Maximum instances to place per chunk when this entry rolls.")]
    [Min(1)] public int maxCount = 1;

    [Tooltip("Instances pre-created in the pool at startup.")]
    [Min(0)] public int preWarmCount = 5;
}