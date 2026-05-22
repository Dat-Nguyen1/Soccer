// SceneTransitionManager.cs
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [SerializeField] private RectTransform transitionPanel;
    [SerializeField] private float duration = 0.45f;
    [SerializeField] private float holdDuration = 0.1f;

    public float Duration => duration;

    // Injected by BattlePanelController via PendingMapLoader before calling LoadScene().
    // If set, TransitionRoutine activates this instead of starting a new load.
    private AsyncOperation _pendingPreloadOp;

    private float PanelWidth => transitionPanel != null && transitionPanel.rect.width > 0
        ? transitionPanel.rect.width
        : Screen.width;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (transitionPanel != null &&
            transitionPanel.transform.root != transform)
        {
            transitionPanel.transform.SetParent(transform, worldPositionStays: false);
        }
    }

    private void Start()
    {
        if (transitionPanel != null)
            transitionPanel.anchoredPosition = new Vector2(PanelWidth, 0);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Optionally inject a preloaded AsyncOperation before calling LoadScene().
    /// SceneTransitionManager will activate it instead of starting a new load.
    /// </summary>
    public void SetPreloadedOp(AsyncOperation op)
    {
        _pendingPreloadOp = op;
    }

    /// <summary>Load a plain build-settings scene with a slide transition.</summary>
    public void LoadScene(string sceneName, Action onCovered = null)
    {
        if (!ValidatePanel()) return;
        StartCoroutine(TransitionRoutine(sceneName, onCovered));
    }

    /// <summary>Load an Addressable scene by AssetReference with a slide transition.</summary>
    public void LoadSceneAddressable(AssetReference sceneRef, Action onCovered = null)
    {
        if (!ValidatePanel()) return;
        StartCoroutine(TransitionRoutineAddressableRef(sceneRef, onCovered));
    }

    /// <summary>Slide the panel back off screen to reveal the new scene.</summary>
    public void Reveal()
    {
        if (!ValidatePanel()) return;
        StartCoroutine(RevealRoutine());
    }

    // ── Transition routines ───────────────────────────────────────────────────

    private IEnumerator TransitionRoutine(string sceneName, Action onCovered)
    {
        yield return StartCoroutine(CoverRoutine());
        onCovered?.Invoke();
        yield return StartCoroutine(HoldRoutine());

        // If a preload op was injected, reuse it — just flip allowSceneActivation.
        // This avoids a double-load (preloaded scene + new load = two GameManagers).
        if (_pendingPreloadOp != null)
        {
            AsyncOperation op = _pendingPreloadOp;
            _pendingPreloadOp = null;

            // Wait for it to reach 90% in case it isn't there yet.
            while (op.progress < 0.9f) yield return null;

            // Activate — scene goes live instantly since data is already in RAM.
            op.allowSceneActivation = true;

            Debug.Log("[SceneTransitionManager] Activated preloaded scene.");
        }
        else
        {
            // No preload — fresh load (editor direct-play, or fallback).
            Debug.Log($"[SceneTransitionManager] No preload found, loading '{sceneName}' fresh.");
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            if (op == null)
            {
                Debug.LogError($"[SceneTransitionManager] Scene '{sceneName}' not found in " +
                               $"build settings. Add it via File > Build Profiles.");
                yield break;
            }

            op.allowSceneActivation = false;
            while (op.progress < 0.9f) yield return null;
            op.allowSceneActivation = true;
        }

        yield return null;
        yield return null;
    }

    private IEnumerator TransitionRoutineAddressableRef(AssetReference sceneRef, Action onCovered)
    {
        yield return StartCoroutine(CoverRoutine());
        onCovered?.Invoke();
        yield return StartCoroutine(HoldRoutine());

        var handle = sceneRef.LoadSceneAsync(LoadSceneMode.Single, activateOnLoad: false);
        yield return handle;

        if (handle.Status != AsyncOperationStatus.Succeeded)
        {
            Debug.LogError("[SceneTransitionManager] Failed to load Addressable scene ref.");
            yield break;
        }

        yield return handle.Result.ActivateAsync();

        yield return null;
        yield return null;
    }

    private IEnumerator RevealRoutine()
    {
        Canvas.ForceUpdateCanvases();

        float panelW = PanelWidth;
        Vector2 centre = Vector2.zero;
        Vector2 offLeft = new Vector2(-panelW, 0);

        transitionPanel.anchoredPosition = centre;
        yield return null;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            transitionPanel.anchoredPosition = Vector2.Lerp(centre, offLeft, t);
            yield return null;
        }

        transitionPanel.anchoredPosition = new Vector2(panelW, 0);
    }

    // ── Shared sub-routines ───────────────────────────────────────────────────

    private IEnumerator CoverRoutine()
    {
        Canvas.ForceUpdateCanvases();

        float panelW = PanelWidth;
        Vector2 offRight = new Vector2(panelW, 0);
        Vector2 centre = Vector2.zero;

        transitionPanel.anchoredPosition = offRight;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            transitionPanel.anchoredPosition = Vector2.Lerp(offRight, centre, t);
            yield return null;
        }

        transitionPanel.anchoredPosition = centre;
        yield return null;
    }

    private IEnumerator HoldRoutine()
    {
        float elapsed = 0f;
        while (elapsed < holdDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private bool ValidatePanel()
    {
        if (transitionPanel != null) return true;
        Debug.LogError("[SceneTransitionManager] transitionPanel is null.");
        return false;
    }
}