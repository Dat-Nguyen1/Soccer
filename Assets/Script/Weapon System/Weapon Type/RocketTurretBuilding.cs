using UnityEngine;

public class RocketTurretBuilding : WeaponBuildingBase
{
    [Header("Muzzle")]
    public Transform muzzlePoint;

    protected override void Start()
    {
        base.Start();
    }

    protected override void OnWeaponTick(float dt)
    {
        if (!IsAimed) return;
        if (isOnCooldown) return;

        fireTimer -= dt;
        if (fireTimer > 0f) return;

        FireOne();
        fireTimer = weaponData.fireRate > 0f ? 1f / weaponData.fireRate : 0.5f;
        TriggerCooldown();
    }

    void FireOne()
    {
        if (currentTarget == null) return;
        Transform origin = muzzlePoint != null ? muzzlePoint : transform;
        SpawnRocket(origin.position, origin.rotation, currentTarget.position);
    }

    void SpawnRocket(Vector3 pos, Quaternion rot, Vector3 targetPos)
    {
        var bullet = SpawnBullet(pos, rot);
        if (bullet == null) return;

        if (bullet is RocketBullet rocket)
            rocket.SetTarget(targetPos);
    }
}