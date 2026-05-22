using UnityEngine;

/// <summary>
/// BodyKinematics — component, one instance on the robot root.
///
/// Single responsibility: track and expose smoothed body velocity,
/// angular velocity, and distance traveled — all in LOCAL space so
/// rotation does not corrupt translational readings.
///
/// Consumed by:
///   BodyController  — gait cycle advancement, angular suppression
///   StepTarget      — foot prediction (via PredictedFootOffset)
/// </summary>
public class BodyKinematics : MonoBehaviour
{
    [Header("Smoothing")]
    [Tooltip("Time constant for velocity smoothing (seconds). " +
             "Higher = more stable but slower to react.")]
    public float velSmoothTime = 0.12f;

    [Header("Prediction")]
    [Tooltip("Seconds ahead to project linear prediction for foot placement.")]
    [Range(0f, 0.5f)]
    public float velPredictTime = 0.18f;

    [Tooltip("Seconds ahead to project angular prediction for foot placement.")]
    [Range(0f, 0.5f)]
    public float angularPredictTime = 0.12f;

    // ── Public read-only ──────────────────────────────────────────────────────

    /// <summary>Smoothed body velocity in LOCAL space (rotation-immune).</summary>
    public Vector3 LocalVelocity => _localVelocity;

    /// <summary>Smoothed body velocity in WORLD space.</summary>
    public Vector3 WorldVelocity => transform.TransformDirection(_localVelocity);

    /// <summary>Smoothed yaw angular velocity in degrees/second.</summary>
    public float AngularVelocity => _angularVelocity;

    /// <summary>
    /// Total distance traveled (world units). Monotonically increasing.
    /// Driven by smoothed local velocity magnitude — rotation-immune.
    /// Used by BodyController as the gait cycle clock.
    /// </summary>
    public float DistanceTraveled => _distanceTraveled;

    /// <summary>
    /// World-space offset representing where the body will be
    /// <see cref="velPredictTime"/> seconds from now.
    /// Added to foot targets in StepTarget to get predicted landing position.
    /// </summary>
    public Vector3 PredictedOffset()
    {
        Vector3 linear = WorldVelocity * velPredictTime;
        Quaternion yawRot = Quaternion.AngleAxis(
            _angularVelocity * angularPredictTime, transform.up);
        return yawRot * linear;
    }

    // ── Private state ─────────────────────────────────────────────────────────

    Vector3 _prevPos;
    Vector3 _localVelocity;
    Vector3 _velRef;

    float _prevYaw;
    float _angularVelocity;
    float _angVelRef;

    float _distanceTraveled;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    void Awake()
    {
        _prevPos = transform.position;
        _prevYaw = transform.eulerAngles.y;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // ── Linear velocity ───────────────────────────────────────────────
        Vector3 rawWorld = (transform.position - _prevPos) / dt;
        _prevPos = transform.position;

        // Convert to local space — strips out velocity artifacts from rotation
        Vector3 rawLocal = transform.InverseTransformDirection(rawWorld);
        _localVelocity = Vector3.SmoothDamp(
            _localVelocity, rawLocal, ref _velRef, velSmoothTime);

        // Distance uses smoothed magnitude — single-frame spikes don't spike the cycle
        _distanceTraveled += _localVelocity.magnitude * dt;

        // ── Angular velocity ──────────────────────────────────────────────
        float yaw = transform.eulerAngles.y;
        float rawAng = Mathf.DeltaAngle(_prevYaw, yaw) / dt;
        _prevYaw = yaw;
        _angularVelocity = Mathf.SmoothDamp(
            _angularVelocity, rawAng, ref _angVelRef, velSmoothTime);
    }
}