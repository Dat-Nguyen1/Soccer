using UnityEngine;
using System.Collections;

public class FABRIKLeg : MonoBehaviour
{
    // ── Bone chain ────────────────────────────────────────────────────
    [System.Serializable]
    public class BoneEntry
    {
        public Transform bone;
        public enum Axis { Free, Horizontal, Vertical }
        public Axis axis = Axis.Free;
    }

    [Header("Bone chain — Hip, Upper, Lower, Foot (parent → child order)")]
    public BoneEntry[] bones;           // [0]=Hip [1]=Upper [2]=Lower [3]=Foot

    [Header("IK targets")]
    public Transform footTarget;        // moved by GroundCaster each frame
    public Transform poleTarget;        // controls knee bend direction

    [Header("Step settings")]
    public float stepDistance = 0.35f;
    public float stepHeight = 0.18f;
    public float stepDuration = 0.18f;
    public AnimationCurve stepCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Pairing")]
    public FABRIKLeg oppositeLeg;       // diagonal mate — steps at same time
    public FABRIKLeg adjacentLeg;       // same-side — wait for it before stepping

    [Header("Raycast")]
    public LayerMask groundMask = ~0;
    public float rayHeight = 1.5f;

    // ── Runtime ──────────────────────────────────────────────────────
    public bool IsStepping { get; private set; }
    public Vector3 CurrentFootPosition => footTarget != null
                                           ? footTarget.position
                                           : transform.position;

    private float[] _segLengths;
    private Quaternion[] _restPose;

    // ── Init ─────────────────────────────────────────────────────────
    void Start()
    {
        if (bones == null || bones.Length < 2)
        {
            Debug.LogError($"[FABRIKLeg] '{name}': need at least 2 bones.");
            enabled = false; return;
        }

        // Snapshot rest rotations — reset to these before every solve
        _restPose = new Quaternion[bones.Length];
        _segLengths = new float[bones.Length - 1];

        for (int i = 0; i < bones.Length; i++)
            _restPose[i] = bones[i].bone.localRotation;

        for (int i = 0; i < _segLengths.Length; i++)
            _segLengths[i] = Vector3.Distance(
                bones[i].bone.position, bones[i + 1].bone.position);

        // Auto-create footTarget if not assigned
        if (footTarget == null)
        {
            var go = new GameObject("FootTarget_" + name);
            go.transform.SetParent(transform.root, worldPositionStays: true);
            footTarget = go.transform;
        }

        // Auto-create poleTarget if not assigned
        if (poleTarget == null)
            poleTarget = BuildPoleTarget();

        footTarget.position = GetGroundedPosition();
    }

    // ── Per-frame ─────────────────────────────────────────────────────
    void LateUpdate()
    {
        // 1. Reset all bones to rest pose before solving (prevents drift)
        for (int i = 0; i < bones.Length; i++)
            bones[i].bone.localRotation = _restPose[i];

        // 2. Solve the bone chain toward footTarget
        SolveIK();

        // 3. Check if we need to take a step
        if (!IsStepping && !(adjacentLeg != null && adjacentLeg.IsStepping))
        {
            Vector3 desired = GetGroundedPosition();
            if (Vector3.Distance(footTarget.position, desired) > stepDistance)
            {
                StartCoroutine(DoStep(desired));

                // Trigger diagonal partner simultaneously
                if (oppositeLeg != null && !oppositeLeg.IsStepping)
                    oppositeLeg.StartCoroutine(
                        oppositeLeg.DoStep(oppositeLeg.GetGroundedPosition()));
            }
        }
    }

    // ── IK Solver ─────────────────────────────────────────────────────
    // 4-bone chain: hip swivels horizontally, then upper+lower solve
    // analytically with law of cosines, then foot aligns to ground.
    void SolveIK()
    {
        // Index shortcuts
        Transform hip = bones[0].bone;
        Transform upper = bones[1].bone;
        Transform lower = bones[2].bone;
        Transform foot = bones[3].bone;
        Vector3 target = footTarget.position;

        // ── Step 1: Hip horizontal swivel ─────────────────────────────
        // Rotate hip around world Y so it faces the target — same as
        // Godot's _basis_from_normal approach but per-leg
        Vector3 toTarget = target - hip.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude > 0.0001f)
        {
            Vector3 fwd = hip.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.0001f)
            {
                float yaw = Vector3.SignedAngle(fwd.normalized, toTarget.normalized, Vector3.up);
                hip.Rotate(Vector3.up, yaw, Space.World);
            }
        }

        // ── Step 2: Two-bone analytic solve (upper + lower → foot) ────
        // Law of cosines on the upper→lower→foot sub-chain
        float a = _segLengths[1];                      // upper length
        float b = _segLengths[2];                      // lower length
        float dist = Mathf.Clamp(
            Vector3.Distance(upper.position, target),
            Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);

        float cosUpper = (a * a + dist * dist - b * b) / (2f * a * dist);
        float angUpper = Mathf.Acos(Mathf.Clamp(cosUpper, -1f, 1f)) * Mathf.Rad2Deg;

        float cosLower = (a * a + b * b - dist * dist) / (2f * a * b);
        float angLower = Mathf.Acos(Mathf.Clamp(cosLower, -1f, 1f)) * Mathf.Rad2Deg;

        // Pole vector — which side the knee bends toward
        Vector3 toTgt = (target - upper.position).normalized;
        Vector3 poleSrc = poleTarget != null ? poleTarget.position : upper.position + transform.forward;
        Vector3 poleDir = poleSrc - upper.position;
        poleDir = (poleDir - Vector3.Dot(poleDir, toTgt) * toTgt).normalized;
        if (poleDir.sqrMagnitude < 0.0001f) poleDir = transform.up;

        Vector3 axis = Vector3.Cross(toTgt, poleDir).normalized;
        if (axis.sqrMagnitude < 0.0001f) axis = transform.right;

        // Rotate upper bone (pitch toward target, bent by angUpper)
        upper.rotation = Quaternion.LookRotation(
            Quaternion.AngleAxis(angUpper, axis) * toTgt, axis);

        // Rotate lower bone (knee bend)
        Vector3 lowerDir = (lower.position - upper.position).normalized;
        lower.rotation = Quaternion.LookRotation(
            Quaternion.AngleAxis(-(180f - angLower), axis) * lowerDir, axis);

        // ── Step 3: Align foot to ground normal ───────────────────────
        Vector3 groundNormal = GetGroundNormal();
        foot.rotation = Quaternion.FromToRotation(foot.up, groundNormal) * foot.rotation;
    }

    // ── Step coroutine ────────────────────────────────────────────────
    public IEnumerator DoStep(Vector3 targetPos)
    {
        IsStepping = true;
        Vector3 startPos = footTarget.position;
        float elapsed = 0f;

        while (elapsed < stepDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / stepDuration);
            float lift = Mathf.Sin(t * Mathf.PI) * stepHeight;
            footTarget.position = Vector3.Lerp(startPos, targetPos, stepCurve.Evaluate(t))
                                + Vector3.up * lift;
            yield return null;
        }

        footTarget.position = targetPos;
        IsStepping = false;
    }

    // ── Ground helpers ────────────────────────────────────────────────
    public Vector3 GetGroundedPosition()
    {
        Vector3 origin = transform.position + Vector3.up * rayHeight;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
                            rayHeight + 2f, groundMask))
            return hit.point;
        return transform.position + Vector3.down * 0.5f;
    }

    Vector3 GetGroundNormal()
    {
        Vector3 origin = transform.position + Vector3.up * rayHeight;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
                            rayHeight + 2f, groundMask))
            return hit.normal;
        return Vector3.up;
    }

    // ── Auto pole target ──────────────────────────────────────────────
    Transform BuildPoleTarget()
    {
        var go = new GameObject("PoleTarget_" + name);
        go.transform.SetParent(transform.root, worldPositionStays: true);

        // Place it in the natural knee-forward direction
        if (bones.Length > 1 && bones[1].bone != null)
        {
            Vector3 knee = bones[1].bone.position;
            Vector3 midLine = bones.Length > 3
                ? (bones[0].bone.position + bones[3].bone.position) * 0.5f
                : bones[0].bone.position;
            Vector3 outDir = (knee - midLine).normalized;
            if (outDir.sqrMagnitude < 0.001f) outDir = transform.forward;
            go.transform.position = knee + outDir * 0.5f;
        }
        return go.transform;
    }

    // ── Gizmos ────────────────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        if (footTarget != null)
        {
            Gizmos.color = IsStepping ? Color.yellow : Color.green;
            Gizmos.DrawWireSphere(footTarget.position, 0.07f);
        }

        if (bones == null) return;
        for (int i = 0; i < bones.Length - 1; i++)
        {
            if (bones[i].bone == null || bones[i + 1].bone == null) continue;
            Gizmos.color = (i == bones.Length - 2) ? Color.red : Color.cyan;
            Gizmos.DrawLine(bones[i].bone.position, bones[i + 1].bone.position);
            Gizmos.DrawWireSphere(bones[i].bone.position, 0.03f);
        }

        if (poleTarget != null && bones.Length > 1 && bones[1].bone != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(bones[1].bone.position, poleTarget.position);
            Gizmos.DrawWireSphere(poleTarget.position, 0.04f);
        }
    }
}