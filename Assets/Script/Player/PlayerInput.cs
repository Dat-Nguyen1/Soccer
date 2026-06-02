// PlayerInput.cs
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Owns ALL input state — keyboard/gamepad and UI buttons.
/// Broadcasts events instead of being polled.
///
/// Interact now fires two events (Pressed / Released) so PlayerInteract
/// can distinguish a tap (drop) from a hold (charge-throw).
/// </summary>
public class PlayerInput : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private float inputDeadzone = 0.1f;

    private InputAction freezeTimeAction;
    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction interactAction;

    // UI button state
    private float uiHorizontal;

    // ── Events ────────────────────────────────────────────────────────────────
    public event System.Action OnJump;

    /// Fired when the Interact key/button goes DOWN.
    public event System.Action OnInteractPressed;

    /// Fired when the Interact key/button comes UP.
    public event System.Action OnInteractReleased;

    private void Awake()
    {
        if (inputActions == null)
        {
            Debug.LogError("[PlayerInput] InputActionAsset not assigned!");
            enabled = false;
            return;
        }

        moveAction = inputActions.FindAction("Move");
        jumpAction = inputActions.FindAction("Jump");
        freezeTimeAction = inputActions.FindAction("FreezeTime");
        interactAction = inputActions.FindAction("Interact");

        // ── Fallbacks ────────────────────────────────────────────────────────
        if (jumpAction == null)
        {
            Debug.LogWarning("[PlayerInput] 'Jump' action not found — falling back to Space.");
            jumpAction = new InputAction("Jump", InputActionType.Button,
                                          binding: "<Keyboard>/space");
        }

        if (freezeTimeAction == null)
        {
            Debug.LogWarning("[PlayerInput] 'FreezeTime' action not found — falling back to F key.");
            freezeTimeAction = new InputAction("FreezeTime", InputActionType.Button,
                                                binding: "<Keyboard>/f");
        }

        if (interactAction == null)
        {
            Debug.LogWarning("[PlayerInput] 'Interact' action not found — falling back to E key.");
            interactAction = new InputAction("Interact", InputActionType.Button,
                                              binding: "<Keyboard>/e");
        }

        // ── Subscribe ────────────────────────────────────────────────────────
        jumpAction.performed += _ => OnJump?.Invoke();
        interactAction.started += _ => OnInteractPressed?.Invoke();   // key down
        interactAction.canceled += _ => OnInteractReleased?.Invoke();  // key up
        freezeTimeAction.started += _ => TriggerFreezeTime();

        moveAction?.Enable();
        jumpAction.Enable();
        freezeTimeAction.Enable();
        interactAction.Enable();
    }

    // ── Public readers ────────────────────────────────────────────────────────
    public float GetHorizontal()
    {
        float kb = moveAction != null ? moveAction.ReadValue<Vector2>().x : 0f;
        if (Mathf.Abs(kb) < inputDeadzone) kb = 0f;
        return Mathf.Abs(kb) > 0f ? kb : uiHorizontal;
    }

    // ── Called by GameplayUIController ────────────────────────────────────────
    public void OnLeftDown() => uiHorizontal = -1f;
    public void OnLeftUp() { if (uiHorizontal < 0f) uiHorizontal = 0f; }
    public void OnRightDown() => uiHorizontal = 1f;
    public void OnRightUp() { if (uiHorizontal > 0f) uiHorizontal = 0f; }
    public void OnJumpDown() => OnJump?.Invoke();

    // Interact: UI button needs both press and release
    public void OnInteractDown() => OnInteractPressed?.Invoke();
    public void OnInteractUp() => OnInteractReleased?.Invoke();

    public void OnFreezeTimeDown() => TriggerFreezeTime();

    // ── Internal ──────────────────────────────────────────────────────────────
    private void TriggerFreezeTime()
    {
        if (TimeStopController.Instance != null)
            TimeStopController.Instance.ToggleTimeStop();
        else
            Debug.LogWarning("[PlayerInput] TimeStopController instance not found in scene!");
    }

    private void OnDestroy()
    {
        moveAction?.Disable();
        jumpAction?.Disable();
        freezeTimeAction?.Disable();
        interactAction?.Disable();
    }
}