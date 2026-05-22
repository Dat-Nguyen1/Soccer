// IKLegStepper.cs
// Attach to each IK Target GO (Target_FL, Target_FR, etc.)
// Animation Rigging's Two Bone IK Constraint handles all bone math.
// This script only decides WHEN and WHERE the foot steps.

using UnityEngine;
using System.Collections;

public class IKLegStepper : MonoBehaviour
{
    [Header("Body reference")]
    [Tooltip("Hip bone of this leg — used to calculate drift")]
    [SerializeField] private Transform hipBone;

    [Header("Step settings")]
    [SerializeField] private float stepThreshold = 0.4f;
    [SerializeField] private float stepHeight = 0.18f;
    [SerializeField] private float stepSpeed = 6f;
    [SerializeField] private AnimationCurve stepCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Raycast")]
    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField] private float rayOriginHeight = 1.5f;

    [Header("Sync — optional")]
    [Tooltip("This leg will not step while the paired leg is stepping")]
    [SerializeField] private IKLegStepper pairedLeg;

    // ── Runtime ──────────────────────────────────────────────────────
    private Vector3 currentPos;
    private bool isStepping;

    public bool IsStepping => isStepping;

    // ── Init ─────────────────────────────────────────────────────────
    void Start()
    {
        currentPos = GetGroundedPosition();
        transform.position = currentPos;
    }

    // ── Every frame ───────────────────────────────────────────────────
    void Update()
    {
        if (isStepping) return;
        if (pairedLeg != null && pairedLeg.IsStepping) return;

        Vector3 desired = GetGroundedPosition();
        float drift = Vector3.Distance(currentPos, desired);

        if (drift > stepThreshold)
            StartCoroutine(DoStep(desired));
    }

    // ── Step coroutine ────────────────────────────────────────────────
    private IEnumerator DoStep(Vector3 newPos)
    {
        isStepping = true;
        Vector3 startPos = currentPos;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime * stepSpeed;
            float tClamped = Mathf.Clamp01(t);

            // AnimationCurve controls horizontal easing
            float ease = stepCurve.Evaluate(tClamped);

            // Sin arc for vertical lift
            float lift = Mathf.Sin(tClamped * Mathf.PI) * stepHeight;

            transform.position = Vector3.Lerp(startPos, newPos, ease)
                                + Vector3.up * lift;
            yield return null;
        }

        transform.position = newPos;
        currentPos = newPos;
        isStepping = false;
    }

    // ── Raycast ───────────────────────────────────────────────────────
    private Vector3 GetGroundedPosition()
    {
        Vector3 origin = (hipBone != null ? hipBone.position : transform.position)
                       + Vector3.up * rayOriginHeight;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
                            rayOriginHeight + 2f, groundMask))
            return hit.point;

        return origin + Vector3.down * (rayOriginHeight + 0.5f);
    }

    // ── Gizmos ────────────────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        Gizmos.color = isStepping ? Color.yellow : Color.green;
        Gizmos.DrawWireSphere(currentPos, 0.06f);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 0.04f);
    }
}