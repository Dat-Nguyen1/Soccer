using UnityEngine;

public interface IBulletOwner
{
    float Damage { get; }
    LayerMask TargetLayer { get; }
}

public interface IDamageable
{
    void TakeDamage(float amount);
}

public abstract class BulletBase : MonoBehaviour
{
    protected float damage;
    protected LayerMask targetLayer;

    [HideInInspector] public BulletPool Pool;

    // ── Freeze state ──────────────────────────────────────────────────────────
    bool _isFrozen;
    Vector3 _savedVelocity;
    Vector3 _savedAngularVelocity;

    protected Rigidbody Rb { get; private set; }

    // ─────────────────────────────────────────────────────────────────────────
    protected virtual void Awake()
    {
        Rb = GetComponent<Rigidbody>();
    }

    // ── Init ──────────────────────────────────────────────────────────────────
    public virtual void Init(IBulletOwner owner)
    {
        damage = owner.Damage;
        targetLayer = owner.TargetLayer;
    }

    // ── Game loop ─────────────────────────────────────────────────────────────
    protected virtual void Update()
    {
        if (_isFrozen) return;

        // FIX: Respect game state — pause/reward screen stops all bullets,
        // including enemy bullets that are not registered with WeaponManager.
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        Move();
    }

    protected virtual void FixedUpdate()
    {
        if (!_isFrozen || Rb == null) return;
        Rb.linearVelocity = Vector3.zero;
        Rb.angularVelocity = Vector3.zero;
    }

    protected abstract void Move();

    // ── Hit handling ──────────────────────────────────────────────────────────
    protected virtual void OnHit(Collider other)
    {
        other.GetComponentInParent<IDamageable>()?.TakeDamage(damage);
    }

    // ── Pool ──────────────────────────────────────────────────────────────────
    protected void ReturnToPool()
    {
        if (Pool != null) Pool.Return(this);
        else Destroy(gameObject);
    }

    public virtual void OnReturnToPool()
    {
        _isFrozen = false;
        _savedVelocity = Vector3.zero;
        _savedAngularVelocity = Vector3.zero;
    }

    // ── Freeze ────────────────────────────────────────────────────────────────
    public void SetFrozen(bool frozen)
    {
        _isFrozen = frozen;
        if (Rb == null) return;

        if (frozen)
        {
            _savedVelocity = Rb.linearVelocity;
            _savedAngularVelocity = Rb.angularVelocity;
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
        }
        else
        {
            Rb.linearVelocity = _savedVelocity;
            Rb.angularVelocity = _savedAngularVelocity;
        }
    }
}