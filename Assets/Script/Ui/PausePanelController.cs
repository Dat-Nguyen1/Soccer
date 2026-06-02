// PausePanelController.cs
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// Hierarchy: PausePanelController (this script) -> PausePanel (child with UI buttons)
///
/// - Pause  : sets Time.timeScale = 0, animates PausePanel scale 0 -> 1
/// - Resume : animates PausePanel scale 1 -> 0, then sets Time.timeScale = 1
/// - Restart: restores time scale then reloads the active scene
/// - Quit   : restores time scale then quits (returns to main menu if a scene name is set)
/// </summary>
public class PausePanelController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The immediate child GameObject that contains all pause-menu UI.")]
    [SerializeField] private RectTransform pausePanel;

    [Header("Buttons")]
    [Tooltip("The pause button in the gameplay HUD.")]
    [SerializeField] private Button pauseButton;
    [Tooltip("The Resume button inside PausePanel.")]
    [SerializeField] private Button resumeButton;
    [Tooltip("The Restart button inside PausePanel.")]
    [SerializeField] private Button restartButton;
    [Tooltip("The Quit button inside PausePanel.")]
    [SerializeField] private Button quitButton;

    [Header("Animation")]
    [SerializeField] private float animDuration = 0.35f;
    [SerializeField] private Ease openEase = Ease.OutBack;
    [SerializeField] private Ease closeEase = Ease.InBack;

    [Header("Quit Destination (optional)")]
    [Tooltip("Leave blank to call Application.Quit(). Fill in a scene name to load that scene instead.")]
    [SerializeField] private string mainMenuSceneName = "";

    // ── internal state ──────────────────────────────────────────────────────
    private bool isPaused = false;
    private Tween currentTween;

    // ── Unity lifecycle ─────────────────────────────────────────────────────
    private void Awake()
    {
        if (pausePanel == null)
        {
            Debug.LogError("[PausePanelController] PausePanel reference not assigned!", this);
            return;
        }

        // Wire buttons assigned directly in the Inspector
        if (pauseButton != null) pauseButton.onClick.AddListener(OnPausePressed);
        if (resumeButton != null) resumeButton.onClick.AddListener(OnResumePressed);
        if (restartButton != null) restartButton.onClick.AddListener(OnRestartPressed);
        if (quitButton != null) quitButton.onClick.AddListener(OnQuitPressed);

        // Start hidden and scaled to zero
        pausePanel.localScale = Vector3.zero;
        pausePanel.gameObject.SetActive(false);
    }

    // ── Public API (wire buttons here OR call from GameplayUIController) ─────

    /// <summary>Called by the Pause button.</summary>
    public void OnPausePressed()
    {
        if (isPaused) return;
        Pause();
    }

    /// <summary>Called by the Resume button inside the pause panel.</summary>
    public void OnResumePressed()
    {
        if (!isPaused) return;
        Resume(() =>
        {
            // nothing extra needed after resume
        });
    }

    /// <summary>Called by the Restart button inside the pause panel.</summary>
    public void OnRestartPressed()
    {
        Resume(() =>
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        });
    }

    /// <summary>Called by the Quit button inside the pause panel.</summary>
    public void OnQuitPressed()
    {
        Resume(() =>
        {
            if (!string.IsNullOrEmpty(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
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

    private void Pause()
    {
        isPaused = true;
        Time.timeScale = 0f;

        pausePanel.gameObject.SetActive(true);
        pausePanel.localScale = Vector3.zero;

        KillCurrentTween();
        // Use SetUpdate(true) so DOTween runs while timeScale == 0
        currentTween = pausePanel
            .DOScale(Vector3.one, animDuration)
            .SetEase(openEase)
            .SetUpdate(true);
    }

    private void Resume(System.Action onComplete)
    {
        KillCurrentTween();
        currentTween = pausePanel
            .DOScale(Vector3.zero, animDuration)
            .SetEase(closeEase)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                pausePanel.gameObject.SetActive(false);
                isPaused = false;
                Time.timeScale = 1f;
                onComplete?.Invoke();
            });
    }

    private void KillCurrentTween()
    {
        if (currentTween != null && currentTween.IsActive())
            currentTween.Kill();
    }

    // Safety net: always restore timeScale if this object is destroyed mid-pause
    private void OnDestroy()
    {
        if (isPaused) Time.timeScale = 1f;
    }
}