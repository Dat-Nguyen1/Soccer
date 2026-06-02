// PlayerDeath.cs
using UnityEngine;

/// <summary>
/// Attach to PlayerRoot. One touch = instant death.
/// PlayerAnimatorController listens via direct reference — no UnityEvent needed.
/// </summary>
public class PlayerDeath : MonoBehaviour, IDamageable
{
    public bool IsDead { get; set; }

    // Direct reference — set by PlayerAnimatorController on Awake
    private PlayerAnimatorController animatorController;

    private void Awake()
    {
        animatorController = GetComponentInChildren<PlayerAnimatorController>();
    }

    // ── IDamageable ───────────────────────────────────────────────────────────
    public void InstantKill()
    {
        if (IsDead) return;
        IsDead = true;

        Debug.Log("[PlayerDeath] Player killed.");

        // Disable input immediately
        var controller = GetComponent<PlayerController>();
        if (controller != null) controller.enabled = false;

        // Notify animator directly — no event needed
        animatorController?.HandleDeath();
    }

    [ContextMenu("Debug – Kill Player")]
    private void DebugKill() => InstantKill();
}