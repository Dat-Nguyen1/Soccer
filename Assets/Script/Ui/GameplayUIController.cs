// GameplayUIController.cs
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Owns the on-screen buttons. Forwards button events to PlayerInput.
/// Drag your UI Buttons directly into the fields in the Inspector.
///
/// The Interact button wires both PointerDown AND PointerUp so the
/// tap-vs-charge-throw mechanic works correctly on mobile.
///
/// The Pause button calls PausePanelController.OnPausePressed().
/// </summary>
public class GameplayUIController : MonoBehaviour
{
    [SerializeField] private PlayerInput playerInput;

    [Header("Movement Buttons")]
    [SerializeField] private Button leftButton;
    [SerializeField] private Button rightButton;

    [Header("Action Buttons")]
    [SerializeField] private Button jumpButton;
    [SerializeField] private Button freezeTimeButton;
    [SerializeField] private Button interactButton;

    [Header("Pause")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private PausePanelController pausePanelController;

    private void Awake()
    {
        if (playerInput == null)
        {
            Debug.LogError("[GameplayUIController] PlayerInput reference not assigned!");
            return;
        }

        WireButton(leftButton, "Left", onDown: playerInput.OnLeftDown, onUp: playerInput.OnLeftUp);
        WireButton(rightButton, "Right", onDown: playerInput.OnRightDown, onUp: playerInput.OnRightUp);
        WireButton(jumpButton, "Jump", onDown: playerInput.OnJumpDown, onUp: null);
        WireButton(freezeTimeButton, "FreezeTime", onDown: playerInput.OnFreezeTimeDown, onUp: null);

        // Interact needs BOTH down and up to support tap-drop vs charge-throw
        WireButton(interactButton, "Interact", onDown: playerInput.OnInteractDown, onUp: playerInput.OnInteractUp);

        // Pause — only needs PointerDown
        if (pausePanelController != null)
        {
            WireButton(pauseButton, "Pause", onDown: pausePanelController.OnPausePressed, onUp: null);
        }
        else
        {
            Debug.LogWarning("[GameplayUIController] PausePanelController not assigned — pause button won't work.");
        }
    }

    /// <summary>
    /// Attaches PointerDown and PointerUp EventTrigger entries to a Button in code.
    /// </summary>
    private void WireButton(Button btn, string label,
                             UnityEngine.Events.UnityAction onDown,
                             UnityEngine.Events.UnityAction onUp)
    {
        if (btn == null)
        {
            Debug.LogWarning($"[GameplayUIController] '{label}' button not assigned — skipping.");
            return;
        }

        var trigger = btn.gameObject.GetComponent<EventTrigger>()
                   ?? btn.gameObject.AddComponent<EventTrigger>();

        if (onDown != null)
        {
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => onDown());
            trigger.triggers.Add(down);
        }

        if (onUp != null)
        {
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => onUp());
            trigger.triggers.Add(up);
        }
    }
}