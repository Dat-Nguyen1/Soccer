// BallController.cs
using UnityEngine;

public class BallController : MonoBehaviour, Iinteractable
{
    [Header("Layers")]
    [SerializeField] private LayerMask goalLayer; // Layer dùng để xác định khung thành

    private Rigidbody rb;          // Rigidbody của bóng
    private bool isKicked = false; // Cờ để biết bóng đã được đá 

    private void Awake()
    {
        rb = GetComponent<Rigidbody>(); // Lấy Rigidbody
    }

    // ── Iinteractable ─────────────────────────────────────────
    public string GetPrompt() => "Kick"; // Text hiển thị trên UI
    public void Interact() { }           // Không dùng trực tiếp 

    // ── Kick ──────────────────────────────────────────────────
    
    public void KickToNearestGoal(Vector3 referencePosition, float kickSpeed, float arcHeight, float kickDuration, float cameraReturnDelay)
    {
        // Lấy toàn bộ Goal trong scene
        GoalController[] allGoals = Object.FindObjectsByType<GoalController>(FindObjectsSortMode.None);
        if (allGoals.Length == 0) return;

        // Tìm goal gần nhất
        GoalController nearest = null;
        float minDist = float.MaxValue;

        foreach (var goal in allGoals)
        {
            float d = Vector3.Distance(transform.position, goal.transform.position);
            if (d < minDist)
            {
                minDist = d;
                nearest = goal;
            }
        }

        if (nearest == null) return;

        Vector3 target = nearest.GetTargetPoint(); // Lấy điểm target trong goal

        // ── Tính vận tốc bắn theo quỹ đạo ──────────────────────
        rb.isKinematic = false; // Đảm bảo physics đang bật

        rb.linearVelocity = CalculateArcVelocity(
            transform.position,
            target,
            arcHeight,
            kickDuration
        );

        // Thêm xoay ngẫu nhiên cho bóng
        rb.angularVelocity = new Vector3(
            Random.Range(5f, 10f),
            Random.Range(-3f, 3f),
            Random.Range(-3f, 3f)
        );

        isKicked = true; // Đánh dấu đã đá

        // Cho camera theo bóng
        CameraController.Instance?.FollowBall(transform);
    }

    // Tính vận tốc để bóng bay theo parabol tới target
    private Vector3 CalculateArcVelocity(Vector3 start, Vector3 end, float arcHeight, float duration)
    {
        duration = Mathf.Max(duration, 0.01f); // Tránh chia cho 0

        float g = Mathf.Abs(Physics.gravity.y); // Độ lớn gravity

        float halfT = duration * 0.5f; // Thời gian tới đỉnh
        float heightDelta = end.y - start.y; // Chênh lệch độ cao

        // Điều chỉnh arc để phù hợp nếu target cao/thấp hơn
        float effectiveArc = arcHeight + heightDelta * 0.5f;

        // Tính vận tốc trục Y để đạt đỉnh
        float vY = (effectiveArc + 0.5f * g * halfT * halfT) / halfT;

        // Tính vận tốc ngang
        Vector3 horizontal = end - start;
        horizontal.y = 0f;

        Vector3 vHorizontal = horizontal / duration;

        return new Vector3(vHorizontal.x, vY, vHorizontal.z);
    }

    // ── Detect va chạm với goal ────────────────────────────────
    private void OnCollisionEnter(Collision collision)
    {
        // Nếu chưa được đá thì bỏ qua
        if (!isKicked) return;

        // Kiểm tra object va chạm có thuộc goalLayer không
        if ((goalLayer.value & (1 << collision.gameObject.layer)) == 0) return;

        isKicked = false; // Reset cờ để không trigger lại

        // Gọi camera quay lại player 
        CameraController.Instance?.ReturnToPlayer();
    }

    // ── Reset ─────────────────────────────────────────────────
    public void ResetToPosition(Vector3 pos)
    {
        StopAllCoroutines(); // Dừng tất cả coroutine (nếu có)

        isKicked = false; // Reset trạng thái

        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;  // Reset vận tốc
        rb.angularVelocity = Vector3.zero; // Reset xoay

        transform.position = pos; // Đặt lại vị trí bóng

        // Bật lại UI kick
        UIManager.Instance?.SetKickButtonsInteractable(true);
    }
}