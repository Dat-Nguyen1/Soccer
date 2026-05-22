using UnityEngine;

/// <summary>
/// Simple world-space warning marker placed on the ground before an artillery shell lands.
/// Spawns a 3D model and destroys it on shell impact.
/// </summary>
public class ArtilleryLandingMarker : MonoBehaviour
{
    /// <summary>
    /// Places the marker at worldPos.
    /// </summary>
    public void Show(Vector3 worldPos)
    {
        transform.position = worldPos + Vector3.up * 0.05f;
        gameObject.SetActive(true);
    }

    /// <summary>
    /// Called by ArtilleryEnemy the moment the shell is fired.
    /// Lock is no longer needed — marker stays until impact.
    /// Kept for API compatibility so ArtilleryEnemy compiles without changes.
    /// </summary>
    public void Lock() { }

    /// <summary>
    /// Called by ArtilleryEnemy if it wants to hide before firing.
    /// Kept for API compatibility.
    /// </summary>
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// Called by ArtilleryShell.Explode() when the shell hits.
    /// </summary>
    public void HideOnImpact()
    {
        Destroy(gameObject);
    }

    /// <summary>
    /// Called when the enemy is destroyed mid-flight.
    /// Guards against already-destroyed state.
    /// </summary>
    public void ForceHide()
    {
        if (this != null && gameObject != null)
            Destroy(gameObject);
    }
}