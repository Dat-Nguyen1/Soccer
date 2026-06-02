// LevelGate.cs
using UnityEngine;

/// <summary>
/// Attach this to a GameObject that has a Collider (2D or 3D) set to Is Trigger.
/// When the player walks through it, the Level Complete panel appears.
///
/// Player is detected by the "Player" tag — make sure your player GameObject
/// (or its root) has that tag set in the Inspector.
/// </summary>
public class LevelGate : MonoBehaviour
{
    [Tooltip("Tag used to identify the player. Must match the tag set on the player GameObject.")]
    [SerializeField] private string playerTag = "Player";

    [Tooltip("Zero-based index of this level (Level 1 = 0, Level 2 = 1, ...). Must match LevelManager's prefab array order.")]
    [SerializeField] private int levelIndex = 0;

    private bool triggered = false;

    // ── 3D trigger ───────────────────────────────────────────────────────────
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag)) TriggerGate();
    }

    // ── 2D trigger ───────────────────────────────────────────────────────────
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag(playerTag)) TriggerGate();
    }

    // ── Logic ────────────────────────────────────────────────────────────────
    private void TriggerGate()
    {
        if (triggered) return;
        triggered = true;

        if (LevelCompletePanel.Instance != null)
        {
            LevelCompletePanel.Instance.Show(levelIndex);
        }
        else
        {
            Debug.LogWarning("[LevelGate] LevelCompletePanel instance not found in scene!");
        }
    }

    /// <summary>Call this to reset the gate (e.g. when a new level prefab loads).</summary>
    public void Reset() => triggered = false;
}