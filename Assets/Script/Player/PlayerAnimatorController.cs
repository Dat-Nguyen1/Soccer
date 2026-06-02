// PlayerAnimatorController.cs
using System.Collections;
using UnityEngine;

/// <summary>
/// Reads movement state from PlayerMovement (on parent) and drives the Animator.
/// HandleDeath() is called directly by PlayerDeath — no events involved.
///
/// Hierarchy: PlayerRoot (PlayerMovement, Rigidbody2D, PlayerDeath) -> Player (Animator, this script)
///
/// Animator setup:
///   Add Bool parameter "IsDead"
///   Transition: Any State → Death (IsDead = true, Can Transition To Self = OFF)
///   Death clip → loop OFF
/// </summary>
[RequireComponent(typeof(Animator))]
public class PlayerAnimatorController : MonoBehaviour
{
    [Header("Respawn")]
    [Tooltip("Seconds after death before the player respawns. Match your death clip length.")]
    [SerializeField] private float respawnDelay = 2f;

    // ── Animator param hashes ─────────────────────────────────────────────────
    private static readonly int ParamSpeed = Animator.StringToHash("Speed");
    private static readonly int ParamIsMoving = Animator.StringToHash("IsMoving");
    private static readonly int ParamIsGrounded = Animator.StringToHash("IsGrounded");
    private static readonly int ParamVelocityY = Animator.StringToHash("VelocityY");
    private static readonly int ParamIsDead = Animator.StringToHash("IsDead");

    // ── References ────────────────────────────────────────────────────────────
    private Animator animator;
    private PlayerMovement movement;
    private Rigidbody2D rb;
    private PlayerDeath death;

    // ── Spawn data ────────────────────────────────────────────────────────────
    private Vector3 spawnPosition;
    private bool isDead;

    // ── Awake ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        animator = GetComponent<Animator>();
        movement = GetComponentInParent<PlayerMovement>();
        rb = GetComponentInParent<Rigidbody2D>();
        death = GetComponentInParent<PlayerDeath>();

        if (movement == null) Debug.LogError("[PlayerAnimatorController] PlayerMovement not found on parent!", this);
        if (rb == null) Debug.LogError("[PlayerAnimatorController] Rigidbody2D not found on parent!", this);
        if (death == null) Debug.LogError("[PlayerAnimatorController] PlayerDeath not found on parent!", this);

        // Store the very first world position of PlayerRoot as the permanent spawn point
        spawnPosition = transform.parent != null
            ? transform.parent.position
            : transform.position;
    }

    // ── Update ────────────────────────────────────────────────────────────────
    private void Update()
    {
        if (isDead || rb == null || movement == null) return;

        float speedX = Mathf.Abs(rb.linearVelocity.x);
        animator.SetFloat(ParamSpeed, speedX);
        animator.SetBool(ParamIsMoving, speedX > 0.1f);
        animator.SetBool(ParamIsGrounded, movement.IsGrounded());
        animator.SetFloat(ParamVelocityY, rb.linearVelocity.y);
    }

    // ── Called directly by PlayerDeath ────────────────────────────────────────
    public void HandleDeath()
    {
        if (isDead) return;
        isDead = true;

        // Freeze physics
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        // Reset all movement params then trigger death
        animator.SetFloat(ParamSpeed, 0f);
        animator.SetBool(ParamIsMoving, false);
        animator.SetBool(ParamIsGrounded, true);
        animator.SetFloat(ParamVelocityY, 0f);
        animator.SetBool(ParamIsDead, true);

        StartCoroutine(RespawnRoutine());
    }

    // ── Respawn ───────────────────────────────────────────────────────────────
    private IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(respawnDelay);

        // Reset state flags
        isDead = false;
        animator.SetBool(ParamIsDead, false);

        // Teleport PlayerRoot back to spawn
        Transform root = transform.parent != null ? transform.parent : transform;
        root.position = spawnPosition;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        // Re-enable input and allow dying again
        if (death != null)
        {
            death.IsDead = false;

            var controller = death.GetComponent<PlayerController>();
            if (controller != null) controller.enabled = true;
        }

        Debug.Log("[PlayerAnimatorController] Player respawned at " + spawnPosition);
    }
}