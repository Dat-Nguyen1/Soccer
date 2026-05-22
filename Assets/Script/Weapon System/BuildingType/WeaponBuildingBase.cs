using UnityEngine;

public abstract class WeaponBuildingBase : EquipmentBase, IBulletOwner
{
    #region Inspector Fields

    [Header("Identity")]
    public TurretData turretData;

    [Header("Weapon Config")]
    public WeaponData weaponData;

    [Header("Rotation Parts")]
    public Transform yawPart;
    public Transform pitchPart;

    [Header("Rotation Settings")]
    public float rotationSpeed = 120f;
    public float minPitch = -10f;
    public float maxPitch = 60f;
    public bool instantRotation = false;

    #endregion

    #region IBulletOwner

    public float Damage => weaponData != null ? weaponData.damage : 0f;
    public LayerMask TargetLayer => weaponData != null ? weaponData.targetLayer : default;

    #endregion

    #region Protected State

    protected Transform currentTarget;
    protected float fireTimer;
    protected int shotsFiredInBurst;
    protected bool isOnCooldown;
    protected float cooldownTimer;
    protected bool IsAimed { get; private set; }

    // Replaces WeaponManager.SetAllPaused — set by PlayerBuildingManager
    bool _paused;

    #endregion

    #region Unity Lifecycle

    protected override void Start()
    {
        base.Start();

        if (weaponData != null && weaponData.fireRate > 0f)
            fireTimer = 1f / weaponData.fireRate;

        // Register with PlayerBuildingManager instead of WeaponManager
        PlayerBuildingManager.Instance?.Register(this.GetComponent<EquipmentBase>());

        // Prewarm the bullet pool for this weapon
        if (weaponData?.bulletPrefab != null)
            PoolSystem.Instance?.Prewarm(weaponData.bulletPrefab.bulletPrefab, 20);
    }

    protected virtual void OnDestroy()
    {
        PlayerBuildingManager.Instance?.Unregister(this.GetComponent<EquipmentBase>());
    }

    #endregion

    #region Tick (called by PlayerBuildingManager)

    public void SetPaused(bool paused) => _paused = paused;

    protected override void OnTick(float dt)
    {
        if (_paused) return;
        if (!IsPlaced) { IsAimed = false; currentTarget = null; return; }

        TickCooldown(dt);
        currentTarget = FindNearestTarget();

        if (currentTarget == null) { IsAimed = false; return; }

        IsAimed = RotateTowardTarget(currentTarget, dt);
        OnWeaponTick(dt);
    }

    protected abstract void OnWeaponTick(float dt);

    #endregion

    #region Targeting

    protected Transform FindNearestTarget()
    {
        if (weaponData == null) return null;

        Collider[] hits = Physics.OverlapSphere(
            transform.position, weaponData.range, weaponData.targetLayer);

        float bestSq = float.PositiveInfinity;
        Transform best = null;

        foreach (var h in hits)
        {
            float dSq = (h.transform.position - transform.position).sqrMagnitude;
            if (dSq < bestSq) { bestSq = dSq; best = h.transform; }
        }

        return best;
    }

    #endregion

    #region Rotation

    bool RotateTowardTarget(Transform target, float dt)
    {
        Vector3 toTarget = target.position - transform.position;
        float step = instantRotation ? float.MaxValue : rotationSpeed * dt;
        bool yawDone = true;
        bool pitchDone = true;

        if (yawPart != null)
        {
            Vector3 flatDir = Vector3.ProjectOnPlane(toTarget, transform.up);
            if (flatDir != Vector3.zero)
            {
                Quaternion targetYaw = Quaternion.LookRotation(flatDir, transform.up);
                Quaternion newYaw = Quaternion.RotateTowards(yawPart.rotation, targetYaw, step);
                yawPart.rotation = newYaw;
                yawDone = Quaternion.Angle(newYaw, targetYaw) < 1f;
            }
        }

        if (pitchPart != null)
        {
            Transform pivotSpace = yawPart != null ? yawPart : transform;
            Vector3 localDir = pivotSpace.InverseTransformDirection(toTarget.normalized);
            float desiredPitch = -Mathf.Atan2(localDir.y, localDir.z) * Mathf.Rad2Deg;
            desiredPitch = Mathf.Clamp(desiredPitch, minPitch, maxPitch);

            float currentPitch = pitchPart.localEulerAngles.x;
            if (currentPitch > 180f) currentPitch -= 360f;

            float newPitch = Mathf.MoveTowards(currentPitch, desiredPitch, step);
            pitchPart.localEulerAngles = new Vector3(newPitch, 0f, 0f);
            pitchDone = Mathf.Abs(newPitch - desiredPitch) < 1f;
        }

        return yawDone && pitchDone;
    }

    #endregion

    #region Burst / Cooldown

    protected void TriggerCooldown()
    {
        if (weaponData == null) return;
        isOnCooldown = true;
        cooldownTimer = weaponData.cooldownDuration;
        shotsFiredInBurst = 0;
    }

    void TickCooldown(float dt)
    {
        if (!isOnCooldown) return;
        cooldownTimer -= dt;
        if (cooldownTimer <= 0f) { isOnCooldown = false; cooldownTimer = 0f; }
    }

    #endregion

    #region Bullet Spawning

    /// <summary>
    /// Fetches a bullet from PoolSystem and initialises it.
    /// Replaces the old WeaponManager.GetPool(this).Get(...) pattern.
    /// </summary>
    protected BulletBase SpawnBullet(Vector3 spawnPos, Quaternion rotation)
    {
        if (weaponData?.bulletPrefab == null)
        {
            Debug.LogError($"[{name}] weaponData.bulletPrefab is null — cannot spawn bullet.");
            return null;
        }

        var bullet = PoolSystem.Instance?.Get<BulletBase>(
            weaponData.bulletPrefab.bulletPrefab, spawnPos, rotation);

        bullet?.Init(this);
        return bullet;
    }

    #endregion

    #region Slot Callbacks

    public override void OnSnappedToSlot(PlacementSlot slot)
    {
        base.OnSnappedToSlot(slot);
        PlayerStatsManager.Instance?.RefreshEnergyUI();
    }

    public override void OnRemovedFromSlot()
    {
        base.OnRemovedFromSlot();
        PlayerStatsManager.Instance?.RefreshEnergyUI();
    }

    #endregion

#if UNITY_EDITOR
    protected virtual void OnDrawGizmosSelected()
    {
        if (weaponData == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, weaponData.range);

        if (pitchPart == null) return;
        Gizmos.color = new Color(0f, 1f, 1f, 0.4f);
        DrawArc(pitchPart.position, transform.right, transform.forward, minPitch, maxPitch, 1.2f);
    }

    void DrawArc(Vector3 center, Vector3 axis, Vector3 from,
                 float minAngle, float maxAngle, float radius)
    {
        const int steps = 20;
        Vector3 prev = center + Quaternion.AngleAxis(minAngle, axis) * from * radius;
        for (int i = 1; i <= steps; i++)
        {
            float t = Mathf.Lerp(minAngle, maxAngle, i / (float)steps);
            Vector3 next = center + Quaternion.AngleAxis(t, axis) * from * radius;
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
#endif
}