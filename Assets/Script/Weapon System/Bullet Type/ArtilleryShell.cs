using UnityEngine;

/// <summary>
/// Mortar/artillery shell fired by ArtilleryEnemy.
/// Flies a quadratic Bezier arc and explodes on impact.
///
/// Key difference from RocketBullet:
///   - Uses EnemyBullet-style InitEnemy damage routing (player damage via PlayerStatsManager).
///   - Works with ArtilleryLandingMarker — the enemy passes the marker reference in before launch.
///   - Fully respects BulletBase pause guard (GameManager.IsPlaying check).
///
/// SETUP in Inspector:
///   - Assign explosionEffect (EffectDefinition), explosionSound (SoundDefinition), groundLayer.
///   - Attach a Rigidbody + Collider (isTrigger = true) to the prefab.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class ArtilleryShell : BulletBase
{
    [Header("Arc")]
    [Tooltip("Total flight time in seconds.")]
    public float flightDuration = 2.0f;

    [Tooltip("Height of the arc midpoint above the straight line between source and target.")]
    public float peakHeight = 14f;

    [Header("Explosion")]
    public float explosionRadius = 4f;
    [Header("Decal")]
    public GameObject explosionDecalPrefab; // prefab with DecalProjector component
    public float decalDuration = 10f;
    [Tooltip("EffectDefinition asset for the explosion particle effect.")]
    public EffectDefinition explosionEffect;

    [Header("Explosion Audio")]
    public SoundDefinition explosionSound;
    [Range(0f, 2f)] public float explosionVolumeMult = 1f;
    [Range(0f, 2f)] public float explosionPitchMult = 1f;

    [Header("Layers")]
    public LayerMask groundLayer;

    // ── Runtime state ─────────────────────────────────────────────────────────
    Vector3 _p0, _p1, _p2;
    float _t;
    bool _initialized;
    bool _exploded;

    ArtilleryLandingMarker _marker;

    // ── BulletBase setup ──────────────────────────────────────────────────────
    protected override void Awake()
    {
        base.Awake();
        Rb.useGravity = false;
        Rb.isKinematic = false;
        GetComponent<Collider>().isTrigger = true;
    }

    // ── Public init (called by ArtilleryEnemy) ────────────────────────────────

    /// <summary>
    /// Sets damage and target layer without needing an IBulletOwner,
    /// matching EnemyBullet's pattern.
    /// </summary>
    public void InitEnemy(float dmg, LayerMask playerLayer)
    {
        damage = dmg;
        targetLayer = playerLayer;
        _t = 0f;
        _initialized = false;
        _exploded = false;
    }

    /// <summary>
    /// Defines the Bezier arc from current position to <paramref name="targetPos"/>.
    /// Also stores a reference to the landing marker so it can be notified on impact.
    /// </summary>
    public void SetTarget(Vector3 targetPos, ArtilleryLandingMarker marker = null)
    {
        _p0 = transform.position;
        _p2 = targetPos;
        Vector3 mid = (_p0 + _p2) * 0.5f;
        _p1 = mid + Vector3.up * peakHeight;
        _initialized = true;

        _marker = marker;
    }

    // ── Movement ──────────────────────────────────────────────────────────────
    protected override void Move()
    {
        if (!_initialized || _exploded) return;

        _t += Time.deltaTime / flightDuration;
        _t = Mathf.Clamp01(_t);

        Vector3 pos = QuadraticBezier(_t);

        // Orient the shell along its flight direction
        Vector3 nextPos = QuadraticBezier(Mathf.Clamp01(_t + 0.01f));
        Vector3 tang = nextPos - pos;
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

    // ── Collision ─────────────────────────────────────────────────────────────
    void OnTriggerEnter(Collider other)
    {
        if (_exploded) return;

        bool hitPlayer = (targetLayer.value & (1 << other.gameObject.layer)) != 0;
        bool hitGround = (groundLayer.value & (1 << other.gameObject.layer)) != 0;

        if (hitPlayer || hitGround) Explode();
    }

    // ── Explosion ─────────────────────────────────────────────────────────────
    void Explode()
    {
        if (_exploded) return;
        _exploded = true;

        Vector3 pos = transform.position;

        // Notify the landing marker that the shell has hit
        _marker?.HideOnImpact();
        _marker = null;

        // VFX via EffectManager pool
        if (explosionEffect != null)
            EffectManager.Play(explosionEffect, pos);

        // SFX
        if (explosionSound != null)
            AudioSoundManager.Play(explosionSound, pos, explosionVolumeMult, explosionPitchMult);
        if (explosionDecalPrefab != null)
        {
            // Raycast down to find the exact ground surface normal
            if (Physics.Raycast(pos + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 5f, groundLayer))
            {
                var decal = Instantiate(explosionDecalPrefab, hit.point, Quaternion.identity);
                // Align to surface normal
                decal.transform.up = hit.normal;
                Destroy(decal, decalDuration);
            }
        }
        // Radius damage — scales with distance from explosion centre
        Collider[] hits = Physics.OverlapSphere(pos, explosionRadius, targetLayer);
        foreach (var hit in hits)
        {
            float dist = Vector3.Distance(pos, hit.transform.position);
            float falloff = 1f - Mathf.Clamp01(dist / explosionRadius);
            PlayerStatsManager.Instance?.TakeDamage(damage * falloff);
        }

        ReturnToPool();
    }

    // ── Pool reset ────────────────────────────────────────────────────────────
    public override void OnReturnToPool()
    {
        base.OnReturnToPool();
        _t = 0f;
        _initialized = false;
        _exploded = false;
        _marker?.ForceHide();
        _marker = null;
    }

    // ── Gizmos ────────────────────────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        if (!_initialized) return;

        Gizmos.color = new Color(1f, 0.4f, 0f, 0.9f);
        Vector3 prev = _p0;
        for (int i = 1; i <= 24; i++)
        {
            Vector3 next = QuadraticBezier(i / 24f);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }

        Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.4f);
        Gizmos.DrawWireSphere(_p2, explosionRadius);

        if (explosionSound != null)
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.1f);
            Gizmos.DrawWireSphere(_p2, explosionSound.maxDistance);
        }
    }
}