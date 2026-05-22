using System.Collections;
using UnityEngine;

public class PlayerStatsManager : MonoBehaviour
{
    public static PlayerStatsManager Instance { get; private set; }

    [Header("Camera Shake on Damage")]
    [SerializeField] float _shakeForce = 1f;

    [Header("Health")]
    [SerializeField] float _maxHealth = 100f;
    [SerializeField] float _currentHealth;

    [Header("Damage Cooldown")]
    [SerializeField] float _damageCooldown = 1f;

    [Header("Hurt Audio")]
    [SerializeField] SoundDefinition _hurtSound;

    [Header("Energy")]
    [SerializeField] int energy = 5;

    [Header("Scrap")]
    [SerializeField] int _scrap = 0;

    [Header("Log")]
    [SerializeField] int _logs = 0;
    [Header("Audio")]
 
    [SerializeField] SoundDefinition rocketLaunchSound;
    [SerializeField] SoundDefinition explosionSound;


    [SerializeField] EffectDefinition _destroyEffect;
    [SerializeField] Transform explosionPos;
    [Header("Experience")]
    [SerializeField] int _currentLevel = 1;
    [SerializeField] float _currentExp = 0f;
    [SerializeField] float _baseExpRequired = 100f;
    [SerializeField] float _expScalingFactor = 1.5f;

    [Header("Escape Pod")]
    [Tooltip("Escape pod Prefab — instantiated at the player's position on death.")]
    [SerializeField] GameObject _escapePod;
    [SerializeField] float _podLaunchForce = 18f;
    [SerializeField] float _podSpread = 2f;

    [Header("Death")]
    [Tooltip("Seconds to wait after pod launch before showing Game Over.")]
    [SerializeField] float _gameOverDelay = 2.5f;

    // ── Events ────────────────────────────────────────────────────────────────
    public event System.Action<int> OnScrapChanged;
    public event System.Action<int> OnLogChanged;
    public event System.Action<float, float> OnHealthChanged;
    public event System.Action<int> OnEnergyChanged;
    public event System.Action<float, float> OnExpChanged;
    public event System.Action<int> OnLevelUp;

    // ── Public properties ─────────────────────────────────────────────────────
    public int CurrentScrap => _scrap;
    public int CurrentLogs => _logs;
    public float CurrentHealth => _currentHealth;
    public float MaxHealth => _maxHealth;
    public int CurrentEnergy => energy;
    public float CurrentExp => _currentExp;
    public float ExpRequired => _expRequired;
    public int CurrentLevel => _currentLevel;
    public bool IsInvulnerable => Time.time - _lastDamageTime < _damageCooldown;

    float _expRequired;
    float _lastDamageTime = -999f;
    bool _isDead = false;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        _currentHealth = _maxHealth;
        _expRequired = _baseExpRequired;
    }

    void Start()
    {
        OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
        OnEnergyChanged?.Invoke(energy);
        OnExpChanged?.Invoke(_currentExp, _expRequired);
    }

    // ── Health ────────────────────────────────────────────────────────────────

    public void TakeDamage(float amount)
    {
        if (_isDead) return;
        if (IsInvulnerable) return;

        _lastDamageTime = Time.time;
        _currentHealth = Mathf.Max(0f, _currentHealth - amount);
        OnHealthChanged?.Invoke(_currentHealth, _maxHealth);

        CameraShaker.Instance?.Shake(_shakeForce);

        if (_hurtSound != null)
            AudioSoundManager.Play(_hurtSound, transform.position);

        if (_currentHealth <= 0f) HandleDeath();
    }

    public void Heal(float amount)
    {
        _currentHealth = Mathf.Min(_maxHealth, _currentHealth + amount);
        OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
    }

    public void IncreaseMaxHealth(float amount)
    {
        _maxHealth += amount;
        _currentHealth += amount;
        OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
    }

    // ── Energy ────────────────────────────────────────────────────────────────

    public void SetEnergy(int amount)
    {
        energy = Mathf.Max(0, amount);
        OnEnergyChanged?.Invoke(energy);
    }

    public void AddEnergy(int delta) => SetEnergy(energy + delta);
    public void RefreshEnergyUI() => OnEnergyChanged?.Invoke(energy);

    // ── Scrap ─────────────────────────────────────────────────────────────────

    public void AddScrap(int amount)
    {
        _scrap = Mathf.Max(0, _scrap + amount);
        OnScrapChanged?.Invoke(_scrap);
    }

    public bool SpendScrap(int amount)
    {
        if (_scrap < amount) return false;
        _scrap -= amount;
        OnScrapChanged?.Invoke(_scrap);
        return true;
    }

    // ── Log ───────────────────────────────────────────────────────────────────

    public void AddLog(int amount)
    {
        _logs = Mathf.Max(0, _logs + amount);
        OnLogChanged?.Invoke(_logs);
    }

    public bool SpendLog(int amount)
    {
        if (_logs < amount) return false;
        _logs -= amount;
        OnLogChanged?.Invoke(_logs);
        return true;
    }

    // ── Energy used by placed weapons ─────────────────────────────────────────

    public int TotalEnergyUsed
    {
        get
        {
            int total = 0;
            foreach (var eq in EquipmentBase.AllPlaced)
            {
                if (eq == null) continue;
                var weapon = eq.GetComponent<WeaponBuildingBase>();
                if (weapon?.weaponData != null)
                    total += weapon.weaponData.energyCost;
            }
            return total;
        }
    }

    // ── Experience ────────────────────────────────────────────────────────────

    public void GainExp(float amount)
    {
        _currentExp += amount;
        while (_currentExp >= _expRequired)
        {
            _currentExp -= _expRequired;
            LevelUp();
        }
        OnExpChanged?.Invoke(_currentExp, _expRequired);
    }

    void LevelUp()
    {
        _currentLevel++;
        _expRequired = Mathf.Round(_expRequired * _expScalingFactor);
        OnLevelUp?.Invoke(_currentLevel);
    }

    // ── Death ─────────────────────────────────────────────────────────────────

    void HandleDeath()
    {
        if (_isDead) return;
        _isDead = true;
        StartCoroutine(DeathSequence());
    }
    protected void PlayDestroyEffect(Vector3 position)
    {
        if (_destroyEffect == null) return;
        EffectManager.Play(_destroyEffect, position, Vector3.up);
    }
    IEnumerator DeathSequence()
    {
        // 1. Launch the pod
        LaunchEscapePod();

        // 2. Wait in real-time (unaffected by timeScale)
        yield return new WaitForSecondsRealtime(_gameOverDelay);
        PlayDestroyEffect(explosionPos.position);
        if (explosionSound != null)
            AudioSoundManager.Play(explosionSound, transform.position);
        // 3. Freeze the game
        Time.timeScale = 0f;
       

        
        // 4. Show Game Over UI
        UIManager.Instance?.ShowGameOver();
    }

    void LaunchEscapePod()
    {
        if (_escapePod == null) return;

        GameObject pod = Instantiate(_escapePod, transform.position, transform.rotation);

        var rb = pod.GetComponent<Rigidbody>();
        if (rb == null) return;

        rb.isKinematic = false;
        Vector3 spread = new Vector3(
            Random.Range(-_podSpread, _podSpread),
            0f,
            Random.Range(-_podSpread, _podSpread));
        rb.AddForce(Vector3.up * _podLaunchForce + spread, ForceMode.VelocityChange);
        if (rocketLaunchSound != null)
            AudioSoundManager.Play(rocketLaunchSound, transform.position);
    }
}