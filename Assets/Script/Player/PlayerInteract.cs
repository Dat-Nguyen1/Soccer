// PlayerInteract.cs
using UnityEngine;

/// <summary>
/// Handles picking up, dropping, and throwing held objects.
///
/// TAP  (hold < tapThreshold seconds then release) → Drop normally.
/// HOLD (hold >= tapThreshold)                     → Charge + aim mode.
///       Drag mouse/finger                         → Steers the arc direction (slingshot).
///       Release                                   → Fire in aimed direction.
///
/// Arc preview originates from the PLAYER position, not the held object.
/// Player sprite flips to face the aim direction while charging.
///
/// Proximity visual: each frame the closest PickupObject within detectionRadius
/// has its pickup visual shown; all others have theirs hidden.  The visual is
/// automatically hidden when the object is picked up.
/// </summary>
[RequireComponent(typeof(ThrowAimRenderer))]
public class PlayerInteract : MonoBehaviour
{
    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Detection")]
    [SerializeField] private Transform interactPoint;
    [SerializeField] private float detectionRadius = 0.5f;
    [SerializeField] private LayerMask interactableLayer;

    [Header("Hold Point")]
    [SerializeField] private Transform holdPoint;

    [Header("Throw Settings")]
    [Tooltip("Seconds held before charge/aim mode activates instead of plain drop.")]
    [SerializeField] private float tapThreshold = 0.25f;

    [Tooltip("Force when charge bar is at 0 (just entered charge mode).")]
    [SerializeField] private float minThrowForce = 5f;

    [Tooltip("Force when fully charged.")]
    [SerializeField] private float maxThrowForce = 25f;

    [Tooltip("Seconds of holding to reach maxThrowForce.")]
    [SerializeField] private float maxChargeTime = 1.5f;

    [Header("Aim Settings")]
    [Tooltip("World-space drag distance that maps to maxThrowForce.")]
    [SerializeField] private float maxDragDistance = 3f;

    [Header("Proximity Visual")]
    [Tooltip("How many nearby colliders to check each frame when scanning for the " +
             "closest pickup. A value of 8-16 is plenty for typical scenes.")]
    [SerializeField] private int proximityBufferSize = 16;

    // ── Runtime state ─────────────────────────────────────────────────────────
    private IInteractable heldObject;
    private ThrowAimRenderer aimRenderer;
    private PlayerMovement movement;

    private bool interactHeld;
    private float holdTimer;
    private bool isCharging;

    private Vector2 aimDirection;
    private float aimForce;
    private Vector2 dragAnchorScreen;

    // Proximity-visual tracking
    private Collider2D[] proximityBuffer;       // reused every frame — no GC allocs
    private PickupObject currentNearestPickup;  // the one whose visual is currently ON

    // ── Unity ─────────────────────────────────────────────────────────────────

    private void Awake()
    {
        aimRenderer = GetComponent<ThrowAimRenderer>();
        movement = GetComponent<PlayerMovement>();
        if (movement == null)
            movement = GetComponentInParent<PlayerMovement>();

        proximityBuffer = new Collider2D[proximityBufferSize];
    }

    private void Update()
    {
        // Always refresh the nearest-pickup visual, even when not holding anything
        UpdateProximityVisual();

        if (!interactHeld || heldObject == null) return;

        holdTimer += Time.deltaTime;

        if (!isCharging && holdTimer >= tapThreshold)
        {
            isCharging = true;
            dragAnchorScreen = GetPointerScreenPos();
            aimForce = minThrowForce;
            aimDirection = GetDefaultThrowDir();
            aimRenderer.Show();
        }

        if (isCharging)
        {
            UpdateAim();
            aimRenderer.UpdateArc(transform.position, aimDirection, aimForce);

            if (movement != null)
                movement.FaceDirection(aimDirection.x);
        }
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void OnInteractPressed()
    {
        if (heldObject == null) { TryPickUp(); return; }

        interactHeld = true;
        holdTimer = 0f;
        isCharging = false;
    }

    public void OnInteractReleased()
    {
        if (!interactHeld) return;
        interactHeld = false;

        if (heldObject == null) return;

        if (isCharging)
        {
            aimRenderer.Hide();
            ExecuteThrow(aimDirection, aimForce);
        }
        else
        {
            Drop();
        }

        isCharging = false;
    }

    // Legacy entry kept for compatibility
    public void TryInteract() => OnInteractPressed();

    // ── Proximity Visual ──────────────────────────────────────────────────────

    /// <summary>
    /// Each frame: find the closest PickupObject in range and show its visual.
    /// Hide the visual on any previously-tracked pickup that is no longer closest.
    /// Skips the scan entirely while the player is holding something (no pickup possible).
    /// </summary>
    private void UpdateProximityVisual()
    {
        // While holding an object there's nothing to highlight
        if (heldObject != null)
        {
            HideCurrentNearest();
            return;
        }

        if (interactPoint == null) return;

        int count = Physics2D.OverlapCircleNonAlloc(
            interactPoint.position, detectionRadius,
            proximityBuffer, interactableLayer);

        PickupObject nearest = null;
        float nearestSqDist = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            PickupObject po = proximityBuffer[i].GetComponent<PickupObject>();
            if (po == null) continue;

            float sqDist = ((Vector2)po.transform.position - (Vector2)interactPoint.position).sqrMagnitude;
            if (sqDist < nearestSqDist)
            {
                nearestSqDist = sqDist;
                nearest = po;
            }
        }

        // Nothing changed — early out
        if (nearest == currentNearestPickup) return;

        // Hide the old one
        HideCurrentNearest();

        // Show the new one
        currentNearestPickup = nearest;
        if (currentNearestPickup != null)
            currentNearestPickup.ShowPickupVisual();
    }

    private void HideCurrentNearest()
    {
        if (currentNearestPickup == null) return;
        currentNearestPickup.HidePickupVisual();
        currentNearestPickup = null;
    }

    // ── Aim logic ─────────────────────────────────────────────────────────────

    private void UpdateAim()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector2 currentScreen = GetPointerScreenPos();

        Vector3 worldAnchor = cam.ScreenToWorldPoint(new Vector3(dragAnchorScreen.x, dragAnchorScreen.y, cam.nearClipPlane));
        Vector3 worldCurrent = cam.ScreenToWorldPoint(new Vector3(currentScreen.x, currentScreen.y, cam.nearClipPlane));
        Vector2 worldDelta = (Vector2)(worldCurrent - worldAnchor);

        float dragDist = worldDelta.magnitude;

        aimDirection = dragDist > 0.01f ? worldDelta.normalized : GetDefaultThrowDir();

        float t = Mathf.Clamp01(dragDist / maxDragDistance);
        aimForce = Mathf.Lerp(minThrowForce, maxThrowForce, t);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void TryPickUp()
    {
        if (interactPoint == null) { Debug.LogError("[PlayerInteract] InteractPoint is NULL!"); return; }
        if (holdPoint == null) { Debug.LogError("[PlayerInteract] HoldPoint is NULL!"); return; }

        Collider2D hit = Physics2D.OverlapCircle(interactPoint.position, detectionRadius, interactableLayer);
        if (hit == null) { Debug.LogWarning("[PlayerInteract] Nothing in range on Interactable layer."); return; }

        IInteractable interactable = hit.GetComponent<IInteractable>();
        if (interactable == null) return;

        heldObject = interactable;
        heldObject.Interact(holdPoint);
        Debug.Log($"[PlayerInteract] Picked up {hit.gameObject.name}");
    }

    private void Drop()
    {
        if (heldObject == null) return;
        heldObject.Drop();
        heldObject = null;
        Debug.Log("[PlayerInteract] Dropped object.");
    }

    private void ExecuteThrow(Vector2 dir, float force)
    {
        if (heldObject == null) return;

        if (heldObject is PickupObject po)
        {
            bool frozen = TimeStopController.Instance != null && TimeStopController.Instance.IsFrozen;
            if (frozen) po.QueueThrow(dir, force);
            else po.ExecuteThrow(dir, force);
        }
        else
        {
            heldObject.Drop();
        }

        heldObject = null;
        Debug.Log($"[PlayerInteract] Threw | dir={dir} force={force:F1}");
    }

    private Vector2 GetDefaultThrowDir()
    {
        float facing = transform.localScale.x >= 0f ? 1f : -1f;
        return new Vector2(facing, 0.5f).normalized;
    }

    private static Vector2 GetPointerScreenPos()
    {
#if ENABLE_INPUT_SYSTEM
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse != null) return mouse.position.ReadValue();

        var touch = UnityEngine.InputSystem.Touchscreen.current;
        if (touch != null && touch.touches.Count > 0)
            return touch.touches[0].position.ReadValue();
#endif
        if (Input.touchCount > 0) return Input.GetTouch(0).position;
        return (Vector2)Input.mousePosition;
    }

    // ── Public queries ────────────────────────────────────────────────────────

    public bool IsHolding => heldObject != null;
    public float ChargePercent => isCharging ? Mathf.Clamp01(aimForce / maxThrowForce) : 0f;

    // ── Gizmos ────────────────────────────────────────────────────────────────

    private void OnDrawGizmos()
    {
        if (interactPoint == null) return;
        Gizmos.color = IsHolding ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(interactPoint.position, detectionRadius);
    }
}