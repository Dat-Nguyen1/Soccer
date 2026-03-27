// PlayerController.cs
// Script trung tâm quản lý và gọi Update cho PlayerMovement và PlayerAnimator
// Thay thế hoàn toàn vòng Update() trong 2 script kia — chúng chỉ cần expose method public

using UnityEngine;


public class PlayerController : MonoBehaviour
{
    // ── Tham chiếu các thành phần ─────────────────────────────
    public PlayerInput playerInput;
    public PlayerMovement playerMovement;
    public PlayerAnimator playerAnimator;
    public PlayerInteract playerInteract;

    // ── Trạng thái khởi tạo ───────────────────────────────────
    private bool isInitialized = false;

    // ── Khởi tạo ─────────────────────────────────────────────

    private void Awake()
    {
        // Lấy tham chiếu các component trên cùng GameObject
        playerInput = GetComponent<PlayerInput>();
        playerMovement = GetComponent<PlayerMovement>();
        playerAnimator = GetComponentInChildren<PlayerAnimator>();
        playerInteract = GetComponent<PlayerInteract>();
        // Khởi tạo theo đúng thứ tự phụ thuộc:
        // Input → Movement (cần Input) → Animator (cần Movement)
        playerInput.Initialize();
        playerMovement.Initialize(playerInput);
        playerAnimator.Initialize(playerMovement);

        isInitialized = true;
    }


    // ── Vòng lặp chính ────────────────────────────────────────

    private void Update()
    {
        if (!isInitialized) return;

        // Gọi tick thủ công thay cho Update() trong từng script
        playerMovement.Tick();
        playerAnimator.Tick();
        playerInteract.Tick();
    }

    // ── Dọn dẹp ──────────────────────────────────────────────

    private void OnDestroy()
    {
        if (!isInitialized) return;

        // Uninitialize ngược thứ tự khởi tạo
        playerAnimator.Uninitialize();
        playerMovement.Uninitialize();
        playerInput.Uninitialize();

        isInitialized = false;
    }
}