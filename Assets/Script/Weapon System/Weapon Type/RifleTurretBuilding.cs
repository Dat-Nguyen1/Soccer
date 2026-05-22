using UnityEngine;

public class RifleTurretBuilding : WeaponBuildingBase
{
    [Header("Muzzle")]
    public Transform muzzlePoint;

    [Header("Aim")]
    [Range(0f, 1f)]
    public float aimHeightFraction = 0.5f;

    [Header("Barrel Animation")]
    [SerializeField] Transform barrelRoot;
    [SerializeField] float barrelSpeedDeg = 360f;

    float _fireTimeElapsed;

    // ── Weapon tick ───────────────────────────────────────────────────────────

    protected override void OnWeaponTick(float dt)
    {
        if (!IsAimed || isOnCooldown) return;

        if (weaponData.fireStyle == WeaponFireStyle.Continuous)
            TickContinuous(dt);
        else
            TickSingle(dt);
    }

    void TickContinuous(float dt)
    {
        _fireTimeElapsed += dt;
        fireTimer -= dt;
        SpinBarrel(dt);

        if (fireTimer <= 0f)
        {
            FireOne();
            fireTimer = weaponData.fireRate > 0f ? 1f / weaponData.fireRate : 0.5f;
        }

        if (_fireTimeElapsed >= weaponData.fireTime)
        {
            _fireTimeElapsed = 0f;
            TriggerCooldown();
        }
    }

    void TickSingle(float dt)
    {
        fireTimer -= dt;
        SpinBarrel(dt); // runs every frame, not just when firing

        if (fireTimer > 0f) return;

        FireOne();
        fireTimer = weaponData.fireRate > 0f ? 1f / weaponData.fireRate : 0.5f;
        TriggerCooldown();
    }

    // ── Barrel spin ───────────────────────────────────────────────────────────

    void SpinBarrel(float dt)
    {
        if (barrelRoot == null)
        {
            Debug.LogWarning($"[{name}] barrelRoot not assigned — barrel won't spin.");
            return;
        }
        barrelRoot.Rotate(barrelSpeedDeg * dt, 0f, 0f, Space.Self);
    }

    // ── Firing ────────────────────────────────────────────────────────────────

    void FireOne()
    {
        Transform origin = muzzlePoint != null ? muzzlePoint : transform;
        SpawnBullet(origin.position, GetAimRotation(origin.position));
    }

    Quaternion GetAimRotation(Vector3 muzzlePos)
    {
        if (currentTarget == null)
            return muzzlePoint != null ? muzzlePoint.rotation : transform.rotation;

        Vector3 dir = GetTargetAimPoint(currentTarget) - muzzlePos;
        if (dir.sqrMagnitude < 0.0001f)
            return muzzlePoint != null ? muzzlePoint.rotation : transform.rotation;

        return Quaternion.LookRotation(dir.normalized);
    }

    Vector3 GetTargetAimPoint(Transform target)
    {
        var col = target.GetComponentInChildren<Collider>();
        if (col != null)
        {
            Bounds b = col.bounds;
            return new Vector3(b.center.x,
                               Mathf.Lerp(b.min.y, b.max.y, aimHeightFraction),
                               b.center.z);
        }
        return target.position;
    }
}