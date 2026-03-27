// BallSpawner.cs
using UnityEngine;

public class BallSpawner : MonoBehaviour
{
    public static BallSpawner Instance { get; private set; } // Singleton để truy cập toàn cục

    [Header("Spawn Area (tính từ vị trí GameObject này)")]
    [SerializeField] private float areaWidth = 10f; // Chiều rộng vùng spawn
    [SerializeField] private float areaDepth = 6f;  // Chiều dài vùng spawn
    [SerializeField] private float spawnY = 0.5f;   // Chiều cao spawn

    [Header("Ball")]
    [SerializeField] private GameObject ballPrefab; // Prefab của bóng

    private GameObject activeBall; // Bóng hiện tại trong scene

    private void Awake()
    {
        
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        SpawnBall(); // Spawn bóng ngay khi game bắt đầu
    }

    // Tạo bóng mới
    public void SpawnBall()
    {
        if (ballPrefab == null)
        {
            Debug.LogWarning("BallSpawner: chưa gán prefab bóng.");
            return;
        }

        // Nếu đã có bóng thì xóa trước
        if (activeBall != null)
            Destroy(activeBall);

        // Instantiate bóng tại vị trí random
        activeBall = Instantiate(ballPrefab, GetRandomPosition(), Quaternion.identity);
    }

    // Lấy vị trí random trong vùng spawn
    private Vector3 GetRandomPosition()
    {
        float x = transform.position.x + Random.Range(-areaWidth / 2f, areaWidth / 2f);
        float z = transform.position.z + Random.Range(-areaDepth / 2f, areaDepth / 2f);

        return new Vector3(x, spawnY, z);
    }

   
}