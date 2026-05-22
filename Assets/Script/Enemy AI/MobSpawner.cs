using System.Collections;
using UnityEngine;

/// <summary>
/// Stationary enemy that periodically spawns other enemies nearby.
/// Kill it to stop spawning — it also drops items like a regular enemy.
/// </summary>
public class MobSpawner : BaseEnemy
{
    [Header("Spawner")]
    [SerializeField] string _enemyTypeId;
    [SerializeField] float _spawnInterval = 3f;
    [SerializeField] int _maxSpawnedAtOnce = 4;
    [SerializeField] float _spawnRadius = 3f;

    int _currentlySpawned;

    // ── Unity ─────────────────────────────────────────────────────────────────

    protected override void Awake()
    {
        base.Awake();
    }

    void OnEnable()
    {
        StartCoroutine(SpawnLoop());
    }

    void OnDisable()
    {
        StopAllCoroutines();
        _currentlySpawned = 0;
    }

    void FixedUpdate() => FixedUpdateBase();

    // ── Pool reset ────────────────────────────────────────────────────────────

    protected override void OnSpawned()
    {
        _currentlySpawned = 0;
    }

    // ── Death ─────────────────────────────────────────────────────────────────

    protected override void OnDied_Internal()
    {
        StopAllCoroutines();
    }

    // ── Spawn loop ────────────────────────────────────────────────────────────

    IEnumerator SpawnLoop()
    {
        var wait = new WaitForSeconds(_spawnInterval);
        while (true)
        {
            yield return wait;

            if (IsDead) yield break;
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) continue;
            if (_currentlySpawned >= _maxSpawnedAtOnce) continue;

            BaseEnemy spawned = EnemySpawnManager.Instance?.SpawnById(_enemyTypeId, transform.position, _spawnRadius);
            if (spawned == null) continue;

            _currentlySpawned++;
            spawned.OnDied += _ => _currentlySpawned--;
        }
    }
}