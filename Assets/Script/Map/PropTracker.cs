using UnityEngine;

/// <summary>
/// Attach to every prop prefab.
/// Gives the prop an identity so ChunkPropSpawner can track and restore it.
/// Call MarkAsDestroyed() from whatever gameplay code destroys the prop
/// (e.g. a tree falling, a chest opening).
/// </summary>
public class PropTracker : MonoBehaviour
{
    public string PropKey { get; private set; }

    public void Init(string propKey) => PropKey = propKey;

    /// <summary>
    /// Permanently removes this prop from the world.
    /// Safe to call from any gameplay code — the chunk system will never
    /// respawn this prop even if the player leaves and returns.
    /// </summary>
    public void MarkAsDestroyed()
    {
        ChunkPropSpawner.MarkDestroyed(PropKey);
        gameObject.SetActive(false);
    }
}