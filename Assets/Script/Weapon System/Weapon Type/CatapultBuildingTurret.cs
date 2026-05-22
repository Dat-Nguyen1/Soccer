using UnityEngine;

public class CatapultBuildingTurret : WeaponBuildingBase
{
    [Header("Muzzle")]
    public Transform muzzlePoint;

    [Header("Catapult Arm")]
    [Tooltip("The transform that rotates on Z when firing (the arm/bucket).")]
    public Transform armTransform;
    [Tooltip("How many degrees forward the arm kicks on fire.")]
    public float kickAngle = 90f;
    [Tooltip("How fast the arm kicks forward (degrees per second).")]
    public float kickSpeed = 600f;
    [Tooltip("How fast the arm springs back to rest (degrees per second).")]
    public float returnSpeed = 180f;

    // ── Arm animation state ───────────────────────────────────────────────────
    enum ArmState { Idle, Kicking, Returning }
    ArmState _armState = ArmState.Idle;
    float _currentAngle;   // current Z offset from rest (degrees)

    // ── Unity ─────────────────────────────────────────────────────────────────
    protected override void Start()
    {
        base.Start();
        _currentAngle = 0f;
    }

    void Update()
    {
        AnimateArm(Time.deltaTime);
    }

    // ── WeaponBuildingBase ────────────────────────────────────────────────────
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

    // ── Fire ──────────────────────────────────────────────────────────────────
    void FireOne()
    {
        if (currentTarget == null) return;

        Transform origin = muzzlePoint != null ? muzzlePoint : transform;
        SpawnProjectile(origin.position, origin.rotation, currentTarget.position);
        TriggerKick();
    }

    void SpawnProjectile(Vector3 pos, Quaternion rot, Vector3 targetPos)
    {
        var bullet = SpawnBullet(pos, rot);
        if (bullet == null) return;
        if (bullet is RocketBullet rocket)
            rocket.SetTarget(targetPos);
    }

    // ── Arm animation ─────────────────────────────────────────────────────────
    void TriggerKick()
    {
        // Always restart the kick even if mid-return
        _armState = ArmState.Kicking;
    }

    void AnimateArm(float dt)
    {
        if (armTransform == null || _armState == ArmState.Idle) return;

        switch (_armState)
        {
            case ArmState.Kicking:
                _currentAngle += kickSpeed * dt;
                if (_currentAngle >= kickAngle)
                {
                    _currentAngle = kickAngle;
                    _armState = ArmState.Returning;
                }
                break;

            case ArmState.Returning:
                _currentAngle -= returnSpeed * dt;
                if (_currentAngle <= 0f)
                {
                    _currentAngle = 0f;
                    _armState = ArmState.Idle;
                }
                break;
        }

        ApplyArmRotation();
    }

    void ApplyArmRotation()
    {
        // Preserve any existing X/Y rotation on the arm, only drive Z
        Vector3 euler = armTransform.localEulerAngles;
        euler.z = _currentAngle;
        armTransform.localEulerAngles = euler;
    }
}