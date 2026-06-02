using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EffectManager : MonoBehaviour
{
    public static EffectManager Instance { get; private set; }

    readonly Dictionary<EffectDefinition, Queue<ParticleSystem>> _pools = new();
    readonly Dictionary<EffectDefinition, int> _activeCount = new();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public static void Play(
        EffectDefinition def,
        Vector3 position,
        Vector3 normal = default,
        float scaleMult = 1f,
        Quaternion? overrideRot = null)
    {
        Instance?.Spawn(def, position, normal, scaleMult, overrideRot);
    }

    public static void PlayAttached(
        EffectDefinition def,
        Transform parent,
        Vector3 localOffset = default,
        float scaleMult = 1f)
    {
        if (Instance == null) return;
        var ps = Instance.GetFromPool(def);
        if (ps == null) return;
        ps.transform.SetParent(parent, false);
        ps.transform.localPosition = localOffset;
        ps.transform.localRotation = Quaternion.identity;
        Instance.LaunchEffect(def, ps, scaleMult);
    }

    void Spawn(EffectDefinition def, Vector3 pos, Vector3 normal, float scaleMult, Quaternion? overrideRot)
    {
        if (def == null) return;
        var ps = GetFromPool(def);
        if (ps == null) return;

        ps.transform.SetParent(transform, true);
        ps.transform.position = pos;
        ps.transform.rotation = ResolveRotation(def, normal, overrideRot);

        LaunchEffect(def, ps, scaleMult);

        if (def.sound != null)
            AudioSource.PlayClipAtPoint(def.sound, pos, def.volume);
    }

    void LaunchEffect(EffectDefinition def, ParticleSystem ps, float scaleMult)
    {
        var main = ps.main;
        main.startSizeMultiplier = def.baseScale * scaleMult;
        ps.gameObject.SetActive(true);
        ps.Play();

        _activeCount[def]++;

        // FIX 1: use main.startLifetime.constantMax only when in Constant mode.
        // For all other modes (curve, random) fall back to duration as a safe upper bound.
        float lifetimeMax = main.startLifetime.mode == ParticleSystemCurveMode.Constant
            ? main.startLifetime.constant
            : main.startLifetime.mode == ParticleSystemCurveMode.TwoConstants
                ? main.startLifetime.constantMax
                : main.duration;   // curve/randomCurve: duration is a reasonable ceiling

        float returnDelay = main.duration + lifetimeMax + 0.1f; // 0.1s safety buffer
        StartCoroutine(ReturnToPool(def, ps, returnDelay));
    }

    ParticleSystem GetFromPool(EffectDefinition def)
    {
        if (!_pools.ContainsKey(def))
        {
            _pools[def] = new Queue<ParticleSystem>();
            _activeCount[def] = 0;
            for (int i = 0; i < def.poolSize; i++)
                _pools[def].Enqueue(CreateInstance(def));
        }

        if (_pools[def].Count > 0)
            return _pools[def].Dequeue();

        if (_activeCount[def] < def.maxSize)
            return CreateInstance(def);

        Debug.LogWarning($"[EffectManager] Pool cap reached for {def.name}. Skipped.");
        return null;
    }

    IEnumerator ReturnToPool(EffectDefinition def, ParticleSystem ps, float delay)
    {
        yield return new WaitForSeconds(delay);

        // FIX 2: always decrement even if ps was destroyed, so the count never leaks
        _activeCount[def] = Mathf.Max(0, _activeCount[def] - 1);

        if (ps == null) yield break;

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.gameObject.SetActive(false);
        ps.transform.SetParent(transform, false);
        _pools[def].Enqueue(ps);
    }

    ParticleSystem CreateInstance(EffectDefinition def)
    {
        var go = Instantiate(def.prefab.gameObject, transform);
        go.name = $"[Pool] {def.name}";
        go.SetActive(false);
        return go.GetComponent<ParticleSystem>();
    }

    static Quaternion ResolveRotation(EffectDefinition def, Vector3 normal, Quaternion? overrideRot)
    {
        Quaternion rot = Quaternion.identity;
        if (overrideRot.HasValue)
            rot = overrideRot.Value;
        else if (def.alignToNormal && normal != Vector3.zero)
            rot = Quaternion.LookRotation(Vector3.forward, normal);
        return rot * Quaternion.Euler(def.rotationOffset);
    }
}