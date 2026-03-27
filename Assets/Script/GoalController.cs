// GoalController.cs
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class GoalController : MonoBehaviour
{
    [Header("Layers")]
    [SerializeField] private LayerMask ballLayer;
    [SerializeField] private ParticleSystem effect; // Particle effect khi bóng vào
    public Transform effectPos; // Vị trí spawn effect

    private BoxCollider goalCollider; // Collider của khung thành

    private void Awake()
    {
        goalCollider = GetComponent<BoxCollider>();
        goalCollider.isTrigger = true; 
    }

   
    public Vector3 GetTargetPoint()
    {
        Bounds b = goalCollider.bounds;

        return new Vector3(
            Random.Range(b.min.x, b.max.x), // Random theo trục X
            Random.Range(b.min.y, b.max.y), // Random theo trục Y
            Random.Range(b.min.z, b.max.z)  // Random theo trục Z
        );
    }

    // Khi có object đi vào trigger của goal
    private void OnTriggerEnter(Collider other)
    {
        // Kiểm tra layer của object có nằm trong ballLayer
        if (((1 << other.gameObject.layer) & ballLayer) == 0) return;

        // Kiểm tra object có phải là BallController 
        if (!other.TryGetComponent<BallController>(out var ball)) return;

        // Spawn và play particle 
        if (effect && effectPos)
        {
            ParticleSystem ps = Instantiate(effect, effectPos.position, effectPos.rotation);
            ps.Play();
        }

        // Khi bóng chạm goal -> gọi camera quay về player 
        CameraController.Instance?.ReturnToPlayer();
    }
}