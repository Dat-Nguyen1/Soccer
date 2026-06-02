// ProjectilePool.cs
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generic GameObject pool.
/// Any trap (or other system) can own one of these and call Get() / Return().
/// </summary>
public class ProjectilePool
{
    private readonly GameObject prefab;
    private readonly Transform parent;
    private readonly Stack<GameObject> inactive = new Stack<GameObject>();

    /// <param name="prefab">The projectile prefab to pool.</param>
    /// <param name="parent">Parent for INACTIVE (pooled) objects only — keeps the hierarchy tidy.</param>
    /// <param name="initialSize">Pre-warm count.</param>
    public ProjectilePool(GameObject prefab, Transform parent = null, int initialSize = 8)
    {
        this.prefab = prefab;
        this.parent = parent;

        for (int i = 0; i < initialSize; i++)
            inactive.Push(CreateNew());
    }

    /// <summary>
    /// Returns an active, enabled GameObject.
    /// IMPORTANT: detaches from pool parent so world-space transforms work correctly.
    /// </summary>
    public GameObject Get()
    {
        GameObject obj = inactive.Count > 0 ? inactive.Pop() : CreateNew();
        obj.transform.SetParent(null);   // ← detach so position/rotation are world-space
        obj.SetActive(true);
        return obj;
    }

    /// <summary>
    /// Disables the projectile and re-parents it under the pool parent.
    /// </summary>
    public void Return(GameObject obj)
    {
        if (obj == null) return;
        obj.SetActive(false);
        obj.transform.SetParent(parent);
        inactive.Push(obj);
    }

    public int InactiveCount => inactive.Count;

    private GameObject CreateNew()
    {
        GameObject obj = Object.Instantiate(prefab, parent);
        obj.SetActive(false);
        return obj;
    }
}