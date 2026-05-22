using UnityEngine;
using System.Collections.Generic;

public class ChunkManager : MonoBehaviour
{
    public static ChunkManager Instance { get; private set; }

    public Transform player;
    public GameObject chunkPrefab;
    public int chunkSize = 20;
    public int viewDistance = 2;

    readonly Dictionary<Vector2Int, GameObject> _activeChunks = new();
    readonly Queue<GameObject> _pool = new();

    // ── Events ────────────────────────────────────────────────────────────────

    public static event System.Action<Vector2Int, Vector3> OnChunkSpawned;
    public static event System.Action<Vector2Int> OnChunkDespawned;

    // ── Unity ─────────────────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }
    void Start() => PrewarmPool();
    void Update() => UpdateChunks();

    // ── Pool ──────────────────────────────────────────────────────────────────

    void PrewarmPool()
    {
        int total = (viewDistance * 2 + 1) * (viewDistance * 2 + 1) + 10;
        for (int i = 0; i < total; i++)
        {
            var chunk = Instantiate(chunkPrefab, transform);
            chunk.SetActive(false);
            _pool.Enqueue(chunk);
        }
    }

    GameObject GetFromPool()
    {
        if (_pool.Count > 0) return _pool.Dequeue();
        Debug.LogWarning("[ChunkManager] Pool empty — creating extra chunk.");
        return Instantiate(chunkPrefab, transform);
    }

    // ── Chunk lifecycle ───────────────────────────────────────────────────────

    void UpdateChunks()
    {
        Vector2Int playerChunk = GetChunkCoord(player.position);

        for (int x = -viewDistance; x <= viewDistance; x++)
            for (int z = -viewDistance; z <= viewDistance; z++)
            {
                var coord = new Vector2Int(playerChunk.x + x, playerChunk.y + z);
                if (!_activeChunks.ContainsKey(coord))
                    SpawnChunk(coord);
            }

        var toReturn = new List<Vector2Int>();
        foreach (var kvp in _activeChunks)
            if (Mathf.Abs(kvp.Key.x - playerChunk.x) > viewDistance + 1 ||
                Mathf.Abs(kvp.Key.y - playerChunk.y) > viewDistance + 1)
                toReturn.Add(kvp.Key);

        foreach (var coord in toReturn)
            ReturnToPool(coord);
    }

    void SpawnChunk(Vector2Int coord)
    {
        var chunkObj = GetFromPool();
        var worldPos = new Vector3(coord.x * chunkSize, 0f, coord.y * chunkSize);

        chunkObj.transform.position = worldPos;
        chunkObj.SetActive(true);
        _activeChunks[coord] = chunkObj;

        // ✅ Tell anyone who cares a chunk just loaded
        OnChunkSpawned?.Invoke(coord, worldPos);
    }

    void ReturnToPool(Vector2Int coord)
    {
        var chunkObj = _activeChunks[coord];
        chunkObj.SetActive(false);
        _pool.Enqueue(chunkObj);
        _activeChunks.Remove(coord);

        // ✅ Tell anyone who cares a chunk just unloaded
        OnChunkDespawned?.Invoke(coord);
    }

    public Vector3 GetChunkWorldPos(Vector2Int coord) =>
        new Vector3(coord.x * chunkSize, 0f, coord.y * chunkSize);

    public Vector3 RandomPointInChunk(Vector2Int coord)
    {
        float half = chunkSize / 2f;
        Vector3 center = GetChunkWorldPos(coord);
        return center + new Vector3(
            Random.Range(-half, half),
            0f,
            Random.Range(-half, half));
    }

    Vector2Int GetChunkCoord(Vector3 worldPos) => new Vector2Int(
        Mathf.FloorToInt(worldPos.x / chunkSize),
        Mathf.FloorToInt(worldPos.z / chunkSize)
    );
}