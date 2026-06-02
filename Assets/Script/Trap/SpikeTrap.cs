// SpikeTrap.cs
using UnityEngine;

/// <summary>
/// A static spike trap that toggles its damage collider on a timed cycle.
/// Respects TimeStopController — the timer pauses when time is frozen.
/// </summary>
public class SpikeTrap : MonoBehaviour
{
    [Header("Timing")]
    [Tooltip("Seconds the spikes stay retracted (safe).")]
    [SerializeField] private float retractedDuration = 1.5f;

    [Tooltip("Seconds the spikes stay extended (deadly).")]
    [SerializeField] private float extendedDuration = 1.0f;

    [Header("Collision")]
    [Tooltip("Trigger collider that represents the spike hit area.")]
    [SerializeField] private Collider2D spikeCollider;

    [Tooltip("Layers that receive damage when touching extended spikes.")]
    [SerializeField] private LayerMask damageLayers;

    // ── State ────────────────────────────────────────────────────────────────

    private bool spikesOut;
    private float timer;

    // ── Lifecycle ────────────────────────────────────────────────────────────

  



    // ── Damage ───────────────────────────────────────────────────────────────

    private void OnCollisionEnter2D(Collision2D collision)   // ← Collision2D, not Collider2D
    {
        
        if (TimeStopController.Instance != null && TimeStopController.Instance.IsFrozen) return;
        if (IsInLayerMask(collision.gameObject.layer, damageLayers))
            collision.gameObject.GetComponentInParent<IDamageable>()?.InstantKill();
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private void SetSpikes(bool active)
    {
        if (spikeCollider != null)
            spikeCollider.enabled = active;
    }

    private static bool IsInLayerMask(int layer, LayerMask mask) =>
        (mask.value & (1 << layer)) != 0;
}