// PlayerMovement.cs
// Xử lý di chuyển nhân vật, xoay theo hướng input và tích hợp với PlayerInput
// Update() được thay bằng Tick() — gọi từ PlayerController

using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    // ── Tham số di chuyển ─────────────────────────────────────
    [Header("Tốc độ di chuyển")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintSpeed = 9f;
    [SerializeField] private float rotationSpeed = 10f;   // Tốc độ xoay nhân vật theo hướng input

    [Header("Trọng lực")]
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float groundCheckDistance = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    // ── Tham chiếu ────────────────────────────────────────────
    private CharacterController characterController;
    private PlayerInput playerInput;
    private Camera mainCamera;

    // ── Trạng thái nội bộ ─────────────────────────────────────
    private Vector3 velocity;           // Vận tốc hiện tại (bao gồm trọng lực)
    private bool isGrounded;
    private bool isSprinting;

    // ── Khởi tạo ─────────────────────────────────────────────

    public void Initialize(PlayerInput input)
    {
        characterController = GetComponent<CharacterController>();
        playerInput = input;
        mainCamera = Camera.main;

        // Đăng ký lắng nghe sự kiện sprint từ PlayerInput
        playerInput.OnSprintStarted += HandleSprintStarted;
        playerInput.OnSprintCanceled += HandleSprintCanceled;
    }

    // ── Tick — gọi từ PlayerController mỗi frame ─────────────

    public void Tick()
    {
        if (playerInput == null) return;

        HandleGroundCheck();
        HandleMovement();
        ApplyGravity();
    }

    // ── Kiểm tra mặt đất ─────────────────────────────────────

    private void HandleGroundCheck()
    {
        // Dùng SphereCast nhỏ bên dưới chân để kiểm tra tiếp đất
        isGrounded = Physics.CheckSphere(
            transform.position + Vector3.down * groundCheckDistance,
            0.15f,
            groundLayer
        );

        // Reset vận tốc rơi khi đứng trên mặt đất
        if (isGrounded && velocity.y < 0f)
            velocity.y = -2f;
    }

    // ── Xử lý di chuyển và xoay ──────────────────────────────

    private void HandleMovement()
    {
        Vector2 input = playerInput.GetMovementVector();

        // Tính hướng di chuyển dựa theo camera (camera-relative movement)
        Vector3 moveDirection = GetCameraRelativeDirection(input);

        if (moveDirection.magnitude > 0.01f)
        {
            // Chọn tốc độ theo trạng thái sprint
            float currentSpeed = isSprinting ? sprintSpeed : walkSpeed;

            // Di chuyển nhân vật
            characterController.Move(moveDirection * currentSpeed * Time.deltaTime);

            // Xoay nhân vật theo đúng hướng đang di chuyển
            RotateTowardsDirection(moveDirection);
        }
    }

    // ── Tính hướng di chuyển tương đối camera ─────────────────

    private Vector3 GetCameraRelativeDirection(Vector2 input)
    {
        if (mainCamera == null || input.magnitude < 0.01f)
            return Vector3.zero;

        // Lấy hướng tiến và phải của camera, bỏ trục Y
        Vector3 camForward = mainCamera.transform.forward;
        Vector3 camRight = mainCamera.transform.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        // Tổng hợp hướng theo input
        Vector3 direction = (camForward * input.y + camRight * input.x).normalized;
        return direction;
    }

    // ── Xoay nhân vật mượt mà theo hướng di chuyển ────────────

    private void RotateTowardsDirection(Vector3 direction)
    {
        if (direction == Vector3.zero) return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    // ── Áp dụng trọng lực ────────────────────────────────────

    private void ApplyGravity()
    {
        velocity.y += gravity * Time.deltaTime;
        characterController.Move(velocity * Time.deltaTime);
    }

    // ── Callbacks Sprint ─────────────────────────────────────

    private void HandleSprintStarted(object sender, System.EventArgs e)
    {
        isSprinting = true;
    }

    private void HandleSprintCanceled(object sender, System.EventArgs e)
    {
        isSprinting = false;
    }

    // ── Public Getters (dùng cho Animator hoặc hệ thống khác) ─

    // Trả về true nếu nhân vật đang di chuyển
    public bool IsMoving => playerInput != null && playerInput.GetMovementVector().magnitude > 0.01f;

    // Trả về true nếu đang sprint
    public bool IsSprinting => isSprinting;

    // Trả về true nếu đang đứng trên mặt đất
    public bool IsGrounded => isGrounded;

    // ── Dọn dẹp ──────────────────────────────────────────────

    public void Uninitialize()
    {
        if (playerInput == null) return;
        playerInput.OnSprintStarted -= HandleSprintStarted;
        playerInput.OnSprintCanceled -= HandleSprintCanceled;
        playerInput = null;
    }

    private void OnDestroy() => Uninitialize();

    // ── Hiển thị gizmo kiểm tra mặt đất trong Editor ─────────

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position + Vector3.down * groundCheckDistance, 0.15f);
    }
}