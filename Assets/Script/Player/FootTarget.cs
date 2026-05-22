using UnityEngine;

/// <summary>
/// FootTarget — add to the SAME GameObject as MultiBoneIK (e.g. FrontRightLeg).
///
/// Values (stepDistance, stepHeight, stepSpeed, stepCooldown) are pushed here
/// by PlayerIKController — you don't need to set them manually.
///
/// Only assign stepTarget in the inspector (this leg's own StepTarget).
/// </summary>
[RequireComponent(typeof(MultiBoneIK))]
public class FootTarget : MonoBehaviour
{
    [Header("Reference")]
    [Tooltip("This leg's own StepTarget GameObject.")]
    public StepTarget stepTarget;

    // Set by PlayerIKController — shown in inspector for inspection only
    [Header("Step Values  (driven by PlayerIKController)")]
    public float stepDistance = 0.4f;
    public float stepHeight = 0.2f;
    public float stepSpeed = 8f;
    public float stepCooldown = 0.1f;

    // ── public read-only ─────────────────────────────────────────────────────
    public bool IsStepping => _isStepping;
    public float StepProgress => _stepT;

    // ── private ──────────────────────────────────────────────────────────────
    MultiBoneIK _ik;
    Transform _tipBone;
    Vector3 _currentPos;
    Vector3 _fromPos;
    Vector3 _toPos;
    bool _isStepping;
    float _stepT;
    float _cooldownTimer;

    void Awake()
    {
        _ik = GetComponent<MultiBoneIK>();
        _ik.target = transform;
        _tipBone = _ik.bones[_ik.bones.Count - 1];
    }

    void Start()
    {
        _currentPos = _tipBone.position;
        _fromPos = _currentPos;
        _toPos = _currentPos;
        transform.position = _currentPos;
    }

    void Update()
    {
        if (stepTarget == null) return;

        _cooldownTimer -= Time.deltaTime;

        Vector3 goal = stepTarget.GroundedPosition;

        if (!_isStepping && _cooldownTimer <= 0f &&
            Vector3.Distance(_currentPos, goal) > stepDistance)
        {
            _isStepping = true;
            _stepT = 0f;
            _fromPos = _currentPos;
            _toPos = goal;
        }

        if (_isStepping)
        {
            _stepT += Time.deltaTime * stepSpeed;
            float t = Mathf.Clamp01(_stepT);

            _currentPos = Vector3.Lerp(_fromPos, _toPos, t);
            _currentPos.y += Mathf.Sin(t * Mathf.PI) * stepHeight;

            if (t >= 1f)
            {
                _isStepping = false;
                _currentPos = _toPos;
                _cooldownTimer = stepCooldown;
            }
        }

        transform.position = _currentPos;
    }

    public void SnapTo(Vector3 worldPos)
    {
        _currentPos = _fromPos = _toPos = worldPos;
        _isStepping = false;
        _stepT = 0f;
        transform.position = worldPos;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, 0.06f);

        if (stepTarget != null)
        {
            Vector3 goal = stepTarget.GroundedPosition;

            Gizmos.color = _isStepping ? Color.red : Color.gray;
            Gizmos.DrawLine(transform.position, goal);

            Gizmos.color = new Color(1f, 1f, 0f, 0.5f);
            int segs = 24;
            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.Deg2Rad * (360f / segs * i);
                float a1 = Mathf.Deg2Rad * (360f / segs * (i + 1));
                Vector3 p0 = goal + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * stepDistance;
                Vector3 p1 = goal + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * stepDistance;
                Gizmos.DrawLine(p0, p1);
            }
        }

        if (_isStepping)
        {
            Gizmos.color = Color.red;
            int segs = 16;
            for (int i = 0; i < segs; i++)
            {
                float t0 = (float)i / segs;
                float t1 = (float)(i + 1) / segs;
                Vector3 p0 = Vector3.Lerp(_fromPos, _toPos, t0); p0.y += Mathf.Sin(t0 * Mathf.PI) * stepHeight;
                Vector3 p1 = Vector3.Lerp(_fromPos, _toPos, t1); p1.y += Mathf.Sin(t1 * Mathf.PI) * stepHeight;
                Gizmos.DrawLine(p0, p1);
            }
        }
    }
}