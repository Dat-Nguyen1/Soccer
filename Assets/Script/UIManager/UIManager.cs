using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Dependencies")]
    [SerializeField] PlayerStatsManager _stats;

    [Header("Health UI")]
    [SerializeField] Image _healthBarFill;
    [SerializeField] TMP_Text _healthText;

    [Header("Energy UI")]
    [SerializeField] TMP_Text _energyText;
    [SerializeField] Image _energyBackground;
    [SerializeField] float _alarmDuration = 2f;
    [SerializeField] float _alarmFlashRate = 0.15f;

    [Header("Scrap UI")]
    [SerializeField] TMP_Text _scrapText;

    [Header("Log UI")]
    [SerializeField] TMP_Text _logText;

    [Header("EXP UI")]
    [SerializeField] Image _expBarFill;
    [SerializeField] TMP_Text _expText;
    [SerializeField] TMP_Text _levelText;

    [Header("Kill Counter UI")]
    [SerializeField] TMP_Text _killCountText;

    [Header("Timer UI")]
    [SerializeField] TMP_Text _timerText;

    [Header("Level-Up Feedback")]
    [SerializeField] GameObject _levelUpPopup;
    [SerializeField] float _popupDuration = 2f;

    [Header("Reward Panel")]
    [SerializeField] GameObject _rewardPanelRoot;
    [SerializeField] RewardPanelController _rewardPanelController;

    [Header("Pause Menu")]
    [SerializeField] GameObject _pauseMenuRoot;
    [SerializeField] Button _pauseButton;

    [Header("Game Over Panel")]
    [SerializeField] GameOverPanelController _gameOverPanel;

    [Header("Hide During Reward")]
    [SerializeField] GameObject[] _uiToHide;

    [Header("Building Mode")]
    [SerializeField] bool _useBuildingModeRewards = true;

    int _killCount;

    Coroutine _alarmCoroutine;
    static readonly Color _alarmColorA = Color.red;
    static readonly Color _alarmColorB = Color.white;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (_stats == null) _stats = FindObjectOfType<PlayerStatsManager>();
        if (_stats == null)
        {
            Debug.LogError("[UIManager] No PlayerStatsManager found!");
            enabled = false;
            return;
        }

        if (_scrapText != null) _scrapText.text = "0";
        if (_logText != null) _logText.text = "0";
        if (_levelUpPopup != null) _levelUpPopup.SetActive(false);
        if (_rewardPanelRoot != null) _rewardPanelRoot.SetActive(false);
        if (_pauseMenuRoot != null) _pauseMenuRoot.SetActive(false);
        if (_levelText != null) _levelText.text = $"Lv. {_stats.CurrentLevel}";

        // GameOverPanelController hides itself in its own Awake — don't touch it here

        RefreshEnergyText(_stats.CurrentEnergy);
        RefreshTimerVisibility();
    }

    void OnEnable()
    {
        if (_stats == null) return;
        _stats.OnHealthChanged += HandleHealthChanged;
        _stats.OnEnergyChanged += HandleEnergyChanged;
        _stats.OnExpChanged += HandleExpChanged;
        _stats.OnLevelUp += HandleLevelUp;
        _stats.OnScrapChanged += HandleScrapChanged;
        _stats.OnLogChanged += HandleLogChanged;

        BaseEnemy.OnAnyEnemyDied += HandleEnemyKilled;

        if (_rewardPanelController != null)
            _rewardPanelController.OnPanelExited += OnPanelExited;

        if (_pauseButton != null)
            _pauseButton.onClick.AddListener(OnPauseButtonClicked);
    }

    void OnDisable()
    {
        if (_stats == null) return;
        _stats.OnHealthChanged -= HandleHealthChanged;
        _stats.OnEnergyChanged -= HandleEnergyChanged;
        _stats.OnExpChanged -= HandleExpChanged;
        _stats.OnLevelUp -= HandleLevelUp;
        _stats.OnScrapChanged -= HandleScrapChanged;
        _stats.OnLogChanged -= HandleLogChanged;

        BaseEnemy.OnAnyEnemyDied -= HandleEnemyKilled;

        if (_rewardPanelController != null)
            _rewardPanelController.OnPanelExited -= OnPanelExited;

        if (_pauseButton != null)
            _pauseButton.onClick.RemoveListener(OnPauseButtonClicked);
    }

    // ── Pause ─────────────────────────────────────────────────────────────────

    void OnPauseButtonClicked() => GameManager.Instance?.SetState(GameManager.GameState.Paused);

    // ── Game state callback ───────────────────────────────────────────────────

    public void OnGameStateChanged(GameManager.GameState state)
    {
        bool isPlaying = state == GameManager.GameState.Playing;
        bool isPaused = state == GameManager.GameState.Paused;
        bool isReward = state == GameManager.GameState.RewardScreen;

        // ✅ Keep this — PauseMenuController.OnEnable fires the scale-in automatically.
        if (_pauseMenuRoot != null)
            _pauseMenuRoot.SetActive(isPaused);

        foreach (var ui in _uiToHide)
            if (ui != null) ui.SetActive(!isReward);

        if (_pauseButton != null)
            _pauseButton.gameObject.SetActive(isPlaying);

        if (isReward) OpenRewardPanel();
    }

    // ── Timer UI ──────────────────────────────────────────────────────────────

    void HandleEnemyKilled()
    {
        _killCount++;
        if (_killCountText != null)
            _killCountText.text = $"{_killCount}";
    }

    public void SetTimerDisplay(string mmss)
    {
        if (_timerText != null) _timerText.text = mmss;
    }

    public void RefreshTimerVisibility()
    {
        if (_timerText == null) return;
        bool timerMode = GameManager.Instance != null && GameManager.Instance.UseTimerReward;
        _timerText.gameObject.SetActive(timerMode);
    }

    // ── Stat handlers ─────────────────────────────────────────────────────────

    void HandleHealthChanged(float current, float max)
    {
        if (_healthBarFill != null) _healthBarFill.fillAmount = max > 0f ? current / max : 0f;
        if (_healthText != null) _healthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }

    void HandleEnergyChanged(int current) => RefreshEnergyText(current);

    void HandleScrapChanged(int current)
    {
        if (_scrapText != null) _scrapText.text = $"{current}";
    }

    void HandleLogChanged(int current)
    {
        if (_logText != null) _logText.text = $"{current}";
    }

    void HandleExpChanged(float current, float required)
    {
        if (_expBarFill != null) _expBarFill.fillAmount = required > 0f ? current / required : 0f;
        if (_expText != null) _expText.text = $"{Mathf.FloorToInt(current)} / {Mathf.FloorToInt(required)}";
    }

    void HandleLevelUp(int newLevel)
    {
        if (_levelText != null) _levelText.text = $"Lv. {newLevel}";
        if (GameManager.Instance != null && !GameManager.Instance.UseTimerReward)
            if (_levelUpPopup != null) StartCoroutine(ShowLevelUpPopup());
    }

    // ── Energy alarm ──────────────────────────────────────────────────────────

    public void TriggerEnergyAlarm()
    {
        if (_alarmCoroutine != null) StopCoroutine(_alarmCoroutine);
        _alarmCoroutine = StartCoroutine(EnergyAlarmRoutine());
    }

    IEnumerator EnergyAlarmRoutine()
    {
        float elapsed = 0f;
        bool toggle = false;
        while (elapsed < _alarmDuration)
        {
            SetEnergyUIColor(toggle ? _alarmColorA : _alarmColorB);
            toggle = !toggle;
            yield return new WaitForSecondsRealtime(_alarmFlashRate);
            elapsed += _alarmFlashRate;
        }
        SetEnergyUIColor(Color.white);
        _alarmCoroutine = null;
    }

    void SetEnergyUIColor(Color c)
    {
        if (_energyText != null) _energyText.color = c;
        if (_energyBackground != null) _energyBackground.color = c;
    }

    void RefreshEnergyText(int current)
    {
        if (_energyText == null || _stats == null) return;
        _energyText.text = $"{_stats.TotalEnergyUsed} / {current}";
    }

    // ── Reward panel ──────────────────────────────────────────────────────────

    void OpenRewardPanel()
    {
        if (_rewardPanelRoot == null || _rewardPanelController == null) return;

        _rewardPanelRoot.SetActive(true);
        foreach (var ui in _uiToHide)
            if (ui != null) ui.SetActive(false);

        if (_useBuildingModeRewards)
            _rewardPanelController.SpawnBuildingCards(null);
        else
        {
            var rewards = new System.Collections.Generic.List<RewardData>
            {
                new RewardData { name = "Attack Up", description = "+10 Attack" },
                new RewardData { name = "Shield",    description = "+5 Defense"  },
                new RewardData { name = "Max HP",    description = "+20 HP"      },
                new RewardData { name = "Speed",     description = "+15 Speed"   },
            };
            _rewardPanelController.SpawnCards(rewards);
        }
    }

    void OnPanelExited()
    {
        if (_rewardPanelRoot != null) _rewardPanelRoot.SetActive(false);
        foreach (var ui in _uiToHide)
            if (ui != null) ui.SetActive(true);
    }

    public void OnExitButtonClicked() => _rewardPanelController?.OnExitClicked();

    // ── Game Over ─────────────────────────────────────────────────────────────

    public void ShowGameOver()
    {
        if (_gameOverPanel == null)
        {
            Debug.LogError("[UIManager] _gameOverPanel not assigned!");
            return;
        }

        // Hide HUD
        foreach (var ui in _uiToHide)
            if (ui != null) ui.SetActive(false);

        float survivalTime = GameManager.Instance != null ? GameManager.Instance.TotalElapsed : 0f;
        _gameOverPanel.Show(_killCount, survivalTime);
    }

    // ── Level-up popup ────────────────────────────────────────────────────────

    IEnumerator ShowLevelUpPopup()
    {
        _levelUpPopup.SetActive(true);
        yield return new WaitForSecondsRealtime(_popupDuration);
        _levelUpPopup.SetActive(false);
    }
}