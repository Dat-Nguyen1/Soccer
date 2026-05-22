using UnityEngine;

/// <summary>
/// Base class for destructible world props.
/// Hierarchy expected:  [PropRoot] -> "PropModel" (normal),  "DamagedModel" (optional, starts disabled)
///
/// Subclasses override OnPropDestroyed() to implement crate-style pool/vanish
/// or tree-style model-swap behaviour.
/// </summary>
[RequireComponent(typeof(Collider))]
public class WorldPropItem : MonoBehaviour
{
    // ── Inspector ─────────────────────────────────────────────────────────────

    [Header("Drop")]
    [SerializeField] protected string _dropItemId = "ExpOrb_Small";

    [Header("Drop Eject")]
    [SerializeField] float _ejectSpeed = 4f;
    [SerializeField] float _ejectDuration = 0.35f;
    [SerializeField] float _ejectUpBias = 0.4f;

    [Header("VFX")]
    [SerializeField] EffectDefinition _destroyEffect;
    [SerializeField] float _destroyEffectScale = 1f;

    [Header("Collision")]
    [SerializeField] bool _useTrigger = false;

    [Header("Knockback")]
    [Tooltip("Impulse force pushed to the player on contact.")]
    [SerializeField] float _knockbackForce = 8f;

    [Header("Models (optional)")]
    [Tooltip("Leave empty to use child named 'PropModel'")]
    [SerializeField] protected GameObject _normalModel;
    [Tooltip("Leave empty to use child named 'DamagedModel'. If absent, no swap occurs.")]
    [SerializeField] protected GameObject _damagedModel;

    // ── State ─────────────────────────────────────────────────────────────────

    protected bool _destroyed = false;

    // ── Unity ─────────────────────────────────────────────────────────────────

    protected virtual void Awake()
    {
        GetComponent<Collider>().isTrigger = _useTrigger;

        // Auto-find models by name if not assigned in Inspector
        if (_normalModel == null) _normalModel = FindChildByName("PropModel");
        if (_damagedModel == null) _damagedModel = FindChildByName("DamagedModel");

        // Always start with only the normal model visible
        if (_normalModel != null) _normalModel.SetActive(true);
        if (_damagedModel != null) _damagedModel.SetActive(false);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (_useTrigger || !collision.gameObject.CompareTag("Player")) return;

        // Knockback fires every collision, even after the prop is destroyed
        // (so a fallen tree still pushes the player)
        ApplyKnockbackToPlayer(collision);

        Vector3 toPlayer = (collision.transform.position - transform.position).normalized;
        HandleImpact(collision.gameObject, toPlayer);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!_useTrigger || !other.CompareTag("Player")) return;
        Vector3 toPlayer = (other.transform.position - transform.position).normalized;
        HandleImpact(other.gameObject, toPlayer);
    }

    // ── Core impact flow ──────────────────────────────────────────────────────

    void HandleImpact(GameObject playerObj, Vector3 toPlayer)
    {
        if (_destroyed) return;
        _destroyed = true;

        // Disable collider immediately — no delay
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        Vector3 ejectDir = -toPlayer;
        ejectDir.y = 0f;
        if (ejectDir.sqrMagnitude < 0.01f) ejectDir = Vector3.right;
        ejectDir = (ejectDir.normalized + Vector3.up * _ejectUpBias).normalized;

        SpawnAndEjectDrop(transform.position, ejectDir);
        PlayDestroyEffect(transform.position);

        OnPropDestroyed();
    }

    // ── Virtual hook ──────────────────────────────────────────────────────────

    /// <summary>
    /// Called after pushback / drop / VFX are triggered.
    /// Override to implement prop-specific destruction behaviour
    /// (vanish, pool, model swap, etc.).
    /// Default: just destroy the GameObject.
    /// </summary>
    protected virtual void OnPropDestroyed()
    {
        Destroy(gameObject);
    }

    // ── Shared helpers ────────────────────────────────────────────────────────

    /// <summary>Swap normal model → damaged model (if one exists).</summary>
    protected void ActivateDamagedModel()
    {
        if (_normalModel != null) _normalModel.SetActive(false);
        if (_damagedModel != null) _damagedModel.SetActive(true);
    }

    protected void SpawnAndEjectDrop(Vector3 spawnPos, Vector3 ejectDir)
    {
        if (ItemDropManager.Instance == null)
        {
            Debug.LogWarning("[WorldPropItem] No ItemDropManager in scene.");
            return;
        }
        if (!ItemDropManager.Instance.Spawn(_dropItemId, spawnPos)) return;

        BaseDropItem target = FindDropAt(spawnPos);
        if (target != null)
            target.EjectThenAttract(ejectDir * _ejectSpeed, _ejectDuration);
    }

    protected void PlayDestroyEffect(Vector3 position)
    {
        if (_destroyEffect == null) return;
        EffectManager.Play(_destroyEffect, position, Vector3.up, _destroyEffectScale);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    void ApplyKnockbackToPlayer(Collision collision)
    {
        PlayerMovement movement = collision.gameObject.GetComponent<PlayerMovement>();
        if (movement == null) return;

        // Push direction: from contact point outward toward the player
        ContactPoint contact = collision.GetContact(0);
        Vector3 knockbackDir = collision.transform.position - contact.point;
        knockbackDir.y = 0f;

        // Fallback if contact point is at the same position as the player root
        if (knockbackDir.sqrMagnitude < 0.001f)
            knockbackDir = collision.transform.position - transform.position;

        movement.ApplyKnockback(knockbackDir.normalized, _knockbackForce);
    }

    BaseDropItem FindDropAt(Vector3 spawnPos)
    {
        BaseDropItem[] all = FindObjectsByType<BaseDropItem>(FindObjectsSortMode.None);
        BaseDropItem best = null;
        float bestSqr = 1f;
        foreach (BaseDropItem item in all)
        {
            if (item == null || !item.gameObject.activeSelf) continue;
            float sqr = (item.transform.position - spawnPos).sqrMagnitude;
            if (sqr < bestSqr) { bestSqr = sqr; best = item; }
        }
        return best;
    }

    GameObject FindChildByName(string childName)
    {
        Transform t = transform.Find(childName);
        return t != null ? t.gameObject : null;
    }
}