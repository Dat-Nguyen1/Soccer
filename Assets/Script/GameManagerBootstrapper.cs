// GameManagerBootstrapper.cs
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using System.Collections;

public class GameManagerBootstrapper : MonoBehaviour
{
    [SerializeField] private PendingMapLoader pendingMapLoader;
    [SerializeField] private AssetReference fallbackMapScene;

    [Tooltip("Assign the SceneTransitionManager prefab here. Only used when playing " +
             "this scene directly in the editor (no start/boot scene loaded first).")]
    [SerializeField] private GameObject sceneTransitionManagerPrefab;

    private AsyncOperationHandle<SceneInstance> _mapHandle;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    private void Awake()
    {
        // Freeze physics immediately — player can't fall while panel is closed.
        Time.timeScale = 0f;
        Application.backgroundLoadingPriority = ThreadPriority.High;
        EnsureSceneTransitionManager();
    }

    private void Start()
    {
        AssetReference mapRef = pendingMapLoader != null ? pendingMapLoader.MapSceneRef : null;

        if (pendingMapLoader != null)
        {
            pendingMapLoader.MapSceneRef = null;
            pendingMapLoader.PreloadedGameManagerOp = null; // already consumed by STM
        }

        if (mapRef == null || !mapRef.RuntimeKeyIsValid())
        {
            if (fallbackMapScene != null && fallbackMapScene.RuntimeKeyIsValid())
            {
                Debug.LogWarning("[GameManagerBootstrapper] No pending map — using fallback.");
                mapRef = fallbackMapScene;
            }
            else
            {
                Debug.LogWarning("[GameManagerBootstrapper] No map configured.");
                BeginPlayWhenReady();
                return;
            }
        }

        StartCoroutine(LoadMapThenPlay(mapRef));
    }

    // ── Map loading (additive — GameManager scene is already active) ──────────

    private IEnumerator LoadMapThenPlay(AssetReference mapRef)
    {
        // activateOnLoad: true — screen is already covered by the transition panel
        // so the player can't see the map popping in. More importantly, setting
        // activateOnLoad:false BLOCKS the entire Addressables async queue, which
        // causes the stutter/slow load you see. Let it load and activate freely.
        _mapHandle = mapRef.LoadSceneAsync(LoadSceneMode.Additive, activateOnLoad: true);
        yield return _mapHandle;

        if (_mapHandle.Status != AsyncOperationStatus.Succeeded)
        {
            Debug.LogError("[GameManagerBootstrapper] Failed to load map scene. " +
                           "Check the AssetReference is marked Addressable and built.");
            Application.backgroundLoadingPriority = ThreadPriority.BelowNormal;
            Time.timeScale = 1f;
            yield break;
        }

        Debug.Log("[GameManagerBootstrapper] Map loaded and activated.");
        yield return null;
        yield return null;

        BeginPlayWhenReady();
    }

    // ── Begin play ────────────────────────────────────────────────────────────

    private void BeginPlayWhenReady()
    {
        Application.backgroundLoadingPriority = ThreadPriority.BelowNormal;

        if (PlayerMovement.Instance != null)
        {
            PlayerMovement.Instance.SetKinematic(false);
            PlayerMovement.Instance.StopImmediately();
        }

        Time.timeScale = 1f;
        GameManager.Instance?.BeginPlay();
        SceneTransitionManager.Instance?.Reveal();
    }

    // ── Cleanup ───────────────────────────────────────────────────────────────

    public void UnloadMap()
    {
        if (_mapHandle.IsValid())
            Addressables.UnloadSceneAsync(_mapHandle);
    }

    // ── Editor direct-play support ────────────────────────────────────────────

    private void EnsureSceneTransitionManager()
    {
        if (SceneTransitionManager.Instance != null) return;

        if (sceneTransitionManagerPrefab != null)
        {
            Instantiate(sceneTransitionManagerPrefab);
            Debug.Log("[GameManagerBootstrapper] SceneTransitionManager instantiated from prefab.");
        }
        else
        {
            Debug.LogWarning("[GameManagerBootstrapper] No SceneTransitionManager prefab assigned.");
        }
    }
}