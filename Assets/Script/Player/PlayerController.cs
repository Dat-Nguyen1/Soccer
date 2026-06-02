// PlayerController.cs
using UnityEngine;

/// <summary>
/// The single Update owner. Reads from PlayerInput, drives PlayerMovement and PlayerInteract.
/// Jump is event-driven. Interact uses pressed/released pair for tap-vs-charge detection.
/// </summary>
[RequireComponent(typeof(PlayerInput), typeof(PlayerMovement), typeof(PlayerInteract))]
public class PlayerController : MonoBehaviour
{
    private PlayerInput input;
    private PlayerMovement movement;
    private PlayerInteract interact;

    private void Awake()
    {
        input = GetComponent<PlayerInput>();
        movement = GetComponent<PlayerMovement>();
        interact = GetComponent<PlayerInteract>();
    }

    private void OnEnable()
    {
        input.OnJump += HandleJump;
        input.OnInteractPressed += HandleInteractPressed;
        input.OnInteractReleased += HandleInteractReleased;
    }

    private void OnDisable()
    {
        input.OnJump -= HandleJump;
        input.OnInteractPressed -= HandleInteractPressed;
        input.OnInteractReleased -= HandleInteractReleased;
    }

    private void Update()
    {
        movement.Move(input.GetHorizontal());
    }

    // ── Event handlers ────────────────────────────────────────────────────────
    private void HandleJump() => movement.TryJump();
    private void HandleInteractPressed() => interact.OnInteractPressed();
    private void HandleInteractReleased() => interact.OnInteractReleased();
}