// PlayerInput.cs

using UnityEngine;
using UnityEngine.InputSystem;
using System;

public class PlayerInput : MonoBehaviour
{
  
    public event EventHandler OnSprintStarted;   // Gọi khi bắt đầu giữ nút sprint
    public event EventHandler OnSprintCanceled;  // Gọi khi thả nút sprint

 
    public event EventHandler OnInteract; // Gọi khi người chơi nhấn nút tương tác

    [SerializeField] private InputActionAsset inputActions; // Asset chứa toàn bộ input action

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false; // Bật/tắt log debug
    [SerializeField] private float inputDeadzone = 0.1f; // Ngưỡng lọc input nhỏ 


    private InputAction moveAction, sprintAction, interactAction; 

   
    public bool IsSprintHeld { get; private set; } // Trạng thái đang giữ nút sprint


    public void Initialize()
    {
        // Kiểm tra xem đã gán InputActionAsset chưa
        if (inputActions == null)
        {
            Debug.LogError("[PlayerInput] InputActionAsset chưa gán!");
            enabled = false;
            return;
        }

        SetupInputActions(); // Setup các action
    }

    private void SetupInputActions()
    {
        try
        {
            // Enable toàn bộ action map
            foreach (var map in inputActions.actionMaps)
                map.Enable();

            // Lấy action theo tên 
            moveAction = inputActions.FindAction("Player/Move");
            sprintAction = inputActions.FindAction("Player/Sprint");
            interactAction = inputActions.FindAction("Player/Interact");

            // Gán callback cho sprint
            if (sprintAction != null)
            {
                sprintAction.started += OnSprintStartedPerformed;   // Khi bắt đầu nhấn
                sprintAction.canceled += OnSprintCanceledPerformed; // Khi thả ra
            }

            // Gán callback cho interact
            if (interactAction != null)
                interactAction.performed += OnInteractPerformed;
        }
        catch (Exception e)
        {
            Debug.LogError($"[PlayerInput] Lỗi setup: {e.Message}");
        }
    }

   
    private void OnSprintStartedPerformed(InputAction.CallbackContext c)
    {
        IsSprintHeld = true; // Đánh dấu đang sprint
        OnSprintStarted?.Invoke(this, EventArgs.Empty); // Gửi event ra ngoài
    }

    private void OnSprintCanceledPerformed(InputAction.CallbackContext c)
    {
        IsSprintHeld = false; // Ngừng sprint
        OnSprintCanceled?.Invoke(this, EventArgs.Empty); // Gửi event ra ngoài
    }

    // ── Callbacks Tương tác ───────────────────────────────────
    private void OnInteractPerformed(InputAction.CallbackContext c)
    {
        OnInteract?.Invoke(this, EventArgs.Empty); // Gọi event tương tác
    }

   

    // Lấy vector input raw từ input system (WASD hoặc joystick)
    public Vector2 GetMovementVector()
    {
        if (moveAction == null)
        {
            Debug.LogError("moveAction is NULL");
            return Vector2.zero;
        }

        Vector2 raw = moveAction.ReadValue<Vector2>(); // Đọc input

        Vector2 input = raw;

       
        if (Mathf.Abs(input.x) < inputDeadzone) input.x = 0f;
        if (Mathf.Abs(input.y) < inputDeadzone) input.y = 0f;

        return input;
    }

   
    public Vector3 GetInputDirection()
    {
        Vector2 input = GetMovementVector();
        return new Vector3(input.x, 0f, input.y);
    }

    // ── Cleanup ───────────────────────────────────────────────
    public void Uninitialize()
    {
        UnsubscribeFromActions(); // Gỡ toàn bộ callback
        DisableActions();         // Tắt input
        ClearEvents();            // Xóa event
        ResetState();             // Reset trạng thái
        enabled = false;          // Disable component
    }

    private void UnsubscribeFromActions()
    {
        // Gỡ callback sprint
        if (sprintAction != null)
        {
            sprintAction.started -= OnSprintStartedPerformed;
            sprintAction.canceled -= OnSprintCanceledPerformed;
        }

        // Gỡ callback interact
        if (interactAction != null)
        {
            interactAction.performed -= OnInteractPerformed;
        }
    }

    private void DisableActions()
    {
        // Disable toàn bộ action map
        foreach (var map in inputActions.actionMaps)
            map.Disable();
    }

    private void ClearEvents()
    {
        // Reset tất cả event về null 
        OnSprintStarted = null;
        OnSprintCanceled = null;
        OnInteract = null;
    }

    private void ResetState()
    {
        IsSprintHeld = false; // Reset trạng thái sprint
    }

   
  
}