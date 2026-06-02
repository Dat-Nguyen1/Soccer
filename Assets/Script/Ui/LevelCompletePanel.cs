// LevelCompletePanel.cs
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// Hierarchy: LevelCompletePanel (this script)
///               └── Panel (RectTransform with UI)
///                     ├── NextLevelButton
///                     └── QuitButton
///
/// Call LevelCompletePanel.Instance.Show() from anywhere (e.g. LevelGate).
/// </summary>
public class LevelCompletePanel : MonoBehaviour
{
    public static LevelCompletePanel Instance { get; private set; }

    [Header("References")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private Button nextLevelButton;
    [SerializeField] private Button quitButton;

    [Header("Animation")]
    [SerializeField] private float animDuration = 0.35f;
    [SerializeField] private Ease openEase = Ease.OutBack;

    [Header("Quit Destination (optional)")]
    [Tooltip("Leave blank to quit the application. Fill in a scene name to go to main menu.")]
    [SerializeField] private string mainMenuSceneName = "";
    [SerializeField]  SoundDefinition levlCompleteSound;
    private Tween currentTween;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (panel == null)
        {
            Debug.LogError("[LevelCompletePanel] Panel reference not assigned!", this);
            return;
        }

        // Start hidden
        panel.localScale = Vector3.zero;
        panel.gameObject.SetActive(false);

        if (nextLevelButton != null) nextLevelButton.onClick.AddListener(OnNextLevelPressed);
        if (quitButton != null) quitButton.onClick.AddListener(OnQuitPressed);
    }

    // ── Public API ───────────────────────────────────────────────────────────

    /// <param name="completedLevelIndex">The zero-based index of the level just finished.</param>
    public void Show(int completedLevelIndex)
    {
        AudioSoundManager.Play(levlCompleteSound, transform.position);
        Debug.Log($"[LevelCompletePanel] Show called with index: {completedLevelIndex}");
        Debug.Log($"[LevelCompletePanel] LevelProgressManager.Instance is null: {LevelProgressManager.Instance == null}");
        // Save progress immediately so it persists even if the player quits next
        if (LevelProgressManager.Instance != null)
            LevelProgressManager.Instance.UnlockNextLevel(completedLevelIndex);

        Time.timeScale = 0f;

        panel.gameObject.SetActive(true);
        panel.localScale = Vector3.zero;

        KillCurrentTween();
        currentTween = panel
            .DOScale(Vector3.one, animDuration)
            .SetEase(openEase)
            .SetUpdate(true); // runs while timeScale == 0
    }

    // ── Button handlers ──────────────────────────────────────────────────────

    private void OnNextLevelPressed()
    {
        Hide(() =>
        {
            Time.timeScale = 1f;

            TimeStopController.Instance?.ForceResume();

            LevelManager.Instance.LoadNextLevel();
        });
    }

    private void OnQuitPressed()
    {
        Hide(() =>
        {
            Time.timeScale = 1f;

            if (!string.IsNullOrEmpty(mainMenuSceneName))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(mainMenuSceneName);
            }
            else
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        });
    }

    // ── Private helpers ──────────────────────────────────────────────────────

    private void Hide(System.Action onComplete)
    {
        KillCurrentTween();
        currentTween = panel
            .DOScale(Vector3.zero, animDuration * 0.75f)
            .SetEase(Ease.InBack)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                panel.gameObject.SetActive(false);
                onComplete?.Invoke();
            });
    }

    private void KillCurrentTween()
    {
        if (currentTween != null && currentTween.IsActive())
            currentTween.Kill();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (Time.timeScale == 0f) Time.timeScale = 1f;
    }
}