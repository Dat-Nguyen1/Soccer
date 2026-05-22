using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PauseMenuController : MonoBehaviour
{
    [Header("Pause Menu Buttons")]
    [SerializeField] private Button _resumeButton;
    [SerializeField] private Button _mainMenuButton;

    [Header("Music")]
    [Tooltip("Crossfades in when the player quits to the main menu.")]
    [SerializeField] private MusicDefinition _mainMenuMusicDef;

    [Header("Animation")]
    [SerializeField] private float _openDuration = 0.25f;
    [SerializeField] private float _closeDuration = 0.20f;

    // The panel root this script sits on (set in Awake so UIManager
    // can just call SetActive(true) and the animation fires automatically).
    private RectTransform _rect;
    private Coroutine _animCoroutine;

    void Awake()
    {
        _rect = GetComponent<RectTransform>();
        // Start hidden and scaled-down so the first SetActive(true) looks clean.
        _rect.localScale = Vector3.zero;
    }

    void OnEnable()
    {
        // Fires every time UIManager does _pauseMenuRoot.SetActive(true).
        PlayAnim(_openDuration, Vector3.zero, Vector3.one);

        _resumeButton.onClick.AddListener(OnResumeClicked);
        _mainMenuButton.onClick.AddListener(OnMainMenuClicked);
    }

    void OnDisable()
    {
        _resumeButton.onClick.RemoveListener(OnResumeClicked);
        _mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);
    }

    // ── Button handlers ───────────────────────────────────────────────────────

    void OnResumeClicked()
    {
        // Scale down first, then resume — hides the panel before unpausing.
        if (_animCoroutine != null) StopCoroutine(_animCoroutine);
        _animCoroutine = StartCoroutine(CloseAndResume());
    }

    void OnMainMenuClicked()
    {
        if (_mainMenuMusicDef != null)
            MusicManager.Play(_mainMenuMusicDef);

        GameManager.Instance?.QuitToMainMenu();
    }

    // ── Animation helpers ─────────────────────────────────────────────────────

    IEnumerator CloseAndResume()
    {
        yield return ScaleTo(Vector3.zero, _closeDuration);
        // SetActive(false) is handled inside GameManager via UIManager's
        // OnGameStateChanged → _pauseMenuRoot.SetActive(false).
        // We just resume; UIManager will hide the panel.
        GameManager.Instance?.ResumeFromPause();
    }

    void PlayAnim(float duration, Vector3 from, Vector3 to)
    {
        if (_animCoroutine != null) StopCoroutine(_animCoroutine);
        _animCoroutine = StartCoroutine(ScaleFromTo(from, to, duration));
    }

    IEnumerator ScaleTo(Vector3 target, float duration)
    {
        yield return ScaleFromTo(_rect.localScale, target, duration);
    }

    IEnumerator ScaleFromTo(Vector3 from, Vector3 to, float duration)
    {
        _rect.localScale = from;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;  // unscaled so it works while paused
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            _rect.localScale = Vector3.LerpUnclamped(from, to, t);
            yield return null;
        }
        _rect.localScale = to;
        _animCoroutine = null;
    }
}