using UnityEngine;
using System.Collections.Generic;

public class MultiBoneIK : MonoBehaviour
{
    [Header("Bone Chain (Root → Tip, top to bottom)")]
    public List<Transform> bones = new List<Transform>();

    [Header("Target & Hint")]
    public Transform target;
    public Transform hint;

    [Header("Solver Settings")]
    [Range(1, 30)] public int iterations = 10;
    [Range(0, 0.01f)] public float tolerance = 0.001f;

    [Header("Weights")]
    [Range(0f, 1f)] public float positionWeight = 1f;
    [Range(0f, 1f)] public float rotationWeight = 1f;
    [Range(0f, 1f)] public float hintWeight = 1f;
    [Range(0f, 1f)] public float weight = 1f;

    private float[] lengths;
    private float totalLength;
    private Quaternion[] bindLocalRotations;
    private Vector3[] positions;

    void Start() => BakeBind();

    void BakeBind()
    {
        if (bones == null || bones.Count < 2) return;

        int count = bones.Count;
        lengths = new float[count - 1];
        bindLocalRotations = new Quaternion[count];
        positions = new Vector3[count];
        totalLength = 0f;

        for (int i = 0; i < count; i++)
            bindLocalRotations[i] = bones[i].localRotation;

        for (int i = 0; i < count - 1; i++)
        {
            lengths[i] = Vector3.Distance(bones[i].position, bones[i + 1].position);
            totalLength += lengths[i];
        }
    }

    void LateUpdate()
    {
        if (weight <= 0f || bones == null || bones.Count < 2 || target == null) return;
        if (lengths == null || lengths.Length != bones.Count - 1) BakeBind();
        Solve();
    }

    void Solve()
    {
        int count = bones.Count;

        // ── 1. restore bind pose ──────────────────────────────────────────
        for (int i = 0; i < count; i++)
            bones[i].localRotation = bindLocalRotations[i];

        // ── 2. rotate bone[0] so its Y axis always points at the target ───
        // All other bones are children and ride along for free.
        Vector3 toTarget = (target.position - bones[0].position).normalized;
        Quaternion aimRot = Quaternion.FromToRotation(bones[0].up, toTarget) * bones[0].rotation;
        bones[0].rotation = Quaternion.Slerp(bones[0].rotation, aimRot, weight);

        // ── 3. snapshot world positions AFTER bone[0] has rotated ─────────
        // bone[0] is fixed at its world position.
        // bone[1..n] positions are now driven by the bone[0] rotation.
        for (int i = 0; i < count; i++)
            positions[i] = bones[i].position;

        Vector3 rootPos = positions[1]; // FABRIK root is bone[1], bone[0] already solved
        Vector3 targetPos = Vector3.Lerp(positions[count - 1],
                                          target.position,
                                          positionWeight * weight);

        // Only run FABRIK if there are 3+ bones (bone[1] onward needs solving)
        if (count > 2)
        {
            // total length of the sub-chain from bone[1] to tip
            float subLength = 0f;
            for (int i = 1; i < count - 1; i++)
                subLength += lengths[i];

            // ── 4. FABRIK on bone[1] → tip ────────────────────────────────
            if (Vector3.Distance(rootPos, targetPos) >= subLength)
            {
                Vector3 dir = (targetPos - rootPos).normalized;
                for (int i = 2; i < count; i++)
                    positions[i] = positions[i - 1] + dir * lengths[i - 1];
            }
            else
            {
                for (int iter = 0; iter < iterations; iter++)
                {
                    // backward pass
                    positions[count - 1] = targetPos;
                    for (int i = count - 2; i >= 1; i--)
                    {
                        Vector3 d = (positions[i] - positions[i + 1]).normalized;
                        positions[i] = positions[i + 1] + d * lengths[i];
                    }

                    // forward pass — bone[1] is pinned to where bone[0] put it
                    positions[1] = rootPos;
                    for (int i = 2; i < count; i++)
                    {
                        Vector3 d = (positions[i] - positions[i - 1]).normalized;
                        positions[i] = positions[i - 1] + d * lengths[i - 1];
                    }

                    if (Vector3.Distance(positions[count - 1], targetPos) < tolerance)
                        break;
                }
            }

            // ── 5. pole hint ──────────────────────────────────────────────
            if (hint != null && hintWeight * weight > 0f)
                ApplyHint();

            // ── 6. apply rotations to bone[1] → second-to-last ───────────
            // Each bone's Y axis points toward the next solved position.
            // Read child position BEFORE rotating so currentDir is clean,
            // then let Unity cascade the rotation down the hierarchy.
            for (int i = 1; i < count - 1; i++)
            {
                Vector3 currentDir = (bones[i + 1].position - bones[i].position).normalized;
                Vector3 solvedDir = (positions[i + 1] - positions[i]).normalized;

                if (currentDir.sqrMagnitude < Mathf.Epsilon ||
                    solvedDir.sqrMagnitude < Mathf.Epsilon) continue;

                Quaternion delta = Quaternion.FromToRotation(currentDir, solvedDir);
                bones[i].rotation = delta * bones[i].rotation;
            }
        }

        // ── 7. tip rotation ───────────────────────────────────────────────
        if (rotationWeight * weight > 0f)
        {
            bones[count - 1].rotation = Quaternion.Slerp(
                bones[count - 1].rotation,
                target.rotation,
                rotationWeight * weight
            );
        }
    }

    void ApplyHint()
    {
        float hw = hintWeight * weight;

        for (int i = 2; i < bones.Count - 1; i++)
        {
            Vector3 chainDir = (positions[i + 1] - positions[i - 1]).normalized;
            Vector3 toJoint = Vector3.ProjectOnPlane(positions[i] - positions[i - 1], chainDir);
            Vector3 toPole = Vector3.ProjectOnPlane(hint.position - positions[i - 1], chainDir);

            if (toJoint.sqrMagnitude < Mathf.Epsilon ||
                toPole.sqrMagnitude < Mathf.Epsilon) continue;

            float angle = Vector3.SignedAngle(toJoint, toPole, chainDir) * hw;
            Quaternion rot = Quaternion.AngleAxis(angle, chainDir);

            for (int j = i; j < bones.Count; j++)
                positions[j] = rot * (positions[j] - positions[i - 1]) + positions[i - 1];
        }
    }

    public void SetActive(bool on) => weight = on ? 1f : 0f;
    public void RebakeBind() => BakeBind();

    void OnDrawGizmosSelected()
    {
        if (bones == null) return;
        for (int i = 0; i < bones.Count; i++)
        {
            if (bones[i] == null) continue;
            bool isTip = i == bones.Count - 1;
            Gizmos.color = isTip ? Color.yellow : Color.cyan;
            Gizmos.DrawWireSphere(bones[i].position, isTip ? 0.07f : 0.04f);
            if (i < bones.Count - 1 && bones[i + 1] != null)
            {
                Gizmos.color = Color.white;
                Gizmos.DrawLine(bones[i].position, bones[i + 1].position);
            }
        }
        if (target != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(target.position, 0.07f);
            Gizmos.DrawLine(bones[bones.Count - 1].position, target.position);
        }
        if (hint != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(hint.position, 0.05f);
        }
    }
}