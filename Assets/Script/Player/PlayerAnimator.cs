
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerAnimator : MonoBehaviour
{
    // ── Tham số Animator ─────────────────────────────────────
    [Header("Tên tham số trong Animator Controller")]
    [SerializeField] private string moveSpeedParam = "Blend"; // Tên float blend trong Animator

    [Header("Tốc độ thay đổi blend")]
    [SerializeField] private float blendIncreaseSpeed = 8f;  // Tốc độ tăng lên 1 (đi bộ) hoặc 2 (sprint)
    [SerializeField] private float blendDecreaseSpeed = 10f; // Tốc độ giảm về 0 (đứng yên)

    // ── Tham chiếu ────────────────────────────────────────────
    private Animator animator;
    private PlayerMovement playerMovement;

    // ── Trạng thái blend hiện tại ─────────────────────────────
    private float currentBlendValue = 0f;

    // ── Giá trị blend mục tiêu ────────────────────────────────
    // 0 = đứng yên, 1 = đi bộ, 2 = sprint
    private const float IDLE_BLEND = 0f;
    private const float WALK_BLEND = 1f;
    private const float SPRINT_BLEND = 2f;

    // ── Khởi tạo ─────────────────────────────────────────────

    public void Initialize(PlayerMovement movement)
    {
        animator = GetComponent<Animator>();
        playerMovement = movement;

        // Cảnh báo nếu tham số chưa được tạo trong Animator Controller
        if (!HasAnimatorParameter(moveSpeedParam))
        {
            Debug.LogWarning($"[PlayerAnimator] Không tìm thấy tham số '{moveSpeedParam}' trong Animator!");
        }
    }

    // ── Tick — gọi từ PlayerController mỗi frame ─────────────

    public void Tick()
    {
        if (playerMovement == null || animator == null) return;

        UpdateBlendValue();
    }

    // ── Tính toán và cập nhật giá trị blend ──────────────────

    private void UpdateBlendValue()
    {
        float targetBlend = GetTargetBlendValue();

        // Tăng hoặc giảm blend mượt mà theo hướng mục tiêu
        if (currentBlendValue < targetBlend)
        {
            // Đang tăng tốc (đứng → đi, đi → sprint)
            currentBlendValue = Mathf.MoveTowards(
                currentBlendValue,
                targetBlend,
                blendIncreaseSpeed * Time.deltaTime
            );
        }
        else
        {
            // Đang giảm tốc (sprint → đi, đi → đứng)
            currentBlendValue = Mathf.MoveTowards(
                currentBlendValue,
                targetBlend,
                blendDecreaseSpeed * Time.deltaTime
            );
        }

        // Gán giá trị blend vào Animator
        animator.SetFloat(moveSpeedParam, currentBlendValue);
    }

    // ── Xác định giá trị blend mục tiêu ─────────────────────

    private float GetTargetBlendValue()
    {
        // Không di chuyển → đứng yên
        if (!playerMovement.IsMoving)
            return IDLE_BLEND;

        // Đang di chuyển + sprint → chạy nước rút
        if (playerMovement.IsSprinting)
            return SPRINT_BLEND;

        // Đang di chuyển bình thường → đi bộ
        return WALK_BLEND;
    }

    // ── Tiện ích kiểm tra tham số Animator ───────────────────

    private bool HasAnimatorParameter(string paramName)
    {
        if (animator == null) return false;

        // Duyệt qua tất cả tham số trong Animator để kiểm tra tên
        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.name == paramName) return true;
        }
        return false;
    }

    // ── Public Getters (dùng cho debug hoặc hệ thống khác) ────

    // Trả về giá trị blend hiện tại
    public float CurrentBlendValue => currentBlendValue;

    // ── Dọn dẹp ──────────────────────────────────────────────

    public void Uninitialize()
    {
        playerMovement = null;
        animator = null;
    }

    private void OnDestroy() => Uninitialize();

    // ── Hiển thị debug trên màn hình ─────────────────────────

    private void OnGUI()
    {
#if UNITY_EDITOR
        GUILayout.BeginArea(new Rect(10, 300, 300, 100));
        GUILayout.Box("=== PLAYER ANIMATOR DEBUG ===");
        GUILayout.Label($"Blend Value  : {currentBlendValue:F2}");
        GUILayout.Label($"Trạng thái   : {GetStateName()}");
        GUILayout.EndArea();
#endif
    }

    // Trả về tên trạng thái hiện tại để hiển thị debug
    private string GetStateName()
    {
        if (currentBlendValue < 0.05f) return "Đứng yên (Idle)";
        if (currentBlendValue < 1.5f) return "Đi bộ (Walk)";
        return "Chạy nước rút (Sprint)";
    }
}