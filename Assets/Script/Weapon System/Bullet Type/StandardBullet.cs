using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class StandardBullet : BulletBase
{
    [Header("Projectile Settings")]
    public float speed = 30f;
    public float lifetime = 3f;

    float _lifeTimer;

    readonly System.Collections.Generic.HashSet<Collider> _hitColliders
        = new System.Collections.Generic.HashSet<Collider>();

    protected override void Awake()
    {
        base.Awake();
        Rb.useGravity = false;
        Rb.isKinematic = false;
        Rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        GetComponent<Collider>().isTrigger = true;
    }

    public override void Init(IBulletOwner owner)
    {
        base.Init(owner);
        _lifeTimer = lifetime;
        _hitColliders.Clear();
        Rb.linearVelocity = transform.forward * speed;
    }

    protected override void Move()
    {
        _lifeTimer -= Time.deltaTime;
        if (_lifeTimer <= 0f) ReturnToPool();
    }

    void OnTriggerEnter(Collider other)
    {
        // Wrong layer — ignore completely
        if ((targetLayer.value & (1 << other.gameObject.layer)) == 0) return;

        // Already hit this collider this life — skip
        if (!_hitColliders.Add(other)) return;

        // Deal damage
        OnHit(other);

        // Walk to root then search entire hierarchy — works regardless of
        // where the collider or the Enemy script sits in the object tree
        if (other.transform.root.GetComponentInChildren<IBulletPassThrough>() == null)
            ReturnToPool();
    }

    public override void OnReturnToPool()
    {
        base.OnReturnToPool();
        Rb.linearVelocity = Vector3.zero;
        Rb.angularVelocity = Vector3.zero;
        _lifeTimer = lifetime;
        _hitColliders.Clear();
    }
}