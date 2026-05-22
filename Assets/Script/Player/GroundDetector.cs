using UnityEngine;

/// <summary>
/// GroundDetector — attach to any GameObject that needs ground-snapping.
/// Casts a ray downward and exposes the hit point as GroundedPosition.
/// Used by StepTarget to snap the foot goal to the terrain.
/// </summary>
public class GroundDetector : MonoBehaviour
{
    [Header("Raycast Settings")]
    public LayerMask groundMask = ~0;

    [Tooltip("How far above the pivot to start the ray.")]
    public float raycastHeight = 1f;

    [Tooltip("How far below the pivot to search for ground.")]
    public float raycastDistance = 3f;

    /// <summary>Ground-snapped world position, updated every LateUpdate.</summary>
    public Vector3 GroundedPosition { get; private set; }

    /// <summary>True if the last raycast found ground.</summary>
    public bool IsGrounded { get; private set; }

    /// <summary>Surface normal of the last hit (Vector3.up if nothing hit).</summary>
    public Vector3 GroundNormal { get; private set; } = Vector3.up;

    void LateUpdate() => UpdateGroundPosition(transform.position);

    /// <summary>
    /// Manually refresh from a world position (called by StepTarget
    /// after it applies its spacing offset).
    /// </summary>
    public void UpdateGroundPosition(Vector3 worldPos)
    {
        Vector3 origin = new Vector3(worldPos.x, worldPos.y + raycastHeight, worldPos.z);
        float totalDist = raycastHeight + raycastDistance;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, totalDist, groundMask))
        {
            GroundedPosition = new Vector3(worldPos.x, hit.point.y, worldPos.z);
            GroundNormal = hit.normal;
            IsGrounded = true;
        }
        else
        {
            GroundedPosition = worldPos;
            GroundNormal = Vector3.up;
            IsGrounded = false;
        }
    }

    void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position + Vector3.up * raycastHeight;
        float totalDist = raycastHeight + raycastDistance;

        Gizmos.color = IsGrounded
            ? new Color(0f, 1f, 0.4f, 0.5f)
            : new Color(1f, 0.2f, 0.2f, 0.5f);

        Gizmos.DrawLine(origin, origin + Vector3.down * totalDist);
        Gizmos.DrawWireSphere(GroundedPosition, 0.05f);
    }
}