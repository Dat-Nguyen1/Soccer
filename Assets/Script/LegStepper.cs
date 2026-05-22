// LegStepper.cs — unchanged logic, minor cleanup only
using UnityEngine;
using System.Collections;

public class LegStepper : MonoBehaviour
{
    [Header("Foot Target")]
    [Tooltip("Drag any Transform here. Move it in the Scene view to test IK manually.")]
    public Transform groundTarget;

    [Header("Auto Stepping")]
    public bool enableAutoStep = false;

    [Header("Step Settings")]
    public float stepDistance = 0.35f;
    public float stepHeight = 0.18f;
    public float stepDuration = 0.18f;
    public AnimationCurve stepCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Zigzag Grouping")]
    public int stepGroup = 0;

    [Header("Raycast (Auto Step only)")]
    public LayerMask groundMask = ~0;
    public float rayHeight = 1.5f;

    public bool IsStepping { get; private set; }

    [System.NonSerialized] public LegStepper[] allLegs;

    void Start()
    {
        if (groundTarget != null) return;

        // Create a world-space target placed on the ground below this bone
        var go = new GameObject("FootTarget_" + name + "_AUTO");
        go.transform.SetParent(null); // world space — NOT a child of the character

        // Place it on the ground directly below
        Vector3 origin = transform.position + Vector3.up * rayHeight;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayHeight + 2f, groundMask))
            go.transform.position = hit.point;
        else
            go.transform.position = transform.position - Vector3.up * 0.5f;

        groundTarget = go.transform;
        Debug.LogWarning($"[LegStepper] '{name}': No Ground Target assigned. Created one automatically.");
    }

    void Update()
    {
        if (!enableAutoStep || IsStepping || OtherGroupIsStepping()) return;

        Vector3 ideal = GetIdealPlantPoint();
        if (Vector3.Distance(groundTarget.position, ideal) > stepDistance)
            StartCoroutine(DoStep(ideal));
    }

    IEnumerator DoStep(Vector3 targetPos)
    {
        IsStepping = true;
        Vector3 start = groundTarget.position;
        float elapsed = 0f;

        while (elapsed < stepDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / stepDuration);
            float lift = Mathf.Sin(t * Mathf.PI) * stepHeight;
            groundTarget.position = Vector3.Lerp(start, targetPos, stepCurve.Evaluate(t))
                                  + Vector3.up * lift;
            yield return null;
        }

        groundTarget.position = targetPos;
        IsStepping = false;
    }

    public Vector3 GetIdealPlantPoint()
    {
        Vector3 origin = transform.position + Vector3.up * rayHeight;
        return Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayHeight + 2f, groundMask)
            ? hit.point
            : transform.position + Vector3.down * 0.5f;
    }

    bool OtherGroupIsStepping()
    {
        if (allLegs == null) return false;
        foreach (var leg in allLegs)
            if (leg != this && leg.stepGroup != stepGroup && leg.IsStepping)
                return true;
        return false;
    }

    void OnDrawGizmosSelected()
    {
        if (groundTarget == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(groundTarget.position, 0.08f);
        Gizmos.DrawLine(transform.position, groundTarget.position);
    }
}