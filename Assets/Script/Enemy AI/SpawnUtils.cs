using UnityEngine;

/// <summary>
/// Shared spatial utilities for any system that spawns objects around the player.
///
/// Used by:
///   • EnemySpawnManager  — enemy ring spawning + leash
///   • MobSpawnerManager  — mob spawner placement + leash
///   • ChunkPropSpawner   — gizmo drawing
/// </summary>
public static class SpawnUtils
{
    // ── Ring math ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns a random XZ point on the spawn ring around <paramref name="center"/>.
    /// Y is inherited from center — caller applies ground detection if needed.
    /// </summary>
    public static Vector3 RandomPointOnRing(Vector3 center, float minRadius, float maxRadius)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float radius = Random.Range(minRadius, maxRadius);
        return new Vector3(
            center.x + Mathf.Cos(angle) * radius,
            center.y,
            center.z + Mathf.Sin(angle) * radius);
    }

    // ── Leash ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Vampire Survivors-style leash check.
    ///
    /// If <paramref name="worldPos"/> is beyond <paramref name="teleportRadius"/>
    /// from <paramref name="playerPos"/>, calculates a snap position on the
    /// OPPOSITE side of the player within the spawn ring so the object re-enters
    /// from a threatening direction.
    ///
    /// Returns true when a teleport is needed and writes the destination to
    /// <paramref name="snapPos"/>. Y is preserved from worldPos — caller can
    /// ground-raycast if needed.
    /// </summary>
    public static bool TryGetLeashPosition(
        Vector3 worldPos,
        Vector3 playerPos,
        float teleportRadius,
        float minRadius,
        float maxRadius,
        out Vector3 snapPos)
    {
        Vector3 delta = worldPos - playerPos;
        delta.y = 0f;   // leash is a flat 2-D ring check

        if (delta.sqrMagnitude <= teleportRadius * teleportRadius)
        {
            snapPos = Vector3.zero;
            return false;
        }

        // Angle pointing back toward the player from the escaped direction,
        // with a small random scatter so enemies don't stack on one point.
        float oppositeAngle = Mathf.Atan2(-delta.z, -delta.x);
        float scatter = Random.Range(-Mathf.PI * 0.25f, Mathf.PI * 0.25f);
        float angle = oppositeAngle + scatter;
        float radius = Random.Range(minRadius, maxRadius);

        snapPos = new Vector3(
            playerPos.x + Mathf.Cos(angle) * radius,
            worldPos.y,     // preserve Y — caller may override with a raycast
            playerPos.z + Mathf.Sin(angle) * radius);

        return true;
    }

    // ── Editor gizmos ─────────────────────────────────────────────────────────

#if UNITY_EDITOR
    /// <summary>
    /// Draws a flat XZ circle gizmo at <paramref name="center"/>.
    /// Call from OnDrawGizmosSelected after setting Gizmos.color.
    /// </summary>
    public static void DrawCircleGizmo(Vector3 center, float radius, int segments = 40)
    {
        float step = Mathf.PI * 2f / segments;
        Vector3 prev = center + new Vector3(radius, 0f, 0f);
        for (int i = 1; i <= segments; i++)
        {
            float a = step * i;
            Vector3 next = center + new Vector3(
                Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
#endif
}