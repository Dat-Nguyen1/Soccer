using UnityEngine;

/// <summary>
/// Drives bodyTarget with a spring/damper for jelly position AND rotation.
/// No Damped Transform needed — this script handles everything.
///
///  Root
///  ├── Body_Target   ← assign to bodyTarget, this script drives it
///  └── Body          ← manually follow Body_Target (or just use bodyTarget as the body)
///      ├── Head
///      ├── Abdomen
///      └── Leg_XX_Hip...
/// </summary>
public class BodySway : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("The transform this script drives — your Body bone or a Body_Target empty GO.")]
    public Transform bodyTarget;

    [Header("Height")]
    [Tooltip("Fixed height offset above the root. Adjust to set body tallness.")]
    public float rideHeight = 0.5f;

    [Header("Position Spring")]
    [Tooltip("How strongly the spring pulls back to rest. Higher = snappier.")]
    public float stiffness = 18f;
    [Tooltip("How fast oscillation dies. Lower = more jelly bounce. " +
             "No bounce ≈ 2 × sqrt(stiffness).")]
    public float damping = 6f;
    [Tooltip("How much acceleration pushes the offset. Higher = more lag.")]
    public float mass = 0.4f;
    [Tooltip("Max horizontal displacement in meters.")]
    public float maxOffset = 0.15f;

    [Header("Rotation Spring")]
    [Tooltip("How much the offset displacement tilts the body. Higher = more tilt.")]
    public float tiltAmount = 30f;
    [Tooltip("How strongly rotation springs back. Higher = snappier rotation.")]
    public float rotStiffness = 20f;
    [Tooltip("How fast rotation oscillation dies. Lower = more bounce.")]
    public float rotDamping = 7f;
    [Tooltip("Max tilt angle in degrees.")]
    public float maxTiltDeg = 25f;

    // position spring state — XZ only
    Vector3 _offset = Vector3.zero;
    Vector3 _velocity = Vector3.zero;

    // rotation spring state
    Vector3 _rotOffset = Vector3.zero;  // euler offset in degrees
    Vector3 _rotVelocity = Vector3.zero;

    // acceleration estimation
    Vector3 _prevPosition;
    Vector3 _prevVelocity;

    void Start()
    {
        _prevPosition = transform.position;
        _prevVelocity = Vector3.zero;

        if (bodyTarget == null)
            Debug.LogWarning("[BodySway] bodyTarget not assigned.", this);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || bodyTarget == null) return;

        // ── 1. Estimate world-space acceleration ──────────────────────────────
        Vector3 rootPos = transform.position;
        Vector3 curVel = (rootPos - _prevPosition) / dt;
        Vector3 accel = (curVel - _prevVelocity) / dt;

        _prevPosition = rootPos;
        _prevVelocity = curVel;

        // ── 2. Position spring — XZ only ──────────────────────────────────────
        Vector3 inertial = -accel * mass;
        inertial.y = 0f;

        Vector3 posSpring = -stiffness * _offset - damping * _velocity;
        _velocity += (posSpring + inertial) * dt;
        _offset += _velocity * dt;
        _offset.y = 0f;

        // clamp XZ magnitude
        float xzMag = new Vector2(_offset.x, _offset.z).magnitude;
        if (xzMag > maxOffset)
        {
            float scale = maxOffset / xzMag;
            _offset.x *= scale;
            _offset.z *= scale;
        }

        // ── 3. Rotation spring ────────────────────────────────────────────────
        // Convert XZ offset into local tilt angles:
        //   offset on Z axis → pitch (forward/back lean)
        //   offset on X axis → roll  (left/right lean)
        // Body leans INTO the direction of displacement (like a jelly blob)
        Vector3 localOffset = transform.InverseTransformDirection(_offset);

        float targetPitch = Mathf.Clamp(localOffset.z * tiltAmount, -maxTiltDeg, maxTiltDeg);
        float targetRoll = Mathf.Clamp(-localOffset.x * tiltAmount, -maxTiltDeg, maxTiltDeg);
        Vector3 targetRot = new Vector3(targetPitch, 0f, targetRoll);

        Vector3 rotSpring = -rotStiffness * _rotOffset - rotDamping * _rotVelocity;
        Vector3 rotInertial = targetRot - _rotOffset;   // drive toward target
        _rotVelocity += (rotSpring + rotInertial * rotStiffness) * dt;
        _rotOffset += _rotVelocity * dt;

        _rotOffset.x = Mathf.Clamp(_rotOffset.x, -maxTiltDeg, maxTiltDeg);
        _rotOffset.z = Mathf.Clamp(_rotOffset.z, -maxTiltDeg, maxTiltDeg);

        // ── 4. Apply to bodyTarget ────────────────────────────────────────────
        // Position: fixed height + XZ jiggle
        Vector3 restPos = rootPos;
        restPos.y = rootPos.y + rideHeight;
        bodyTarget.position = restPos + _offset;

        // Rotation: preserve root yaw, apply jiggle pitch/roll
        float yaw = transform.eulerAngles.y;
        bodyTarget.rotation = Quaternion.Euler(
            _rotOffset.x,
            yaw,
            _rotOffset.z
        );
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (bodyTarget == null) return;

        // Rest position
        Gizmos.color = Color.green;
        Vector3 rest = transform.position;
        rest.y += rideHeight;
        Gizmos.DrawWireSphere(rest, 0.04f);

        // Jiggled position
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(bodyTarget.position, 0.04f);
        Gizmos.DrawLine(rest, bodyTarget.position);
    }
#endif
}