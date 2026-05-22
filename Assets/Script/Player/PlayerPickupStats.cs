using UnityEngine;

public class PlayerPickupStats : MonoBehaviour
{
    public static PlayerPickupStats Instance { get; private set; }

    [Header("Magnet")]
    [SerializeField] float _magnetRadius = 4f;
    [SerializeField] float _collectRadius = 0.5f;
    [SerializeField] float _attractBaseSpeed = 10f;
    [SerializeField] float _attractAccel = 4f;

    // Layer mask set in Awake — no manual setup needed in Physics matrix
    int _dropItemLayer;

    public float CollectRadius => _collectRadius;
    public float AttractBaseSpeed => _attractBaseSpeed;
    public float AttractAccel => _attractAccel;
    public Transform PlayerTransform => transform;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        _dropItemLayer = LayerMask.GetMask("DropItem");
    }

    void Update()
    {
        // Every frame, find all drop item colliders within magnet radius
        // This is O(n) but n is tiny; OverlapSphere is a fast broadphase query
        Collider[] hits = Physics.OverlapSphere(
            transform.position, _magnetRadius, _dropItemLayer);

        foreach (Collider col in hits)
        {
            if (col.TryGetComponent(out BaseDropItem item) && !item.IsAttracted)
                item.Attract();
        }
    }

    public void IncreaseMagnetRadius(float amount)
    {
        _magnetRadius += amount;
        Debug.Log($"[PlayerPickupStats] Magnet radius → {_magnetRadius}");
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, _magnetRadius);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, _collectRadius);
    }
}