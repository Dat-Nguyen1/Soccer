using UnityEngine;

/// <summary>
/// Straight-flying bullet fired by enemy units (e.g. GunnerEnemy).
/// Moves only along the world Z axis — no X or Y drift.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class EnemyBullet : BulletBase
{
    [Header("Settings")]
    [Tooltip("Units per second.")]
    public float speed = 15f;
    [Tooltip("Seconds before auto-despawn if nothing is hit.")]
    public float lifetime = 4f;

    float _elapsed;

    // ── Init ──────────────────────────────────────────────────────────────────
    public void InitEnemy(float dmg, LayerMask playerLayer)
    {
        damage = dmg;
        targetLayer = playerLayer;
        _elapsed = 0f;
    }

    // ── BulletBase setup ──────────────────────────────────────────────────────
    protected override void Awake()
    {
        base.Awake();
        if (Rb != null)
        {
            Rb.useGravity = false;
            Rb.isKinematic = false;
        }
        GetComponent<Collider>().isTrigger = true;
    }

    // ── BulletBase contract ───────────────────────────────────────────────────
    protected override void Move()
    {
        // transform.forward is the flat player direction set at spawn — no Y drift
        transform.position += transform.forward * speed * Time.deltaTime;

        _elapsed += Time.deltaTime;
        if (_elapsed >= lifetime)
            ReturnToPool();
    }

    // ── Hit ───────────────────────────────────────────────────────────────────
    void OnTriggerEnter(Collider other)
    {
        if ((targetLayer.value & (1 << other.gameObject.layer)) == 0) return;
        PlayerStatsManager.Instance?.TakeDamage(damage);
        ReturnToPool();
    }

    // ── Pool reset ────────────────────────────────────────────────────────────
    public override void OnReturnToPool()
    {
        base.OnReturnToPool();
        _elapsed = 0f;
    }
}