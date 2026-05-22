using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class RocketBullet : BulletBase
{
    [Header("Arc Settings")]
    public float flightDuration = 2.5f;
    public float peakHeight = 12f;

    [Header("Explosion")]
    public float explosionRadius = 4f;
    public GameObject explosionVFX;

    [Header("Explosion Audio")]
    [Tooltip("Assign a SoundDefinition asset to play on explosion.")]
    public SoundDefinition explosionSound;
    [Range(0f, 2f)]
    public float explosionVolumeMult = 1f;
    [Range(0f, 2f)]
    public float explosionPitchMult = 1f;

    [Header("Ground Settings")]
    public LayerMask groundLayer;

    [Header("Decal")]
    public GameObject explosionDecalPrefab;
    public float decalDuration = 10f;

    // ── Arc state ────────────────────────────────────────────────────────────

    Vector3 _p0, _p1, _p2;
    float _t;
    bool _initialized;
    bool _exploded;

    // ── BulletBase overrides ─────────────────────────────────────────────────

    protected override void Awake()
    {
        base.Awake();
        Rb.useGravity = false;
        Rb.isKinematic = false;
        GetComponent<Collider>().isTrigger = true;
    }

    public override void Init(IBulletOwner owner)
    {
        base.Init(owner);
        _t = 0f;
        _initialized = false;
        _exploded = false;
    }

    // ── Public API ───────────────────────────────────────────────────────────

    public void SetTarget(Vector3 targetPos)
    {
        _p0 = transform.position;
        _p2 = targetPos;
        Vector3 mid = (_p0 + _p2) * 0.5f;
        _p1 = mid + Vector3.up * peakHeight;
        _initialized = true;
    }

    // ── Movement ─────────────────────────────────────────────────────────────

    protected override void Move()
    {
        if (!_initialized || _exploded) return;

        _t += Time.deltaTime / flightDuration;
        _t = Mathf.Clamp01(_t);

        Vector3 pos = QuadraticBezier(_t);
        Vector3 next = QuadraticBezier(Mathf.Clamp01(_t + 0.01f));
        Vector3 tang = next - pos;
        if (tang != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(tang);

        transform.position = pos;

        if (_t >= 1f) Explode();
    }

    Vector3 QuadraticBezier(float t)
    {
        float u = 1f - t;
        return (u * u * _p0) + (2f * u * t * _p1) + (t * t * _p2);
    }

    // ── Collision ────────────────────────────────────────────────────────────

    void OnTriggerEnter(Collider other)
    {
        if (_exploded) return;
        bool hitEnemy = (targetLayer.value & (1 << other.gameObject.layer)) != 0;
        bool hitGround = (groundLayer.value & (1 << other.gameObject.layer)) != 0;
        if (hitEnemy || hitGround) Explode();
    }

    // ── Explosion ────────────────────────────────────────────────────────────

    void Explode()
    {
        if (_exploded) return;
        _exploded = true;

        Vector3 pos = transform.position;

        // VFX
        if (explosionVFX != null)
            Instantiate(explosionVFX, pos, Quaternion.identity);

        // SFX
        if (explosionSound != null)
            AudioSoundManager.Play(explosionSound, pos, explosionVolumeMult, explosionPitchMult);

        // Decal
        if (explosionDecalPrefab != null)
        {
            if (Physics.Raycast(pos + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 5f, groundLayer))
            {
                var decal = Instantiate(explosionDecalPrefab, hit.point + hit.normal * 0.02f, Quaternion.identity);
                decal.transform.up = hit.normal;
                Destroy(decal, decalDuration);
            }
        }

        // Damage
        Collider[] hits = Physics.OverlapSphere(pos, explosionRadius, targetLayer);
        foreach (var hit in hits)
            hit.GetComponentInParent<IDamageable>()?.TakeDamage(damage);

        ReturnToPool();
    }

    // ── Pool reset ───────────────────────────────────────────────────────────

    public override void OnReturnToPool()
    {
        base.OnReturnToPool();
        _t = 0f;
        _initialized = false;
        _exploded = false;
    }

    // ── Editor helpers ───────────────────────────────────────────────────────

    void OnDrawGizmosSelected()
    {
        if (!_initialized) return;

        Gizmos.color = new Color(1f, 0.6f, 0f, 0.8f);
        Vector3 prev = _p0;
        for (int i = 1; i <= 20; i++)
        {
            Vector3 next = QuadraticBezier(i / 20f);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }

        Gizmos.color = new Color(1f, 0.3f, 0f, 0.4f);
        Gizmos.DrawWireSphere(_p2, explosionRadius);

        if (explosionSound != null)
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.15f);
            Gizmos.DrawWireSphere(_p2, explosionSound.maxDistance);
        }
    }
}