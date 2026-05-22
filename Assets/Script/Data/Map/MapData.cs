// MapData.cs
// Create via: right-click in Project → Create → Game/MapData
using UnityEngine;
using UnityEngine.AddressableAssets;

[CreateAssetMenu(fileName = "MapData", menuName = "Game/MapData")]
public class MapData : ScriptableObject
{
    [Tooltip("Name shown in the Battle Panel UI, e.g. 'Desert Dunes'.")]
    public string displayName;

    [Tooltip("Drag the map's scene asset here. The scene must be marked Addressable. " +
             "Do NOT add map scenes to Build Settings — they are loaded additively " +
             "by GameManagerBootstrapper via Addressables.")]
    public AssetReference sceneRef;

    [Tooltip("Thumbnail sprite shown on the map selection card.")]
    public Sprite previewSprite;
}