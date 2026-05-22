using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private float inputDeadzone = 0.1f;

    private InputAction moveAction;
    private InputAction cameraDrag;
    private InputAction clickAction;

    public void Initialize()
    {
        if (inputActions == null)
        {
            Debug.LogError("[PlayerInput] InputActionAsset not assigned!");
            enabled = false;
            return;
        }

        moveAction = inputActions.FindAction("Move");
        moveAction?.Enable();

        // RotateCamera must be a Value/PassThrough action bound to
        // <Mouse>/delta and <Touchscreen>/primaryTouch/delta in your asset.
        // If it's missing we create an inline fallback so nothing hard-crashes.
        cameraDrag = inputActions.FindAction("RotateCamera");
        if (cameraDrag == null)
        {
            Debug.LogWarning("[PlayerInput] 'RotateCamera' action not found in asset — " +
                             "creating inline binding to Mouse delta + Touch delta. " +
                             "Add it to your Input Actions asset to allow remapping.");

            cameraDrag = new InputAction("RotateCamera",
                InputActionType.PassThrough,
                expectedControlType: "Vector2");

            cameraDrag.AddBinding("<Mouse>/delta");
            cameraDrag.AddBinding("<Touchscreen>/primaryTouch/delta");
        }
        cameraDrag.Enable();

        // Click / tap
        clickAction = inputActions.FindAction("Click");
        if (clickAction == null)
        {
            clickAction = new InputAction("Click", InputActionType.Button,
                binding: "<Mouse>/leftButton");
            clickAction.AddBinding("<Touchscreen>/primaryTouch/tap");
        }
        clickAction.Enable();
    }

    public Vector2 GetMovementVector()
    {
        if (moveAction == null) return Vector2.zero;
        Vector2 input = moveAction.ReadValue<Vector2>();
        if (Mathf.Abs(input.x) < inputDeadzone) input.x = 0f;
        if (Mathf.Abs(input.y) < inputDeadzone) input.y = 0f;
        return input;
    }

    /// <summary>
    /// Returns the camera drag delta this frame.
    /// Only non-zero while the RotateCamera action is enabled AND the
    /// device is actively moving (delta bindings naturally return zero
    /// when there is no movement, so no extra "is pressed" guard needed).
    /// </summary>
    public Vector2 GetCameraDragDelta()
    {
        if (cameraDrag == null) return Vector2.zero;
        return cameraDrag.ReadValue<Vector2>();
    }

    /// <summary>Returns true the frame the player clicks or taps.</summary>
    public bool WasClickedThisFrame() =>
        clickAction != null && clickAction.WasPressedThisFrame();

    /// <summary>
    /// Lock/unlock camera rotation. Called by BuildingPlacementController
    /// while the player is holding a building so dragging moves the building
    /// instead of orbiting the camera.
    /// </summary>
    public void SetCameraRotationLocked(bool locked)
    {
        if (cameraDrag == null) return;
        if (locked) cameraDrag.Disable();
        else cameraDrag.Enable();
    }

    public void Uninitialize()
    {
        moveAction?.Disable();
        moveAction = null;
        cameraDrag?.Disable();
        cameraDrag = null;
        clickAction?.Disable();
        clickAction = null;
        enabled = false;
    }
    public bool IsDragging()
    {
        if (clickAction == null) return false;
        return clickAction.IsPressed();
    }
    private void OnDestroy() => Uninitialize();
}