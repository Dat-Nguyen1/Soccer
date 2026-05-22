using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

public class EnemyManager : MonoBehaviour
{
    public static EnemyManager Instance { get; private set; }

    [Header("Job Settings")]
    [Tooltip("Enemies within this distance stop moving.")]
    [SerializeField] float _stoppingDistance = 1.2f;

    [Header("Curve Movement Defaults")]
    [Tooltip("How fast the sinusoidal weave oscillates. Randomised ± 30% per enemy.")]
    [SerializeField] float _curveFrequency = 2f;
    [Tooltip("How wide the weave is. Randomised ± 30% per enemy.")]
    [SerializeField] float _curveAmplitude = 0.6f;

    // ── Unity ─────────────────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void FixedUpdate()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

        EnemySpawnManager spawner = EnemySpawnManager.Instance;
        if (spawner == null) return;

        IReadOnlyList<BaseEnemy> all = spawner.ActiveEnemies;
        if (all.Count == 0) return;

        GameObject playerGO = GameObject.FindWithTag("Player");
        if (playerGO == null) return;

        RunMoveJob(all, playerGO.transform.position);
    }

    // ── Job ───────────────────────────────────────────────────────────────────

    void RunMoveJob(IReadOnlyList<BaseEnemy> all, Vector3 playerPos)
    {
        // Collect only moveable chase-type enemies
        var enemies = new List<Enemy>(all.Count);
        foreach (BaseEnemy b in all)
            if (b is Enemy e) enemies.Add(e);

        int count = enemies.Count;
        if (count == 0) return;

        var positions = new NativeArray<Vector3>(count, Allocator.TempJob);
        var speeds = new NativeArray<float>(count, Allocator.TempJob);
        var frozen = new NativeArray<bool>(count, Allocator.TempJob);
        var curveFrequency = new NativeArray<float>(count, Allocator.TempJob);
        var curveAmplitude = new NativeArray<float>(count, Allocator.TempJob);
        var curvePhase = new NativeArray<float>(count, Allocator.TempJob);
        var results = new NativeArray<EnemyMoveData>(count, Allocator.TempJob);

        for (int i = 0; i < count; i++)
        {
            positions[i] = enemies[i].RigidbodyPosition;
            speeds[i] = enemies[i].MoveSpeed;
            frozen[i] = enemies[i].IsFrozen;
            curveFrequency[i] = enemies[i].CurveFrequency;
            curveAmplitude[i] = enemies[i].CurveAmplitude;
            curvePhase[i] = enemies[i].CurvePhase;
        }

        var job = new EnemyMoveJob
        {
            playerPosition = playerPos,
            deltaTime = Time.fixedDeltaTime,
            stoppingDistance = _stoppingDistance,
            time = Time.time,
            positions = positions,
            speeds = speeds,
            frozen = frozen,
            curveFrequency = curveFrequency,
            curveAmplitude = curveAmplitude,
            curvePhase = curvePhase,
            results = results
        };

        job.Schedule(count, 32).Complete();

        for (int i = 0; i < count; i++)
            enemies[i].ApplyJobResult(results[i]);

        positions.Dispose();
        speeds.Dispose();
        frozen.Dispose();
        curveFrequency.Dispose();
        curveAmplitude.Dispose();
        curvePhase.Dispose();
        results.Dispose();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Called by Enemy.Awake to get randomised curve values based on the
    /// manager's base settings so every enemy weaves slightly differently.
    /// </summary>
    public (float freq, float amp, float phase) GetRandomCurveValues()
    {
        float freq = _curveFrequency * Random.Range(0.7f, 1.3f);
        float amp = _curveAmplitude * Random.Range(0.7f, 1.3f);
        float phase = Random.Range(0f, Mathf.PI * 2f);
        return (freq, amp, phase);
    }
}