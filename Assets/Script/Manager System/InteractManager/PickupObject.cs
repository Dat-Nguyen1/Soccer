// PickupObject.cs
using UnityEngine;

/// <summary>
/// Attach to any pickable GameObject.
/// Supports normal hold-follow, immediate throw, and queued throw (fires when time resumes).
/// Requires Rigidbody2D. Collider2D must be on the Interactable layer.
///
/// Assign a child GameObject to <pickupVisual> in the Inspector (e.g. a world-space
/// canvas prompt, an animated sprite, a glow sprite, etc.).  PlayerInteract will call
/// ShowPickupVisual / HidePickupVisual when the player enters / leaves detection range.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PickupObject : MonoBehaviour, IInteractable
{
    [Header("Hold Settings")]
    [SerializeField] private float followSpeed = 20f;

    [Header("Throw Feel")]
    [Tooltip("Random spin added on throw (degrees/sec). Gives the object a natural tumble.")]
    [SerializeField] private float throwSpinRange = 180f;

    [Tooltip("How much the object's current held velocity carries into the throw. " +
             "0 = pure throw force, 1 = full momentum addition.")]
    [SerializeField] private float momentumCarry = 0.3f;

    [Tooltip("Drag applied while the object is in flight after a throw. " +
             "Higher = slows down faster. 0 = pure physics.")]
    [SerializeField] private float throwLinearDrag = 0.5f;

    [Header("Proximity Visual")]
    [Tooltip("Child GameObject shown when the player is close enough to pick this up. " +
             "Can be a world-space canvas, a sprite, a particle system root, etc.")]
    [SerializeField] private GameObject pickupVisual;

    private Rigidbody2D rb;
    private Collider2D col;
    private Transform holdPoint;
    private bool isHeld;

    private float savedDrag;

    // Queued throw data
    private bool throwQueued;
    private Vector2 queuedThrowDir;
    private float queuedThrowForce;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        savedDrag = rb.linearDamping;

        // Start hidden — PlayerInteract drives visibility
        if (pickupVisual != null)
            pickupVisual.SetActive(false);
    }

    private void OnEnable() => TimeStopController.OnFreezeToggled += OnFreezeToggled;
    private void OnDisable() => TimeStopController.OnFreezeToggled -= OnFreezeToggled;

    private void FixedUpdate()
    {
        if (!isHeld || holdPoint == null) return;
        Vector2 delta = (Vector2)holdPoint.position - rb.position;
        rb.linearVelocity = delta * followSpeed;
    }

    // ── Proximity Visual API ──────────────────────────────────────────────────

    /// <summary>Called by PlayerInteract when the player enters pickup range.</summary>
    public void ShowPickupVisual()
    {
        if (pickupVisual != null && !isHeld)
            pickupVisual.SetActive(true);
    }

    /// <summary>Called by PlayerInteract when the player leaves pickup range.</summary>
    public void HidePickupVisual()
    {
        if (pickupVisual != null)
            pickupVisual.SetActive(false);
    }

    // ── IInteractable ─────────────────────────────────────────────────────────

    public void Interact(Transform point)
    {
        HidePickupVisual();   // hide prompt the moment it's picked up

        holdPoint = point;
        isHeld = true;
        throwQueued = false;

        if (col) col.isTrigger = true;
        rb.gravityScale = 0f;
        rb.angularVelocity = 0f;
        rb.linearVelocity = Vector2.zero;
        rb.linearDamping = savedDrag;
    }

    public void Drop()
    {
        isHeld = false;
        holdPoint = null;
        throwQueued = false;

        if (col) col.isTrigger = false;
        rb.gravityScale = 1f;
        rb.linearVelocity = Vector2.zero;
        rb.linearDamping = savedDrag;
    }

    // ── Throw API ─────────────────────────────────────────────────────────────

    /// <summary>Throw immediately (time is running).</summary>
    public void ExecuteThrow(Vector2 direction, float force)
    {
        isHeld = false;
        holdPoint = null;
        throwQueued = false;

        if (col) col.isTrigger = false;
        rb.gravityScale = 1f;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.linearDamping = throwLinearDrag;

        Vector2 carried = rb.linearVelocity * momentumCarry;
        rb.linearVelocity = carried;
        rb.AddForce(direction.normalized * force, ForceMode2D.Impulse);
        rb.angularVelocity = Random.Range(-throwSpinRange, throwSpinRange);
    }

    /// <summary>
    /// Store throw intent; fires automatically when time resumes.
    /// The object stays frozen in place until then.
    /// </summary>
    public void QueueThrow(Vector2 direction, float force)
    {
        isHeld = false;
        holdPoint = null;

        queuedThrowDir = direction;
        queuedThrowForce = force;
        throwQueued = true;

        if (col) col.isTrigger = false;
        rb.gravityScale = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        Debug.Log($"[PickupObject] Throw queued: dir={direction}, force={force:F1}");
    }

    // ── Time-stop listener ────────────────────────────────────────────────────

    private void OnFreezeToggled(bool isFrozen)
    {
        if (isFrozen)
        {
            if (!throwQueued && !isHeld)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.bodyType = RigidbodyType2D.Kinematic;
            }
        }
        else
        {
            if (throwQueued)
            {
                throwQueued = false;
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = 1f;
                rb.linearDamping = throwLinearDrag;

                rb.linearVelocity = Vector2.zero;
                rb.AddForce(queuedThrowDir.normalized * queuedThrowForce, ForceMode2D.Impulse);
                rb.angularVelocity = Random.Range(-throwSpinRange, throwSpinRange);

                Debug.Log("[PickupObject] Queued throw executed on time-resume.");
            }
            else if (!isHeld)
            {
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = 1f;
                rb.linearDamping = savedDrag;
            }
        }
    }
}