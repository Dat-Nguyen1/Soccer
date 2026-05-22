// FootIK.cs — FABRIK with per-bone rotation axis constraint
using UnityEngine;
using System.Collections.Generic;

public class FootIK : MonoBehaviour
{
    public enum RotationAxis
    {
        Horizontal,   // Y axis only — swivel (hip)
        Vertical,     // X axis only — bend (upper/lower leg)
        Both          // unconstrained — (foot)
    }

    [System.Serializable]
    public class IKBone
    {
        public Transform bone;
        public RotationAxis axis = RotationAxis.Both;
    }

    [Header("Bone Chain (Root to Foot, top to bottom)")]
    public List<IKBone> bones = new List<IKBone>();

    [Header("Ground Target")]
    public Transform groundTarget;

    [Header("IK Settings")]
    public int iterations = 10;
    public float tolerance = 0.001f;

    [Header("Pole / Knee Hint")]
    public Transform pole;

    void LateUpdate()
    {
        if (bones == null || bones.Count < 2 || groundTarget == null) return;
        SolveFABRIK(groundTarget.position);
        if (pole != null) ApplyPole();
    }

    void SolveFABRIK(Vector3 targetPos)
    {
        int count = bones.Count;

        float[] lengths = new float[count - 1];
        float totalLength = 0f;
        for (int i = 0; i < count - 1; i++)
        {
            lengths[i] = Vector3.Distance(bones[i].bone.position, bones[i + 1].bone.position);
            totalLength += lengths[i];
        }

        Vector3[] positions = new Vector3[count];
        for (int i = 0; i < count; i++)
            positions[i] = bones[i].bone.position;

        Vector3 rootPos = positions[0];

        if (Vector3.Distance(rootPos, targetPos) >= totalLength)
        {
            Vector3 dir = (targetPos - rootPos).normalized;
            for (int i = 1; i < count; i++)
                positions[i] = positions[i - 1] + dir * lengths[i - 1];
        }
        else
        {
            for (int iter = 0; iter < iterations; iter++)
            {
                positions[count - 1] = targetPos;
                for (int i = count - 2; i >= 0; i--)
                {
                    Vector3 dir = (positions[i] - positions[i + 1]).normalized;
                    positions[i] = positions[i + 1] + dir * lengths[i];
                }

                positions[0] = rootPos;
                for (int i = 1; i < count; i++)
                {
                    Vector3 dir = (positions[i] - positions[i - 1]).normalized;
                    positions[i] = positions[i - 1] + dir * lengths[i - 1];
                }

                if (Vector3.Distance(positions[count - 1], targetPos) < tolerance)
                    break;
            }
        }

        // Apply rotations with axis constraints
        for (int i = 0; i < count - 1; i++)
        {
            Vector3 oldDir = bones[i + 1].bone.position - bones[i].bone.position;
            Vector3 newDir = positions[i + 1] - positions[i];
            if (oldDir.sqrMagnitude < Mathf.Epsilon || newDir.sqrMagnitude < Mathf.Epsilon) continue;

            Quaternion delta = Quaternion.FromToRotation(oldDir.normalized, newDir.normalized);
            Quaternion newRot = delta * bones[i].bone.rotation;

            bones[i].bone.rotation = ConstrainRotation(bones[i].bone.rotation, newRot, bones[i].axis);
        }
    }

    Quaternion ConstrainRotation(Quaternion original, Quaternion desired, RotationAxis axis)
    {
        switch (axis)
        {
            case RotationAxis.Horizontal:
                // Y axis only — keep original X and Z euler, only apply Y
                Vector3 hEuler = original.eulerAngles;
                hEuler.y = desired.eulerAngles.y;
                return Quaternion.Euler(hEuler);

            case RotationAxis.Vertical:
                // X axis only — keep original Y and Z euler, only apply X
                Vector3 vEuler = original.eulerAngles;
                vEuler.x = desired.eulerAngles.x;
                return Quaternion.Euler(vEuler);

            case RotationAxis.Both:
            default:
                return desired;
        }
    }

    void ApplyPole()
    {
        if (bones.Count < 3) return;

        for (int i = 1; i < bones.Count - 1; i++)
        {
            Transform prev = bones[i - 1].bone;
            Transform curr = bones[i].bone;
            Transform next = bones[i + 1].bone;

            Vector3 chainDir = (next.position - prev.position).normalized;
            Vector3 toJoint = Vector3.ProjectOnPlane(curr.position - prev.position, chainDir);
            Vector3 toPole = Vector3.ProjectOnPlane(pole.position - prev.position, chainDir);

            if (toJoint.sqrMagnitude < Mathf.Epsilon || toPole.sqrMagnitude < Mathf.Epsilon) continue;

            float angle = Vector3.SignedAngle(toJoint, toPole, chainDir);
            prev.rotation = Quaternion.AngleAxis(angle, chainDir) * prev.rotation;
        }
    }

    void OnDrawGizmosSelected()
    {
        if (bones == null) return;
        for (int i = 0; i < bones.Count; i++)
        {
            if (bones[i].bone == null) continue;

            // Color by axis type
            Gizmos.color = bones[i].axis switch
            {
                RotationAxis.Horizontal => Color.blue,
                RotationAxis.Vertical => Color.green,
                RotationAxis.Both => Color.yellow,
                _ => Color.white
            };

            bool isFoot = i == bones.Count - 1;
            Gizmos.DrawWireSphere(bones[i].bone.position, isFoot ? 0.08f : 0.04f);

            if (i < bones.Count - 1 && bones[i + 1].bone != null)
                Gizmos.DrawLine(bones[i].bone.position, bones[i + 1].bone.position);
        }

        if (groundTarget) { Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(groundTarget.position, 0.08f); }
        if (pole) { Gizmos.color = Color.magenta; Gizmos.DrawWireSphere(pole.position, 0.05f); }
    }
}