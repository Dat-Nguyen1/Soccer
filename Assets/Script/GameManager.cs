using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum GameState { Loading, Playing, RewardScreen, Paused, GameOver }
    public GameState CurrentState { get; private set; } = GameState.Loading;

    [Header("References")]
    [SerializeField] RewardPanelController _rewardPanel;
    [SerializeField] CM_CameraManager _cameraManager;
    [SerializeField] PlayerMovement _playerMovement;
    [SerializeField] PlayerRagdollController _ragdollController;

    [Header("Reward Mode")]
    [Tooltip("True = reward every X seconds. False = reward on level-up (exp-based).")]
    [SerializeField] bool _useTimerReward = false;
    public bool UseTimerReward => _useTimerReward;

    [Header("Timer Reward (active when _useTimerReward = true)")]
    [SerializeField] float _rewardInterval = 30f;

    float _totalElapsed = 0f;
    bool _timerRewardPending = false;

    // ── Unity ─────────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (!_useTimerReward)
        {
            if (PlayerStatsManager.Instance != null)
                PlayerStatsManager.Instance.OnLevelUp += OnLevelUp;
            else
                Debug.LogError("[GameManager] PlayerStatsManager not found!");
        }

        if (_rewardPanel != null)
            _rewardPanel.OnPanelExited += ResumeGame;
        else
            Debug.LogError("[GameManager] RewardPanelController not assigned!");

        if (_ragdollController != null)
            _ragdollController.OnDeathSequenceComplete += OnDeathSequenceComplete;
        else
            Debug.LogWarning("[GameManager] PlayerRagdollController not assigned — Game Over will be triggered directly by PlayerStatsManager.");

        UIManager.Instance?.RefreshTimerVisibility();
    }

    void Update()
    {
        if (CurrentState != GameState.Playing) return;
        if (!_useTimerReward) return;
        if (_timerRewardPending) return;

        _totalElapsed += Time.deltaTime;

        int totalSeconds = Mathf.FloorToInt(_totalElapsed);
        UIManager.Instance?.SetTimerDisplay($"{totalSeconds / 60:00}:{totalSeconds % 60:00}");

        if (_totalElapsed % _rewardInterval < Time.deltaTime)
        {
            _timerRewardPending = true;
            SetState(GameState.RewardScreen);
        }
    }

    void OnDestroy()
    {
        if (PlayerStatsManager.Instance != null)
            PlayerStatsManager.Instance.OnLevelUp -= OnLevelUp;

        if (_rewardPanel != null)
            _rewardPanel.OnPanelExited -= ResumeGame;

        if (_ragdollController != null)
            _ragdollController.OnDeathSequenceComplete -= OnDeathSequenceComplete;
    }

    // ── Called by GameManagerBootstrapper after the map is live ───────────────

    public void BeginPlay()
    {
        if (CurrentState != GameState.Loading)
        {
            Debug.LogWarning("[GameManager] BeginPlay called but not in Loading state.");
            return;
        }

        CurrentState = GameState.Playing;

        if (_playerMovement != null)
        {
            _playerMovement.SetKinematic(false);
            _playerMovement.SetPaused(false);
        }

        _cameraManager?.RestoreDefaultCam();
        UIManager.Instance?.OnGameStateChanged(GameState.Playing);

        Debug.Log("[GameManager] BeginPlay — game started.");
    }

    // ── State transitions ─────────────────────────────────────────────────────

    void OnLevelUp(int level) => SetState(GameState.RewardScreen);
    void OnDeathSequenceComplete() => SetState(GameState.GameOver);

    void ResumeGame()
    {
        _timerRewardPending = false;
        SetState(GameState.Playing);
    }

    public void SetState(GameState newState)
    {
        // Block any state changes while loading (except the Playing transition)
        if (CurrentState == GameState.Loading && newState != GameState.Playing)
        {
            Debug.LogWarning($"[GameManager] Blocked SetState({newState}) — still loading.");
            return;
        }

        // Never leave GameOver via normal transitions
        if (CurrentState == GameState.GameOver)
        {
            Debug.LogWarning($"[GameManager] Blocked SetState({newState}) — already in GameOver.");
            return;
        }

        if (CurrentState == newState) return;
        CurrentState = newState;

        bool isPaused = newState == GameState.Paused;
        bool isReward = newState == GameState.RewardScreen;
        bool isGameOver = newState == GameState.GameOver;
        bool freeze = isPaused || isReward || isGameOver;

        if (_playerMovement != null)
        {
            _playerMovement.SetPaused(freeze);
            _playerMovement.SetKinematic(isReward || isGameOver);
        }

        PlayerBuildingManager.Instance?.SetAllBulletsPaused(freeze);

        if (isReward || isGameOver) _cameraManager?.ActivateOrbitCam();
        if (newState == GameState.Playing) _cameraManager?.RestoreDefaultCam();

        UIManager.Instance?.OnGameStateChanged(newState);

        Debug.Log($"[GameManager] State → {newState}");
    }

    // ── Public helpers ────────────────────────────────────────────────────────

    public bool IsPlaying => CurrentState == GameState.Playing;
    public float TotalElapsed => _totalElapsed;

    public void ResumeFromPause() => SetState(GameState.Playing);

    public void QuitToMainMenu()
    {
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("MainMenuScene");
    }
}