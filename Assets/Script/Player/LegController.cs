using UnityEngine;
using DitzelGames.FastIK;

public class LegController : MonoBehaviour
{
    public enum StepState { Idle, Moving }

    [Header("References")]
    public StepTarget stepTarget;

    [Header("Fast IK")]
    public FastIKFabric fastIK;

    [Header("Footstep Effect")]
    public EffectDefinition footstepEffect;
    [Range(0.1f, 3f)] public float effectScale = 1f;
    public float minDropForEffect = 0.02f;

    [Header("Step Settings")]
    public float stepDistance = 0.4f;
    public float stepHeight = 0.2f;
    public float stepDuration = 0.2f;
    public AnimationCurve stepHeightCurve = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.5f, 1f),
        new Keyframe(1f, 0f));

    [Header("Foot Height")]
    [Tooltip("Y offset applied to the IK target above the grounded step target position. " +
             "Positive = higher, negative = lower. Adjustable at runtime.")]
    public float footHeightOffset = 0f;

    public bool IsStepping => _state == StepState.Moving;
    public Vector3 CurrentFootPosition => _currentPos;
    public Vector3 StepGoal => stepTarget != null
        ? stepTarget.PredictedPosition
        : transform.position;

    Vector3 _currentPos;
    Vector3 _fromPos;
    Vector3 _toPos;
    StepState _state = StepState.Idle;
    float _stepT = 0f;

    Transform _ikTarget;

    void Awake()
    {
        if (fastIK != null)
        {
            _ikTarget = fastIK.Target;

            // Auto-create a target transform if FastIKFabric doesn't have one assigned
            if (_ikTarget == null)
            {
                var go = new GameObject(gameObject.name + "_IKTarget");
                go.transform.SetParent(transform.parent);
                fastIK.Target = go.transform;
                _ikTarget = go.transform;
            }
        }
        else
        {
            Debug.LogWarning("[LegController] FastIKFabric not assigned.", this);
        }
    }

    void Start()
    {
        // Initialise foot position from the tip bone (last bone in the FastIK chain)
        Vector3 startPos = transform.position;

        if (fastIK != null && fastIK.transform != null)
            startPos = fastIK.transform.position; // tip is the GameObject FastIKFabric sits on

        _currentPos = _fromPos = _toPos = startPos;

        if (_ikTarget != null)
            _ikTarget.position = _currentPos;
    }

    void Update()
    {
        if (_state == StepState.Moving)
            AdvanceArc();

        // Apply foot height offset on top of the arc result
        if (_ikTarget != null)
        {
            Vector3 ikPos = _currentPos;
            ikPos.y += footHeightOffset;
            _ikTarget.position = ikPos;
        }
    }

    public void SetBlocked(bool blocked) { }

    public void ForceStep()
    {
        if (stepTarget == null || _state == StepState.Moving) return;
        BeginStep();
    }

    void BeginStep()
    {
        _fromPos = _currentPos;
        _toPos = stepTarget.PredictedPosition;
        _stepT = 0f;
        _state = StepState.Moving;
    }

    void AdvanceArc()
    {
        _stepT = Mathf.Clamp01(_stepT + Time.deltaTime / stepDuration);
        _currentPos = Vector3.Lerp(_fromPos, _toPos, _stepT);
        _currentPos.y += stepHeightCurve.Evaluate(_stepT) * stepHeight;

        if (_stepT >= 1f)
        {
            _currentPos = _toPos;
            _state = StepState.Idle;
            OnFootLanded();
        }
    }

    void OnFootLanded()
    {
        if (footstepEffect?.sound != null)
            AudioSource.PlayClipAtPoint(footstepEffect.sound, _currentPos, footstepEffect.volume);

        if (footstepEffect != null)
        {
            Vector3 normal = stepTarget != null ? stepTarget.GroundNormal : Vector3.up;
            EffectManager.Play(footstepEffect, _currentPos, normal, effectScale);
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (fastIK != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(fastIK.transform.position, 0.02f);
        }

        // Show grounded position
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(_currentPos, 0.03f);

        // Show lifted IK target when offset is active
        if (Mathf.Abs(footHeightOffset) > 0.001f)
        {
            Vector3 lifted = _currentPos + Vector3.up * footHeightOffset;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(lifted, 0.03f);
            Gizmos.DrawLine(_currentPos, lifted);
        }
    }
#endif
}