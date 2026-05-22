using System.Collections.Generic;
using UnityEngine;

public class FlamethrowerTurretBuilding : WeaponBuildingBase
{
    // ─────────────────────────────────────────────────────────────────────────
    #region Inspector Fields

    [Header("Muzzle")]
    public Transform muzzlePoint;

    [Header("Flame VFX")]
    [Tooltip("Particle system that is a child of the turret (ideally child of muzzlePoint). " +
             "Set Looping = true and Stop Action = None in the PS asset.")]
    public ParticleSystem flameParticles;

    [Header("Flame Cone")]
    [Range(5f, 60f)]
    public float coneHalfAngle = 20f;

    [Tooltip("Aim height fraction along the target's collider bounds (0 = bottom, 1 = top).")]
    [Range(0f, 1f)]
    public float aimHeightFraction = 0.5f;

    [Header("Burn DoT")]
    public bool applyBurn = true;

    [Min(0f)]
    public float burnDuration = 2f;

    [Min(0f)]
    public float burnDps = 3f;

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Private State

    float _fireTimeElapsed;
    bool _isSpraying;   // tracks current PS play state to avoid redundant calls

    readonly Dictionary<IDamageable, float> _burningTargets = new();

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region WeaponBuildingBase

    protected override void Start()
    {
        base.Start();
        StopFlame();   // make sure PS is off at spawn
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        StopFlame();
    }

    protected override void OnWeaponTick(float dt)
    {
        TickBurningTargets(dt);

        // ── Not firing conditions ─────────────────────────────────────────────
        if (!IsAimed || isOnCooldown)
        {
            StopFlame();
            return;
        }

        // ── Spraying ─────────────────────────────────────────────────────────
        PlayFlame();

        _fireTimeElapsed += dt;
        DamageTargetsInCone(dt);

        if (_fireTimeElapsed >= weaponData.fireTime)
        {
            _fireTimeElapsed = 0f;
            StopFlame();
            TriggerCooldown();
        }
    }

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Particle System Control

    void PlayFlame()
    {
        if (_isSpraying || flameParticles == null) return;
        flameParticles.Play();
        _isSpraying = true;
    }

    void StopFlame()
    {
        if (!_isSpraying || flameParticles == null) { _isSpraying = false; return; }
        flameParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        // StopEmitting lets existing particles finish their lifetime naturally
        // so the flame visually "dies out" rather than cutting off instantly.
        _isSpraying = false;
    }

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Cone Damage

    void DamageTargetsInCone(float dt)
    {
        if (weaponData == null) return;

        Vector3 origin = muzzlePoint != null ? muzzlePoint.position : transform.position;
        Vector3 forward = muzzlePoint != null ? muzzlePoint.forward : transform.forward;

        Collider[] hits = Physics.OverlapSphere(origin, weaponData.range, weaponData.targetLayer);

        foreach (var col in hits)
        {
            if (Vector3.Angle(forward, col.bounds.center - origin) > coneHalfAngle) continue;

            var damageable = col.GetComponentInParent<IDamageable>();
            if (damageable == null) continue;

            damageable.TakeDamage(weaponData.damage * dt);

            if (applyBurn && burnDuration > 0f)
                _burningTargets[damageable] = burnDuration;   // refresh timer on re-entry
        }
    }

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Burn DoT

    void TickBurningTargets(float dt)
    {
        if (!applyBurn || _burningTargets.Count == 0) return;

        var keys = new List<IDamageable>(_burningTargets.Keys);

        foreach (var target in keys)
        {
            // Catch destroyed Unity objects
            if (target is Object obj && obj == null)
            {
                _burningTargets.Remove(target);
                continue;
            }

            // Catch pooled (inactive) enemies  ← NEW
            if (target is MonoBehaviour mb && !mb.isActiveAndEnabled)
            {
                _burningTargets.Remove(target);
                continue;
            }

            float timeLeft = _burningTargets[target] - dt;

            if (timeLeft <= 0f)
            {
                _burningTargets.Remove(target);
                continue;
            }

            _burningTargets[target] = timeLeft;
            target.TakeDamage(burnDps * dt);
        }
    }

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Aim Helpers

    Quaternion GetAimRotation(Vector3 muzzlePos)
    {
        if (currentTarget == null)
            return muzzlePoint != null ? muzzlePoint.rotation : transform.rotation;

        Vector3 dir = GetTargetAimPoint(currentTarget) - muzzlePos;
        return dir.sqrMagnitude < 0.0001f
            ? (muzzlePoint != null ? muzzlePoint.rotation : transform.rotation)
            : Quaternion.LookRotation(dir.normalized);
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

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Gizmos

#if UNITY_EDITOR
    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();

        if (weaponData == null) return;

        Transform origin = muzzlePoint != null ? muzzlePoint : transform;
        DrawConeGizmo(origin.position, origin.forward, weaponData.range, coneHalfAngle);
    }

    static void DrawConeGizmo(Vector3 tip, Vector3 dir, float length, float halfAngle)
    {
        const int rays = 16;
        Gizmos.color = new Color(1f, 0.4f, 0f, 0.6f);

        Vector3 perp = Vector3.Cross(dir, Vector3.up).normalized;
        if (perp == Vector3.zero) perp = Vector3.right;

        Vector3 prevRim = Vector3.zero;
        for (int i = 0; i <= rays; i++)
        {
            float angle = i / (float)rays * 360f;
            Vector3 rimDir = Quaternion.AngleAxis(angle, dir) *
                               (Quaternion.AngleAxis(halfAngle, perp) * dir);
            Vector3 rimPoint = tip + rimDir * length;

            Gizmos.DrawLine(tip, rimPoint);
            if (i > 0) Gizmos.DrawLine(prevRim, rimPoint);
            prevRim = rimPoint;
        }
    }
#endif

    #endregion
}