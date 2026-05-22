using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class EnemyDefinition
{
    public string id;
    public GameObject prefab;
    public int prewarmCount = 10;
    public int maxAlive = 10;
    public float spawnWeight = 1f;

    [Tooltip("Start spawning this enemy after this many seconds. 0 = from the start.")]
    public float unlockAtTime = 0f;

    [Tooltip("Stop spawning this enemy after this many seconds. 0 = never stops.")]
    public float lockAtTime = 0f;
}

public class EnemySpawnManager : MonoBehaviour
{
    public static EnemySpawnManager Instance { get; private set; }

    [Header("Enemy Types")]
    [SerializeField] List<EnemyDefinition> _enemyTypes = new();

    [Header("Spawn Radius")]
    [SerializeField] float _minSpawnRadius = 8f;
    [SerializeField] float _maxSpawnRadius = 18f;
    [SerializeField] float _teleportRadius = 30f;

    [Header("Spawn Rate")]
    [SerializeField] float _spawnInterval = 1.5f;
    [SerializeField] int _globalMaxAlive = 60;

    [Header("Ground Snap")]
    [SerializeField] LayerMask _groundMask = 1; // Default layer only — set in Inspector
    [SerializeField] float _groundRaycastOriginHeight = 10f;
    [SerializeField] float _groundRaycastDistance = 20f;

    // ── Runtime ───────────────────────────────────────────────────────────────

    readonly List<BaseEnemy> _active = new();
    readonly Dictionary<string, int> _alivePerType = new();

    Transform _player;

    public IReadOnlyList<BaseEnemy> ActiveEnemies => _active;

    // ── Helper: returns game elapsed time (only ticks while Playing) ──────────

    float GameElapsed =>
        GameManager.Instance != null ? GameManager.Instance.TotalElapsed : 0f;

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
        else Debug.LogError("[EnemySpawnManager] Player not found!");

        foreach (EnemyDefinition def in _enemyTypes)
        {
            if (def.prefab == null) continue;
            PoolSystem.Instance.Prewarm(def.prefab, def.prewarmCount);
            _alivePerType[def.id] = 0;
        }

        StartCoroutine(SpawnLoop());
    }

    void Update()
    {
        bool playing = GameManager.Instance != null && GameManager.Instance.IsPlaying;

        foreach (BaseEnemy e in _active)
            e.SetFrozen(!playing);

        if (!playing) return;

        LeashCheck();
    }

    // ── Spawn loop ────────────────────────────────────────────────────────────

    IEnumerator SpawnLoop()
    {
        var wait = new WaitForSeconds(_spawnInterval);
        while (true)
        {
            yield return wait;

            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) continue;
            if (_active.Count >= _globalMaxAlive) continue;

            EnemyDefinition def = PickDefinition();
            if (def == null) continue;

            if (_player == null) continue;

            Vector3 pos = RandomRingPosition(_player.position, _minSpawnRadius, _maxSpawnRadius);

            // Skip this tick if the candidate position is not above the ground layer
            if (!TrySnapToGround(pos, out Vector3 snappedPos)) continue;

            BaseEnemy e = PoolSystem.Instance.Get<BaseEnemy>(def.prefab, snappedPos, Quaternion.identity);
            if (e == null) continue;

            e.OnSpawn();
            e.SetDropItemId(def.id);
            e.OnDied += OnEnemyDied;

            _active.Add(e);
            _alivePerType[def.id]++;
        }
    }

    void OnEnemyDied(BaseEnemy e)
    {
        e.OnDied -= OnEnemyDied;
        _active.Remove(e);

        if (_alivePerType.ContainsKey(e.DropItemId))
            _alivePerType[e.DropItemId] = Mathf.Max(0, _alivePerType[e.DropItemId] - 1);

        PoolSystem.Instance?.Return(e);
    }

    // ── SpawnById (used by MobSpawner) ────────────────────────────────────────

    public BaseEnemy SpawnById(string id, Vector3 origin, float radius)
    {
        if (_active.Count >= _globalMaxAlive) return null;

        EnemyDefinition def = _enemyTypes.Find(d => d.id == id);
        if (def == null)
        {
            Debug.LogWarning($"[EnemySpawnManager] SpawnById: unknown id '{id}'");
            return null;
        }

        // ✅ FIX: use GameElapsed instead of Time.time
        if (!IsEligible(def, GameElapsed)) return null;

        Vector3 pos = RandomRingPosition(origin, 0f, radius);

        // Skip if the candidate position is not above the ground layer
        if (!TrySnapToGround(pos, out Vector3 snappedPos)) return null;

        BaseEnemy e = PoolSystem.Instance.Get<BaseEnemy>(def.prefab, snappedPos, Quaternion.identity);
        if (e == null) return null;

        e.OnSpawn();
        e.SetDropItemId(def.id);
        e.OnDied += OnEnemyDied;

        _active.Add(e);
        _alivePerType[def.id]++;

        return e;
    }

    // ── Pick ──────────────────────────────────────────────────────────────────

    EnemyDefinition PickDefinition()
    {
        // ✅ FIX: use GameElapsed instead of Time.time
        float elapsed = GameElapsed;
        float totalWeight = 0f;

        foreach (EnemyDefinition def in _enemyTypes)
            if (IsEligible(def, elapsed)) totalWeight += def.spawnWeight;

        if (totalWeight <= 0f) return null;

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;

        foreach (EnemyDefinition def in _enemyTypes)
        {
            if (!IsEligible(def, elapsed)) continue;
            cumulative += def.spawnWeight;
            if (roll <= cumulative) return def;
        }

        return null;
    }

    /// <summary>
    /// Returns true if this enemy type is allowed to spawn right now.
    /// unlockAtTime = when it starts appearing (based on game play time).
    /// lockAtTime   = when it stops appearing (0 = never stops).
    /// </summary>
    bool IsEligible(EnemyDefinition def, float elapsed) =>
        def.prefab != null &&
        elapsed >= def.unlockAtTime &&
        (def.lockAtTime <= 0f || elapsed < def.lockAtTime) &&
        _alivePerType.GetValueOrDefault(def.id) < def.maxAlive;

    // ── Leash ─────────────────────────────────────────────────────────────────

    void LeashCheck()
    {
        if (_player == null) return;
        float radiusSq = _teleportRadius * _teleportRadius;

        for (int i = 0; i < _active.Count; i++)
        {
            if (_active[i] is not Enemy e) continue;
            if ((e.RigidbodyPosition - _player.position).sqrMagnitude > radiusSq)
            {
                Vector3 candidate = RandomRingPosition(_player.position, _minSpawnRadius, _maxSpawnRadius);

                // Only teleport if the destination lands on the ground layer
                if (TrySnapToGround(candidate, out Vector3 teleportPos))
                    e.Teleport(teleportPos);
            }
        }
    }

    // ── Ground Snap ───────────────────────────────────────────────────────────

    /// <summary>
    /// Casts a ray straight down from above the candidate position.
    /// Returns true and outputs the hit point only if the ray strikes the ground layer.
    /// Returns false if the ray misses (void, bridge gap, wrong layer, etc.) —
    /// callers must skip the spawn/teleport entirely in that case.
    /// _groundMask should contain ONLY your terrain / floor layer.
    /// </summary>
    bool TrySnapToGround(Vector3 pos, out Vector3 groundPos)
    {
        Vector3 origin = new Vector3(pos.x, pos.y + _groundRaycastOriginHeight, pos.z);

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
                _groundRaycastOriginHeight + _groundRaycastDistance,
                _groundMask, QueryTriggerInteraction.Ignore))
        {
            groundPos = hit.point;
            return true;
        }

        groundPos = Vector3.zero;
        return false;
    }

    // ── Helper ────────────────────────────────────────────────────────────────

    static Vector3 RandomRingPosition(Vector3 center, float minR, float maxR)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float radius = Random.Range(minR, maxR);
        return center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
    }
}