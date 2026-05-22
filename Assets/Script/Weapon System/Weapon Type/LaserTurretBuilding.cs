using UnityEngine;

public class LaserTurretBuilding : WeaponBuildingBase
{
    [Header("Muzzle")]
    public Transform muzzlePoint;

    [Header("Laser Settings")]
    public LineRenderer laserLine;
    public float laserTickDamage = 5f;       // damage per tick while firing
    public float fireDuration = 2f;          // how long the beam stays on
    public float laserCooldown = 3f;         // wait between beams

    // ── State ─────────────────────────────────────────────────────────────────
    private bool _isFiring;
    private float _fireTimer;
    private float _cooldownTimer;

    protected override void OnWeaponTick(float dt)
    {
        if (!IsAimed)
        {
            StopLaser();
            return;
        }

        if (_isFiring)
        {
            TickFiring(dt);
        }
        else
        {
            TickCooldownLocal(dt);
        }
    }

    // ── Firing phase ──────────────────────────────────────────────────────────

    void TickFiring(float dt)
    {
        _fireTimer -= dt;
        UpdateLaserVisual();
        DamageAlongBeam();

        if (_fireTimer <= 0f)
        {
            StopLaser();
            _cooldownTimer = laserCooldown;
        }
    }

    void StartLaser()
    {
        _isFiring = true;
        _fireTimer = fireDuration;
        if (laserLine != null) laserLine.enabled = true;
    }

    void StopLaser()
    {
        _isFiring = false;
        if (laserLine != null) laserLine.enabled = false;
    }

    // ── Cooldown phase ────────────────────────────────────────────────────────

    void TickCooldownLocal(float dt)
    {
        _cooldownTimer -= dt;
        if (_cooldownTimer <= 0f)
            StartLaser();
    }

    // ── Beam logic ────────────────────────────────────────────────────────────

    void UpdateLaserVisual()
    {
        if (laserLine == null) return;

        Transform origin = muzzlePoint != null ? muzzlePoint : transform;
        Vector3 dir = (currentTarget.position - origin.position).normalized;
        Vector3 endPoint = origin.position + dir * weaponData.range;

        laserLine.SetPosition(0, origin.position);
        laserLine.SetPosition(1, endPoint);
    }

    /// <summary>
    /// Casts a ray from muzzle through the full range.
    /// Damages EVERY IDamageable hit — the beam passes through enemies.
    /// </summary>
    void DamageAlongBeam()
    {
        Transform origin = muzzlePoint != null ? muzzlePoint : transform;
        Vector3 dir = (currentTarget.position - origin.position).normalized;

        RaycastHit[] hits = Physics.RaycastAll(
            origin.position, dir, weaponData.range, weaponData.targetLayer);

        foreach (var hit in hits)
            hit.collider.GetComponentInParent<IDamageable>()
                ?.TakeDamage(laserTickDamage * Time.deltaTime);
    }

    // ── Cleanup on disable ────────────────────────────────────────────────────

    protected override void OnDestroy()
    {
        base.OnDestroy();
        StopLaser();
    }
}