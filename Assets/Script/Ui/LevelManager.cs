using UnityEngine;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [SerializeField] private Transform levelRoot;
    [SerializeField] private Transform player;

    [Header("All Level Prefabs — must match LevelSelectionPanel order")]
    [SerializeField] private GameObject[] levelPrefabs;

    private GameObject currentLevelInstance;
    private int currentLevelIndex;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        SpawnLevel(LevelLoadRequest.PendingIndex);
    }

    public void LoadNextLevel()
    {
        int nextIndex = currentLevelIndex + 1;

        if (nextIndex >= levelPrefabs.Length)
        {
            Debug.LogWarning("[LevelManager] No more levels.");
            return;
        }

        if (SceneFadeTransition.Instance != null)
        {
            SceneFadeTransition.Instance.FadeToBlack(onComplete: () =>
            {
                SpawnLevel(nextIndex);
                SceneFadeTransition.Instance.FadeFromBlack();
            });
        }
        else
        {
            SpawnLevel(nextIndex);
        }
    }

    private void SpawnLevel(int index)
    {
        if (index < 0 || index >= levelPrefabs.Length || levelPrefabs[index] == null)
        {
            Debug.LogError($"[LevelManager] No prefab at index {index}.");
            return;
        }

        if (currentLevelInstance != null)
            Destroy(currentLevelInstance);

        currentLevelIndex = index;
        currentLevelInstance = Instantiate(levelPrefabs[index], levelRoot);

        // Move player to this level's spawn point
        PlayerSpawnPoint spawnPoint = currentLevelInstance.GetComponentInChildren<PlayerSpawnPoint>();

        if (spawnPoint != null && player != null)
        {
            player.position = spawnPoint.transform.position;
            player.rotation = spawnPoint.transform.rotation;
        }
        else
        {
            Debug.LogWarning("[LevelManager] SpawnPoint or Player reference missing!");
        }
    }
}