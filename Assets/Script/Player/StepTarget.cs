using UnityEngine;

[RequireComponent(typeof(GroundDetector))]
public class StepTarget : MonoBehaviour
{
    [Header("Rest Offset (local to parent)")]
    [Tooltip("Where the foot rests relative to the parent bone, in local space.")]
    public Vector3 localOffset = new Vector3(0f, 0f, 0f);

    [Header("Prediction")]
    [Range(0f, 1f)]
    public float predictionTime = 0.35f;

    public Vector3 GroundedPosition => _groundedPos;
    public Vector3 GroundNormal => _groundDetector.GroundNormal;
    public Vector3 PredictedPosition => _predictedPosition;

    GroundDetector _groundDetector;
    Transform _body;
    Transform _parent;

    Vector3 _groundedPos;
    Vector3 _predictedPosition;
    Vector3 _smoothedVelocity;
    Vector3 _velRef;
    Vector3 _prevBodyPos;

    void Awake()
    {
        _groundDetector = GetComponent<GroundDetector>();
        _parent = transform.parent;
        _body = transform.root;
    }

    void Start()
    {
        _prevBodyPos = _body != null ? _body.position : transform.position;

        // Snap to ground immediately on start — no floating on first frame
        Vector3 worldGoal = GetWorldGoal();
        _groundDetector.UpdateGroundPosition(worldGoal);
        _groundedPos = _groundDetector.GroundedPosition;
        _predictedPosition = _groundedPos;

        // Place the transform itself on the ground so the gizmo/debug is accurate
        transform.position = _groundedPos;
    }

    void LateUpdate()
    {
        UpdateVelocity();

        Vector3 worldGoal = GetWorldGoal();
        _groundDetector.UpdateGroundPosition(worldGoal);
        _groundedPos = _groundDetector.GroundedPosition;

        UpdatePrediction();

        // Keep the transform on the ground (purely cosmetic / debug aid)
        transform.position = _groundedPos;
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    /// World position where the foot should ideally rest,
    /// derived entirely from the parent bone — transform.position is never used.
    Vector3 GetWorldGoal()
    {
        Vector3 goal = _parent != null
            ? _parent.TransformPoint(localOffset)
            : (_body != null ? _body.position : Vector3.zero)
              + (_body != null ? _body.TransformVector(localOffset) : localOffset);

        // Always cast from above — terrain height is irrelevant here
        goal.y = _body != null
            ? _body.position.y + _groundDetector.raycastHeight
            : goal.y + _groundDetector.raycastHeight;

        return goal;
    }

    void UpdateVelocity()
    {
        if (_body == null) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 raw = (_body.position - _prevBodyPos) / dt;
        _prevBodyPos = _body.position;
        _smoothedVelocity = Vector3.SmoothDamp(
            _smoothedVelocity, raw, ref _velRef, 0.08f);
    }

    void UpdatePrediction()
    {
        Vector3 predicted = _groundedPos + _smoothedVelocity * predictionTime;

        // Snap prediction back to terrain
        Vector3 origin = predicted + Vector3.up * _groundDetector.raycastHeight;
        float total = _groundDetector.raycastHeight + _groundDetector.raycastDistance;

        _predictedPosition = Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
                                             total, _groundDetector.groundMask)
            ? hit.point
            : predicted;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        // Show where the world goal is (above ground) and where it snaps to
        Vector3 goal = Application.isPlaying
            ? GetWorldGoal()
            : (transform.parent != null
                ? transform.parent.TransformPoint(localOffset)
                : transform.position);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(goal, 0.04f);          // ideal position (may be in air)

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(_groundedPos, 0.04f);  // snapped to ground
        Gizmos.DrawLine(goal, _groundedPos);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(_predictedPosition, 0.03f); // predicted step landing
    }
#endif
}