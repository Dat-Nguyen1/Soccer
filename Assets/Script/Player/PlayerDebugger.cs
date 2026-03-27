// PlayerDebugger.cs
// Gắn script này lên cùng GameObject với PlayerController để chẩn đoán lỗi
// Xóa script này sau khi đã tìm ra vấn đề

using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerDebugger : MonoBehaviour
{
    // ── Tham chiếu ────────────────────────────────────────────
    private PlayerInput playerInput;
    private PlayerMovement playerMovement;
    private CharacterController characterController;

    private void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        playerMovement = GetComponent<PlayerMovement>();
        characterController = GetComponent<CharacterController>();
    }

    private void Start()
    {
        Debug.Log("========== PLAYER DEBUGGER BẮT ĐẦU ==========");

        Check_Components();
        Check_InputActionAsset();
        Check_CharacterController();
        Check_Camera();

        Debug.Log("========== PLAYER DEBUGGER KẾT THÚC ==========");
    }

    // ── Kiểm tra component ────────────────────────────────────

    private void Check_Components()
    {
        Debug.Log($"[1] PlayerInput component     : {(playerInput != null ? "OK" : "THIẾU!")}");
        Debug.Log($"[1] PlayerMovement component  : {(playerMovement != null ? "OK" : "THIẾU!")}");
        Debug.Log($"[1] CharacterController       : {(characterController != null ? "OK" : "THIẾU!")}");
        Debug.Log($"[1] PlayerController component: {(GetComponent<PlayerController>() != null ? "OK" : "THIẾU!")}");
        Debug.Log($"[1] Animator component        : {(GetComponent<Animator>() != null ? "OK" : "THIẾU!")}");
    }

    // ── Kiểm tra InputActionAsset ─────────────────────────────

    private void Check_InputActionAsset()
    {
        // Dùng reflection để lấy field private inputActions từ PlayerInput
        var field = typeof(PlayerInput).GetField(
            "inputActions",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
        );

        if (field == null)
        {
            Debug.LogError("[2] Không tìm được field 'inputActions' trong PlayerInput!");
            return;
        }

        var asset = field.GetValue(playerInput) as InputActionAsset;

        if (asset == null)
        {
            Debug.LogError("[2] InputActionAsset CHƯA ĐƯỢC GÁN trong Inspector! Đây là nguyên nhân chính.");
            return;
        }

        Debug.Log($"[2] InputActionAsset tìm thấy: '{asset.name}'");

        // In ra tất cả action map và action để so sánh tên
        foreach (var map in asset.actionMaps)
        {
            Debug.Log($"    ActionMap: '{map.name}' | Enabled: {map.enabled}");
            foreach (var action in map.actions)
            {
                Debug.Log($"      Action: '{action.name}' | Enabled: {action.enabled} | Bindings: {action.bindings.Count}");
                foreach (var binding in action.bindings)
                    Debug.Log($"        Binding: '{binding.path}'");
            }
        }

        // Thử tìm action Move trực tiếp
        var moveAction = asset.FindAction("Move");
        if (moveAction == null)
            Debug.LogError("[2] Không tìm thấy action tên 'Move'! Kiểm tra lại tên trong .inputactions asset.");
        else
            Debug.Log($"[2] Action 'Move' tìm thấy | Enabled: {moveAction.enabled}");
    }

    // ── Kiểm tra CharacterController ──────────────────────────

    private void Check_CharacterController()
    {
        if (characterController == null) return;

        Debug.Log($"[3] CharacterController enabled : {characterController.enabled}");
        Debug.Log($"[3] CharacterController radius  : {characterController.radius}");
        Debug.Log($"[3] CharacterController height  : {characterController.height}");
        Debug.Log($"[3] CharacterController center  : {characterController.center}");

        // Cảnh báo nếu collider có thể bị chìm xuống đất
        if (characterController.center.y < characterController.height / 2f - 0.05f)
            Debug.LogWarning("[3] Center của CharacterController có thể bị chìm vào mặt đất — thử đặt Center Y = height/2");
    }

    // ── Kiểm tra Camera ───────────────────────────────────────

    private void Check_Camera()
    {
        var cam = Camera.main;
        if (cam == null)
            Debug.LogError("[4] Không tìm thấy Camera.main! Camera cần có tag 'MainCamera'.");
        else
            Debug.Log($"[4] Camera.main tìm thấy: '{cam.gameObject.name}'");
    }

    // ── Kiểm tra runtime mỗi frame ───────────────────────────

    private void Update()
    {
        // In log mỗi 60 frame (~1 giây) để không spam Console
        if (Time.frameCount % 60 != 0) return;

        Vector2 moveVec = playerInput != null ? playerInput.GetMovementVector() : Vector2.zero;
        bool isMoving = playerMovement != null && playerMovement.IsMoving;

        Debug.Log($"[RUNTIME] MoveVector: {moveVec} | IsMoving: {isMoving} | Frame: {Time.frameCount}");

        // Nếu input có giá trị nhưng nhân vật không di chuyển
        if (moveVec.magnitude > 0.1f && !isMoving)
            Debug.LogWarning("[RUNTIME] Input có giá trị nhưng IsMoving = false! Tick() có thể không được gọi.");

        // Nếu cả hai đều bằng 0 nghĩa là input không vào được
        if (moveVec.magnitude < 0.01f)
            Debug.LogWarning("[RUNTIME] MoveVector = zero. Nhấn WASD hoặc dùng stick — nếu vẫn zero thì lỗi ở InputActionAsset.");
    }
}