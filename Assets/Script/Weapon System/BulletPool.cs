using System.Collections.Generic;
using UnityEngine;

public class BulletPool : MonoBehaviour
{
    private BulletPrefab _bulletPrefab;
    private readonly Queue<BulletBase> _available = new();
    private Transform _container;

    // Tracks all instances (active + inactive) so we can freeze in-flight ones
    private readonly List<BulletBase> _allInstances = new();

    // ── Setup ─────────────────────────────────────────────────────────────────

    public void Initialise(BulletPrefab prefab, int size = 20)
    {
        _bulletPrefab = prefab;
        _container = new GameObject("Instances").transform;
        _container.SetParent(transform);

        for (int i = 0; i < size; i++)
            CreateInstance();
    }

    // ── Pool API ──────────────────────────────────────────────────────────────

    public BulletBase Get(Vector3 position, Quaternion rotation)
    {
        BulletBase bullet = _available.Count > 0 ? _available.Dequeue() : CreateInstance();
        bullet.Pool = this;
        bullet.transform.SetPositionAndRotation(position, rotation);
        bullet.transform.SetParent(null);
        bullet.gameObject.SetActive(true);
        return bullet;
    }

    public void Return(BulletBase bullet)
    {
        bullet.OnReturnToPool();
        bullet.gameObject.SetActive(false);
        bullet.transform.SetParent(_container);
        _available.Enqueue(bullet);
    }

    // ── Freeze control ────────────────────────────────────────────────────────

    /// <summary>
    /// Freeze or unfreeze every bullet currently in flight (active, unparented).
    /// Inactive bullets sitting in the pool container are skipped — they have no
    /// velocity and don't need to be touched.
    /// Called by WeaponManager.SetAllPaused().
    /// </summary>
    public void SetAllFrozen(bool frozen)
    {
        foreach (var bullet in _allInstances)
        {
            // Only touch bullets that are actually in flight
            if (bullet != null && bullet.gameObject.activeSelf)
                bullet.SetFrozen(frozen);
        }
    }

    // ── Private ───────────────────────────────────────────────────────────────

    private BulletBase CreateInstance()
    {
        if (_bulletPrefab == null || _bulletPrefab.bulletPrefab == null)
        {
            Debug.LogError($"[BulletPool] No bullet prefab assigned on {gameObject.name}!");
            return null;
        }

        GameObject go = Instantiate(_bulletPrefab.bulletPrefab, _container);
        go.SetActive(false);

        BulletBase bullet = go.GetComponent<BulletBase>();
        if (bullet == null)
            Debug.LogError($"[BulletPool] Prefab '{go.name}' has no BulletBase component on its root!");

        bullet.Pool = this;
        _allInstances.Add(bullet); // track for freeze calls
        return bullet;
    }
}