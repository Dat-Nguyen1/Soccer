// BattlePanelController.cs
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;

public class BattlePanelController : MonoBehaviour
{
    [Header("Map Select")]
    [SerializeField] private RectTransform mapContainer;
    [SerializeField] private TextMeshProUGUI mapNameText;
    [SerializeField] private Button playButton;

    [Header("Navigation Buttons")]
    [SerializeField] private Button nextButton;
    [SerializeField] private Button backButton;

    [Header("Map Data")]
    [SerializeField] private MapData[] maps;

    [Header("Settings")]
    [SerializeField] private float cardWidthWithSpacing = 600f;
    [SerializeField] private float snapSpeed = 12f;

    [Header("Scene Reference")]
    [Tooltip("Must match the exact scene name in File > Build Profiles.")]
    [SerializeField] private string gameManagerSceneName = "GameManagerScene";

    [Header("Pending Map Loader")]
    [SerializeField] private PendingMapLoader pendingMapLoader;

    // ── State ─────────────────────────────────────────────────────────────────

    private bool isDragging;
    private float dragStartX;
    private float containerStartX;
    private int currentMapIndex = 0;
    private bool isSnapping = false;
    private float snapTargetX;
    private bool _transitioning;

    // Preload the GameManager scene in the background while player browses maps.
    // Held at 90% (allowSceneActivation = false) so it never goes live on its own.
    // SceneTransitionManager consumes this op and just flips allowSceneActivation.
    private AsyncOperation _preloadOp;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    private void Start()
    {
        playButton.onClick.AddListener(OnPlayPressed);
        nextButton.onClick.AddListener(OnNextPressed);
        backButton.onClick.AddListener(OnBackPressed);

        SnapToMap(currentMapIndex, instant: true);
        UpdateMapName();
        UpdateNavigationButtons();

        // Start preloading GameManager immediately when panel is ready.
        StartPreloadGameManager();
    }

    private void OnEnable()
    {
        // Re-preload if we somehow don't have a valid op (e.g. panel was disabled).
        if (_preloadOp == null)
            StartPreloadGameManager();
    }

    private void OnDisable()
    {
        // If player navigated away without pressing Play, clear the preload
        // so it doesn't silently activate and cause a scene leak.
        CancelPreload();
    }

    // ── Preload GameManager ───────────────────────────────────────────────────

    private void StartPreloadGameManager()
    {
        if (_preloadOp != null) return; // already preloading

        _preloadOp = SceneManager.LoadSceneAsync(gameManagerSceneName);
        if (_preloadOp == null)
        {
            Debug.LogError($"[BattlePanelController] Could not preload '{gameManagerSceneName}'. " +
                           $"Make sure it is added to File > Build Profiles.");
            return;
        }

        // Hold at 90% — scene is fully loaded into memory but NOT activated.
        // SceneTransitionManager will flip this to true when the transition covers the screen.
        _preloadOp.allowSceneActivation = false;

        Debug.Log($"[BattlePanelController] Preloading GameManager scene in background...");
    }

    private void CancelPreload()
    {
        // Unity does not support cancelling LoadSceneAsync.
        // If we have an incomplete preload we must activate then immediately leave,
        // but the cleanest approach is to just let STM handle it — if _preloadOp
        // is valid STM will activate it; if not it will do a fresh load.
        // So we only null the reference here; we do NOT hand it to PendingMapLoader.
        _preloadOp = null;
    }

    // ── Button handlers ───────────────────────────────────────────────────────

    private void OnPlayPressed()
    {
        if (_transitioning || maps == null || maps.Length == 0) return;
        _transitioning = true;
        playButton.interactable = false;

        // Write the selected map so GameManagerBootstrapper knows what to load additively.
        pendingMapLoader.MapSceneRef = maps[currentMapIndex].sceneRef;

        // Give the preload op directly to SceneTransitionManager so it activates
        // the already-loaded scene instead of doing a second LoadSceneAsync call.
        if (_preloadOp != null)
            SceneTransitionManager.Instance.SetPreloadedOp(_preloadOp);
        _preloadOp = null; // STM now owns it

        // Tell STM to transition — it will activate the preloaded op instead of re-loading.
        SceneTransitionManager.Instance.LoadScene(gameManagerSceneName);
    }

    private void OnNextPressed()
    {
        if (currentMapIndex >= maps.Length - 1) return;
        currentMapIndex++;
        SnapToMap(currentMapIndex, instant: false);
        UpdateMapName();
        UpdateNavigationButtons();
    }

    private void OnBackPressed()
    {
        if (currentMapIndex <= 0) return;
        currentMapIndex--;
        SnapToMap(currentMapIndex, instant: false);
        UpdateMapName();
        UpdateNavigationButtons();
    }

    // ── Drag handlers ─────────────────────────────────────────────────────────

    public void OnBeginDrag(BaseEventData data)
    {
        PointerEventData ped = (PointerEventData)data;
        isDragging = true;
        isSnapping = false;
        dragStartX = ped.position.x;
        containerStartX = mapContainer.anchoredPosition.x;
    }

    public void OnDrag(BaseEventData data)
    {
        if (!isDragging) return;
        float delta = ((PointerEventData)data).position.x - dragStartX;
        mapContainer.anchoredPosition =
            new Vector2(containerStartX + delta, mapContainer.anchoredPosition.y);
    }

    public void OnEndDrag(BaseEventData data)
    {
        if (!isDragging) return;
        isDragging = false;
        float delta = ((PointerEventData)data).position.x - dragStartX;

        if (delta < -80f) currentMapIndex = Mathf.Min(currentMapIndex + 1, maps.Length - 1);
        else if (delta > 80f) currentMapIndex = Mathf.Max(currentMapIndex - 1, 0);

        SnapToMap(currentMapIndex, instant: false);
        UpdateMapName();
        UpdateNavigationButtons();
    }

    // ── Snap / Update ─────────────────────────────────────────────────────────

    private void SnapToMap(int index, bool instant)
    {
        snapTargetX = -index * cardWidthWithSpacing;
        if (instant)
            mapContainer.anchoredPosition =
                new Vector2(snapTargetX, mapContainer.anchoredPosition.y);
        else
            isSnapping = true;
    }

    private void Update()
    {
        if (!isSnapping || isDragging) return;

        float newX = Mathf.Lerp(
            mapContainer.anchoredPosition.x, snapTargetX, Time.deltaTime * snapSpeed);
        mapContainer.anchoredPosition = new Vector2(newX, mapContainer.anchoredPosition.y);

        if (Mathf.Abs(newX - snapTargetX) < 0.5f)
        {
            mapContainer.anchoredPosition =
                new Vector2(snapTargetX, mapContainer.anchoredPosition.y);
            isSnapping = false;
        }
    }

    // ── UI helpers ────────────────────────────────────────────────────────────

    private void UpdateMapName()
    {
        if (maps != null && maps.Length > 0)
            mapNameText.text = maps[currentMapIndex].displayName;
    }

    private void UpdateNavigationButtons()
    {
        if (maps == null || maps.Length == 0) return;
        backButton.interactable = currentMapIndex > 0;
        nextButton.interactable = currentMapIndex < maps.Length - 1;
    }
}