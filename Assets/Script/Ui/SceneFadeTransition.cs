using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Singleton that owns a fullscreen black overlay canvas.
/// Call FadeToBlack() before loading a scene, and FadeFromBlack() after.
/// Persists across scenes via DontDestroyOnLoad.
/// </summary>
public class SceneFadeTransition : MonoBehaviour
{
    // ── Singleton ──────────────────────────────────────────────────────────
    public static SceneFadeTransition Instance { get; private set; }

    // ── Inspector ──────────────────────────────────────────────────────────
    [Header("Fade Settings")]
    [SerializeField] private float fadeInDuration = 0.5f;  // black appears
    [SerializeField] private float fadeOutDuration = 0.6f;  // black disappears

    // ── Runtime ───────────────────────────────────────────────────────────
    private CanvasGroup _canvasGroup;
    private bool _isBusy;

    // ── Lifecycle ─────────────────────────────────────────────────────────
    private void Awake()
    {
        // Enforce singleton
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildOverlayCanvas();
    }

    // ── Public API ────────────────────────────────────────────────────────

    /// <summary>
    /// Fades the screen TO black, then invokes <paramref name="onComplete"/>.
    /// Safe to call even if a fade is already running (it will restart).
    /// </summary>
    public void FadeToBlack(Action onComplete = null)
    {
        StopAllCoroutines();
        StartCoroutine(FadeRoutine(0f, 1f, fadeInDuration, onComplete));
    }

    /// <summary>
    /// Fades the screen FROM black back to clear.
    /// Call this from GameplaySceneTransitionController once the scene is ready.
    /// </summary>
    public void FadeFromBlack(Action onComplete = null)
    {
        StopAllCoroutines();
        StartCoroutine(FadeRoutine(1f, 0f, fadeOutDuration, onComplete));
    }

    /// <summary>
    /// Instantly snaps the overlay to fully black (useful to call before
    /// FadeFromBlack so there is no flash on scene load).
    /// </summary>
    public void SetBlackImmediate()
    {
        _canvasGroup.alpha = 1f;
        _canvasGroup.blocksRaycasts = true;
    }

    // ── Internal ──────────────────────────────────────────────────────────

    private IEnumerator FadeRoutine(float from, float to, float duration, Action onComplete)
    {
        _isBusy = true;
        _canvasGroup.blocksRaycasts = true; // block clicks during fade

        float elapsed = 0f;
        _canvasGroup.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime; // unscaled so it works if Time.timeScale == 0
            _canvasGroup.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }

        _canvasGroup.alpha = to;

        // Only block raycasts while the screen is black
        _canvasGroup.blocksRaycasts = (to >= 1f);
        _isBusy = false;

        onComplete?.Invoke();
    }

    /// <summary>
    /// Procedurally builds the fullscreen black canvas so nothing needs to be
    /// set up in the scene — just add this component and it works.
    /// </summary>
    private void BuildOverlayCanvas()
    {
        // Canvas
        var canvasGO = new GameObject("FadeOverlayCanvas");
        canvasGO.transform.SetParent(transform);

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999; // always on top

        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        // CanvasGroup for alpha control
        _canvasGroup = canvasGO.AddComponent<CanvasGroup>();
        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;
        _canvasGroup.interactable = false;

        // Black image that fills the whole canvas
        var imageGO = new GameObject("BlackOverlay");
        imageGO.transform.SetParent(canvasGO.transform, false);

        var rect = imageGO.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var image = imageGO.AddComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = true;
    }
}