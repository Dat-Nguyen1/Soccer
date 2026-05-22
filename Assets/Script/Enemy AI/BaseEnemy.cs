using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shared base for all enemy types (regular enemies, mob spawners, etc).
/// Handles: health, damage, flash, death, drops, freeze, pool reset.
/// </summary>
public abstract class BaseEnemy : MonoBehaviour, IDamageable
{
    // ── Drop ──────────────────────────────────────────────────────────────────

    string _dropItemId;
    public string DropItemId => _dropItemId;
    public void SetDropItemId(string id) => _dropItemId = id;
    public void SetDropTable(DropItemEntry[] table) => _dropTable = table;

    // ── Stats ─────────────────────────────────────────────────────────────────

    [Header("Health")]
    public float maxHealth = 100f;

    [Header("Drop Table")]
    [SerializeField] DropItemEntry[] _dropTable;

    [Header("Death FX")]
    [Tooltip("Particle effect played at this enemy's position on death.")]
    [SerializeField] EffectDefinition _deathEffect;
    [Tooltip("Sound played at this enemy's position on death.")]
    [SerializeField] SoundDefinition _deathSound;

    // ── Runtime ───────────────────────────────────────────────────────────────
    public static event System.Action OnAnyEnemyDied;
    bool _isDead;
    float _currentHealth;

    // Flat list of every owned material instance across ALL renderers and ALL
    // material slots, paired with its original color.
    Material[] _allMaterials;
    Color[] _allOriginalColors;

    Coroutine _flashCoroutine;

    public event System.Action<BaseEnemy> OnDied;

    // ── Freeze ────────────────────────────────────────────────────────────────

    bool _isFrozen;
    Vector3 _savedVelocity;
    Rigidbody _rb;

    public bool IsFrozen => _isFrozen;
    public bool IsDead => _isDead;

    // ── Flag: was OnSpawn() called by the pool? ───────────────────────────────

    bool _spawnedViaPool;

    // ── Unity ─────────────────────────────────────────────────────────────────

    protected virtual void Awake()
    {
        // Build a flat list of every material instance across every renderer
        // and every material slot in this object's hierarchy.
        Renderer[] renderers = GetComponentsInChildren<Renderer>();

        var mats = new List<Material>();
        var colors = new List<Color>();

        foreach (Renderer r in renderers)
        {
            // .materials returns owned instances for ALL slots on this renderer
            Material[] slots = r.materials;
            foreach (Material m in slots)
            {
                if (m == null) continue;
                mats.Add(m);
                colors.Add(m.color);
            }
        }

        _allMaterials = mats.ToArray();
        _allOriginalColors = colors.ToArray();

        _rb = GetComponent<Rigidbody>();
        if (_rb != null)
        {
            _rb.freezeRotation = true;
            _rb.linearDamping = 10f;
        }
    }

    /// <summary>
    /// Fallback for editor-placed objects that are never pulled from the pool.
    /// </summary>
    protected virtual void Start()
    {
        if (!_spawnedViaPool)
            OnSpawn();
    }

    // ── Pool reset ────────────────────────────────────────────────────────────

    public virtual void OnSpawn()
    {
        _spawnedViaPool = true;

        OnDied = null;
        _currentHealth = maxHealth;
        _isDead = false;
        _isFrozen = false;
        _savedVelocity = Vector3.zero;

        if (_rb != null)
        {
            _rb.isKinematic = false;
            _rb.useGravity = true;
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }

        if (_flashCoroutine != null)
        {
            StopCoroutine(_flashCoroutine);
            _flashCoroutine = null;
        }

        RestoreColors();

        OnSpawned();
    }

    /// <summary>Override to add extra reset logic on pool pull.</summary>
    protected virtual void OnSpawned() { }

    // ── Freeze ────────────────────────────────────────────────────────────────

    public void SetFrozen(bool frozen)
    {
        _isFrozen = frozen;
        if (_rb == null) return;

        if (frozen)
        {
            _savedVelocity = _rb.linearVelocity;
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }
        else
        {
            _rb.linearVelocity = _savedVelocity;
        }
    }

    protected void FixedUpdateBase()
    {
        if (_isFrozen && _rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }
    }

    // ── Damage ────────────────────────────────────────────────────────────────

    public void TakeDamage(float amount)
    {
        if (_isDead) return;

        _currentHealth -= amount;
        Flash();

        if (_currentHealth <= 0f)
        {
            _isDead = true;
            Die();
        }
    }

    // ── Death ─────────────────────────────────────────────────────────────────

    void Die()
    {
        if (_flashCoroutine != null)
        {
            StopCoroutine(_flashCoroutine);
            _flashCoroutine = null;
            RestoreColors();
        }

        PlayDeathFX();
        OnAnyEnemyDied?.Invoke();
        OnDied?.Invoke(this);
        RollDrops();
        OnDied_Internal();
    }

    void PlayDeathFX()
    {
        Vector3 pos = transform.position;

        if (_deathEffect != null)
            EffectManager.Play(_deathEffect, pos);

        if (_deathSound != null)
            AudioSoundManager.Play(_deathSound, pos);
    }

    /// <summary>Override to add extra death behaviour (e.g. stop coroutines).</summary>
    protected virtual void OnDied_Internal() { }

    // ── Drops ─────────────────────────────────────────────────────────────────

    void RollDrops()
    {
        if (ItemDropManager.Instance == null || _dropTable == null || _dropTable.Length == 0) return;

        float roll = Random.value;
        float cumulative = 0f;

        foreach (DropItemEntry entry in _dropTable)
        {
            cumulative += entry.chance;
            if (roll <= cumulative)
            {
                Vector3 scatter = new Vector3(
                    Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f));
                ItemDropManager.Instance.Spawn(entry.itemId, transform.position + scatter);
                return;
            }
        }
    }

    // ── Flash ─────────────────────────────────────────────────────────────────

    void Flash()
    {
        if (_allMaterials == null || _allMaterials.Length == 0) return;
        if (!gameObject.activeInHierarchy) return;
        if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
        _flashCoroutine = StartCoroutine(FlashRed());
    }

    IEnumerator FlashRed()
    {
        SetAllColors(Color.white);
        yield return new WaitForSeconds(0.15f);

        if (!_isDead)
            RestoreColors();

        _flashCoroutine = null;
    }

    /// <summary>Set every material slot on every renderer to one color.</summary>
    protected void SetAllColors(Color color)
    {
        foreach (Material m in _allMaterials)
            if (m != null) m.color = color;
    }

    /// <summary>Restore every material slot to its original color.</summary>
    protected void RestoreColors()
    {
        if (_allMaterials == null) return;
        for (int i = 0; i < _allMaterials.Length; i++)
            if (_allMaterials[i] != null)
                _allMaterials[i].color = _allOriginalColors[i];
    }
}