using UnityEngine;

[System.Serializable]
public class DropItemEntry
{
    [Tooltip("Must match an id registered in ItemDropManager.")]
    public string itemId;

    [Tooltip("0 – 1 probability this entry fires at all.")]
    [Range(0f, 1f)]
    public float chance = 1f;

    [Tooltip("Minimum number of this item to spawn when the entry fires.")]
    [Min(0)]
    public int minCount = 1;

    [Tooltip("Maximum number of this item to spawn when the entry fires.")]
    [Min(1)]
    public int maxCount = 1;
}

/// <summary>
/// Base class for any destructible world prop (cages, barrels, crates, etc.).
/// Handles HP, damage flash, death, and item drops.
/// Subclasses only need to override OnDeath() if they want extra behaviour.
/// </summary>
public abstract class WorldPropBase : MonoBehaviour, IDamageable
{
    [Header("World Prop – Health")]
    [SerializeField] protected float _maxHealth = 30f;

    [Header("World Prop – Drops")]
    [SerializeField] protected DropItemEntry[] _dropTable;

    [Header("World Prop – Visual Feedback")]
    [SerializeField] protected Renderer _renderer;
    [SerializeField] protected float _flashDuration = 0.12f;

    protected float _currentHealth;
    protected bool _isDead;

    System.Collections.IEnumerator _flashCoroutine;
    Color _originalColor;

    // ── Unity ─────────────────────────────────────────────────────────────────

    protected virtual void Awake()
    {
        if (_renderer == null) _renderer = GetComponentInChildren<Renderer>();
        if (_renderer != null) _originalColor = _renderer.material.color;

        _currentHealth = _maxHealth;
    }

    // ── IDamageable ───────────────────────────────────────────────────────────

    public void TakeDamage(float amount)
    {
        if (_isDead) return;

        _currentHealth -= amount;
        Flash();

        if (_currentHealth <= 0f) Die();
    }

    // ── Death ─────────────────────────────────────────────────────────────────

    void Die()
    {
        if (_isDead) return;
        _isDead = true;

        RollDrops();
        OnDeath();
        Destroy(gameObject);
    }

    /// <summary>
    /// Override to add extra on-death logic (e.g., stop coroutines, notify managers).
    /// Called after drops are rolled but before the GameObject is destroyed.
    /// </summary>
    protected virtual void OnDeath() { }

    // ── Drops ─────────────────────────────────────────────────────────────────

    void RollDrops()
    {
        if (ItemDropManager.Instance == null || _dropTable == null || _dropTable.Length == 0)
            return;

        foreach (DropItemEntry entry in _dropTable)
        {
            if (Random.value > entry.chance) continue;

            int count = Random.Range(entry.minCount, entry.maxCount + 1);
            for (int i = 0; i < count; i++)
            {
                Vector3 scatter = new Vector3(
                    Random.Range(-0.5f, 0.5f), 0f, Random.Range(-0.5f, 0.5f));
                ItemDropManager.Instance.Spawn(entry.itemId, transform.position + scatter);
            }
        }
    }

    // ── Flash ─────────────────────────────────────────────────────────────────

    void Flash()
    {
        if (_renderer == null) return;
        if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
        _flashCoroutine = FlashRoutine();
        StartCoroutine(_flashCoroutine);
    }

    System.Collections.IEnumerator FlashRoutine()
    {
        _renderer.material.color = Color.red;
        yield return new WaitForSeconds(_flashDuration);
        if (!_isDead) _renderer.material.color = _originalColor;
        _flashCoroutine = null;
    }
}