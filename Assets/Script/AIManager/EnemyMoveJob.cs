using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

public struct EnemyMoveData
{
    public Vector3 newPosition;
    public Vector3 newForward;
}

[BurstCompile]
public struct EnemyMoveJob : IJobParallelFor
{
    [ReadOnly] public Vector3 playerPosition;
    [ReadOnly] public float deltaTime;
    [ReadOnly] public float stoppingDistance;
    [ReadOnly] public float time;
    [ReadOnly] public NativeArray<Vector3> positions;
    [ReadOnly] public NativeArray<float> speeds;
    [ReadOnly] public NativeArray<bool> frozen;
    [ReadOnly] public NativeArray<float> curveFrequency;
    [ReadOnly] public NativeArray<float> curveAmplitude;
    [ReadOnly] public NativeArray<float> curvePhase;
    [WriteOnly] public NativeArray<EnemyMoveData> results;

    public void Execute(int i)
    {
        if (frozen[i])
        {
            results[i] = new EnemyMoveData { newPosition = positions[i], newForward = Vector3.zero };
            return;
        }

        Vector3 toPlayer = playerPosition - positions[i];
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude;

        if (dist <= stoppingDistance)
        {
            results[i] = new EnemyMoveData
            {
                newPosition = positions[i],
                // At stopping distance: keep facing the player directly
                newForward = dist > 0.001f ? toPlayer / dist : Vector3.zero
            };
            return;
        }

        Vector3 dir = toPlayer / dist;

        Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
        float wave = Sin(curveFrequency[i] * time + curvePhase[i]) * curveAmplitude[i];
        Vector3 moveDir = dir + perp * wave;

        float mdLen = Len(moveDir);
        if (mdLen > 0.001f) moveDir = moveDir / mdLen;

        Vector3 newPos = positions[i] + moveDir * speeds[i] * deltaTime;

        results[i] = new EnemyMoveData
        {
            newPosition = newPos,
            newForward = moveDir   // ← face where they're actually going
        };
    }

    static float Sin(float x) => Unity.Mathematics.math.sin(x);
    static float Len(Vector3 v) => Unity.Mathematics.math.sqrt(v.x * v.x + v.y * v.y + v.z * v.z);
}