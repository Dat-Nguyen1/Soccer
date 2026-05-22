// PendingMapLoader.cs
// Create via: right-click in Project → Create → Game/PendingMapLoader
// Assign this asset in the Inspector on BattlePanelController AND GameManagerBootstrapper.
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;
using UnityEngine.ResourceManagement.AsyncOperations;

[CreateAssetMenu(fileName = "PendingMapLoader", menuName = "Game/PendingMapLoader")]
public class PendingMapLoader : ScriptableObject
{
    // The map scene to load additively inside GameManager.
    public AssetReference MapSceneRef;

    // Preloaded GameManager scene async op — started in BattlePanelController,
    // consumed by SceneTransitionManager so it just activates instead of re-loading.
    [System.NonSerialized]
    public AsyncOperation PreloadedGameManagerOp;
}