// TrapBase.cs
using UnityEngine;

/// <summary>
/// Abstract base for all traps.
///
/// Activation modes:
///   Always      — fires continuously on a timer.
///   OnTrigger   — only fires while a qualifying Collider2D is inside the trigger zone.
///   Manual      — call Activate() / Deactivate() from external code.
/// </summary>
public abstract class TrapBase : MonoBehaviour
{
    public enum ActivationMode { Always, OnTrigger, Manual }

    // ── Inspector ─────────────────────────────────────────────────────────────

    [Header("Trap – Base Settings")]
    [Tooltip("Seconds between each shot.")]
    [SerializeField] protected float fireRate = 2f;

    [Tooltip("Seconds before the very first shot. 0 = fire immediately on activation.")]
    [SerializeField] protected float initialDelay = 0f;

    [SerializeField] protected ActivationMode activationMode = ActivationMode.Always;

    [Tooltip("Only used when ActivationMode = OnTrigger.")]
    [SerializeField] protected LayerMask triggerLayers;

    [Tooltip("If true the trap starts active.")]
    [SerializeField] protected bool startActive = true;

    // ── State ─────────────────────────────────────────────────────────────────

    protected bool isActive;

    // Timer counts UP; fires when it reaches fireRate.
    // Pre-load it to (fireRate - initialDelay) so the first shot happens after initialDelay.
    private float fireTimer;
    private int triggerCount;

    // ── Unity ─────────────────────────────────────────────────────────────────

    protected virtual void Start()
    {
        isActive = startActive;
        // Pre-load: first fire after initialDelay seconds, not after fireRate seconds.
        fireTimer = fireRate - Mathf.Clamp(initialDelay, 0f, fireRate);
    }

    protected virtual void Update()
    {
        if (!ShouldFire()) return;
        if (TimeStopController.Instance != null && TimeStopController.Instance.IsFrozen) return;

        fireTimer += Time.deltaTime;

        if (fireTimer >= fireRate)
        {
            fireTimer -= fireRate;   // keep remainder so rapid fire stays consistent
            Fire();
        }
    }

    // ── Abstract ──────────────────────────────────────────────────────────────

    protected abstract void Fire();

    // ── Public API ────────────────────────────────────────────────────────────

    public virtual void Activate()
    {
        isActive = true;
        // Don't reset timer — avoids a long wait if re-activated mid-cycle.
    }

    public virtual void Deactivate()
    {
        isActive = false;
    }

    public bool IsActive => isActive;

    // ── Trigger detection ─────────────────────────────────────────────────────

    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        if (activationMode != ActivationMode.OnTrigger) return;
        if (!IsInLayerMask(other.gameObject.layer, triggerLayers)) return;
        triggerCount++;
        if (triggerCount == 1) Activate();
    }

    protected virtual void OnTriggerExit2D(Collider2D other)
    {
        if (activationMode != ActivationMode.OnTrigger) return;
        if (!IsInLayerMask(other.gameObject.layer, triggerLayers)) return;
        triggerCount = Mathf.Max(0, triggerCount - 1);
        if (triggerCount == 0) Deactivate();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private bool ShouldFire() => activationMode switch
    {
        ActivationMode.Always => isActive,
        ActivationMode.OnTrigger => isActive && triggerCount > 0,
        ActivationMode.Manual => isActive,
        _ => false
    };

    protected static bool IsInLayerMask(int layer, LayerMask mask) =>
        (mask.value & (1 << layer)) != 0;

    protected virtual void OnDrawGizmosSelected() { }
}