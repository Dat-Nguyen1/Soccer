// PlayerMovement.cs
using UnityEngine;

/// <summary>
/// Executes movement commands. Called by PlayerController.
/// No Update, no input — purely responds to commands.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [Header("Jump")]
    [SerializeField] private float jumpForce = 10f;
    [Header("Ground Check")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.1f;
    [Header("Wall Slide Fix")]
    [Tooltip("How strongly gravity is re-applied while falling into a wall. 1 = normal, higher = snappier fall.")]
    [SerializeField] private float fallGravityMultiplier = 2.5f;
    [Header("Slope")]
    [SerializeField] private PhysicsMaterial2D frictionMaterial;
    [SerializeField] private PhysicsMaterial2D slipperyMaterial;
    [SerializeField] EffectDefinition jumpEffect;
    [SerializeField] SoundDefinition jumpSound;
    public Transform jumpEffectPos;

    private Rigidbody2D rb;
    private Collider2D col;
    private bool isFacingRight = true;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
    }

    private void FixedUpdate()
    {
        ApplyFallGravity();
    }

    // ── Public commands ───────────────────────────────────────────────────────
    public void Move(float horizontal)
    {
        rb.linearVelocity = new Vector2(horizontal * moveSpeed, rb.linearVelocity.y);

        if (horizontal > 0f && !isFacingRight) Flip();
        else if (horizontal < 0f && isFacingRight) Flip();

        col.sharedMaterial = Mathf.Abs(horizontal) > 0.01f ? slipperyMaterial : frictionMaterial;
    }

    public bool TryJump()
    {
        if (!IsGrounded()) return false;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
        EffectManager.Play(jumpEffect, jumpEffectPos.transform.position);
        AudioSoundManager.Play(jumpSound, transform.position);
        return true;
    }

    public bool IsGrounded() =>
        groundCheck != null &&
        Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

    /// <summary>
    /// Forces the sprite to face a given horizontal direction without applying movement.
    /// Called by PlayerInteract while aiming so the player turns to face the throw arc.
    /// Pass a positive value to face right, negative to face left. Zero is ignored.
    /// </summary>
    public void FaceDirection(float horizontalDir)
    {
        if (horizontalDir > 0f && !isFacingRight) Flip();
        else if (horizontalDir < 0f && isFacingRight) Flip();
    }

    // ── Private helpers ───────────────────────────────────────────────────────
    private void Flip()
    {
        isFacingRight = !isFacingRight;
        Vector3 scale = transform.localScale;
        scale.x *= -1f;
        transform.localScale = scale;
    }

    private void ApplyFallGravity()
    {
        if (rb.linearVelocity.y < 0f)
            rb.AddForce(Vector2.down * (-Physics2D.gravity.y * (fallGravityMultiplier - 1f)),
                        ForceMode2D.Force);
    }

    private void OnDrawGizmos()
    {
        if (groundCheck == null) return;
        bool grounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        Gizmos.color = grounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}