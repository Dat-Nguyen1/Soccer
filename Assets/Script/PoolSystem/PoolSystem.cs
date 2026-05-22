using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central object pool that manages any number of prefab types.
/// Call PoolSystem.Instance.Get(prefab) to rent an object,
/// PoolSystem.Instance.Return(prefab, obj) to return it.
///
/// Works for enemies, bullets, props, VFX — anything.
/// </summary>
public class PoolSystem : MonoBehaviour
{
    public static PoolSystem Instance { get; private set; }

    // One queue per prefab archetype.
    readonly Dictionary<GameObject, Queue<GameObject>> _pools = new();

    // Reverse map: live instance → its source prefab, so callers can
    // return an object without knowing which prefab it came from.
    readonly Dictionary<GameObject, GameObject> _sourceMap = new();

    Transform _poolRoot;

    // ── Unity ─────────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _poolRoot = new GameObject("PoolSystem_Root").transform;
        _poolRoot.SetParent(transform);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Pre-create <paramref name="count"/> dormant instances of
    /// <paramref name="prefab"/>. Call this at startup for any type
    /// that needs warm instances (enemies, bullets, props …).
    /// Safe to call multiple times — just adds more instances.
    /// </summary>
    public void Prewarm(GameObject prefab, int count)
    {
        if (prefab == null || count <= 0) return;
        EnsurePool(prefab);
        for (int i = 0; i < count; i++)
            _pools[prefab].Enqueue(CreateInstance(prefab));
    }

    /// <summary>
    /// Rent an instance of <paramref name="prefab"/>.
    /// The object is positioned at <paramref name="position"/> /
    /// <paramref name="rotation"/> and activated.
    /// Creates a new instance on-demand if the pool is empty or all
    /// queued instances were destroyed without being returned.
    /// </summary>
    public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;
        EnsurePool(prefab);

        // Drain destroyed instances that were never properly returned.
        GameObject obj = null;
        while (_pools[prefab].Count > 0)
        {
            GameObject candidate = _pools[prefab].Dequeue();
            if (candidate != null)   // null == Unity destroyed it externally
            {
                obj = candidate;
                break;
            }
            Debug.LogWarning($"[PoolSystem] Discarded a destroyed pooled instance of '{prefab.name}'.");
        }

        if (obj == null)
            obj = CreateInstance(prefab);

        obj.transform.SetPositionAndRotation(position, rotation);
        obj.SetActive(true);
        _sourceMap[obj] = prefab;
        return obj;
    }

    /// <summary>Convenience overload — no rotation needed.</summary>
    public GameObject Get(GameObject prefab, Vector3 position)
        => Get(prefab, position, Quaternion.identity);

    /// <summary>
    /// Typed overload — returns the component directly.
    /// Example: <c>PoolSystem.Instance.Get&lt;Enemy&gt;(prefab, pos)</c>
    /// </summary>
    public T Get<T>(GameObject prefab, Vector3 position, Quaternion rotation) where T : Component
    {
        GameObject obj = Get(prefab, position, rotation);
        return obj != null ? obj.GetComponent<T>() : null;
    }

    /// <summary>
    /// Return <paramref name="obj"/> to its pool.
    /// The object is deactivated and moved under the pool root.
    /// </summary>
    public void Return(GameObject obj)
    {
        if (obj == null) return;

        if (!_sourceMap.TryGetValue(obj, out GameObject prefab))
        {
            // Unknown object (not rented through this system) — just disable it.
            Debug.LogWarning($"[PoolSystem] Return called on untracked object '{obj.name}'. Disabling.");
            obj.SetActive(false);
            return;
        }

        obj.SetActive(false);
        obj.transform.SetParent(_poolRoot);
        _pools[prefab].Enqueue(obj);
        _sourceMap.Remove(obj);
    }

    /// <summary>
    /// Return a typed component back to the pool.
    /// Example: <c>PoolSystem.Instance.Return(enemyComponent)</c>
    /// </summary>
    public void Return<T>(T component) where T : Component
    {
        if (component != null) Return(component.gameObject);
    }

    /// <summary>How many dormant instances exist for <paramref name="prefab"/>.</summary>
    public int PooledCount(GameObject prefab)
        => prefab != null && _pools.TryGetValue(prefab, out var q) ? q.Count : 0;

    // ── Private ───────────────────────────────────────────────────────────────

    void EnsurePool(GameObject prefab)
    {
        if (!_pools.ContainsKey(prefab))
            _pools[prefab] = new Queue<GameObject>();
    }

    GameObject CreateInstance(GameObject prefab)
    {
        var obj = Instantiate(prefab, _poolRoot);
        obj.name = prefab.name + "_pooled";
        obj.SetActive(false);
        return obj;
    }
}