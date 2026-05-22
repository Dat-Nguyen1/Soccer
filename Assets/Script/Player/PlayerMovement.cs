using UnityEngine;

/// <summary>
/// PlayerMovement — owns Rigidbody locomotion for the player.
///
/// Single responsibility: translate input into Rigidbody velocity
/// and expose speed readings for other systems.
///
/// Consumed by:
///   BodyController.SyncFootSpeed()  — reads GetCurrentSpeed()
///   BodyController.AutoSwitchGait() — reads GetActualSpeed()
///
/// Supports both kinematic and non-kinematic Rigidbody modes.
/// Kinematic   → MovePosition / MoveRotation
/// Physics     → linearVelocity / MoveRotation
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    public static PlayerMovement Instance { get; private set; }

    [Header("Movement")]
    [SerializeField] float _speed = 5f;

    [Header("Rotation")]
    [Tooltip("Turn speed in degrees/second.")]
    [SerializeField] float rotationSpeed = 180f;

    [Header("Knockback")]
    [Tooltip("0 = full knockback received. 1 = knockback completely negated.")]
    [SerializeField, Range(0f, 1f)] float _knockbackResistance = 0f;

    Rigidbody _rb;
    PlayerInput _playerInput;

    // Tracked internally so GetActualSpeed() works in kinematic mode
    Vector3 _kinematicVelocity = Vector3.zero;

    // ── Setup ─────────────────────────────────────────────────────────────────
    void Awake() { Instance = this; }

    public void Initialize(PlayerInput input)
    {
        _rb = GetComponent<Rigidbody>();
        _rb.freezeRotation = true;
        _rb.isKinematic = false;
        _rb.useGravity = true;
        _rb.constraints = RigidbodyConstraints.FreezeRotation;
        _playerInput = input;
    }

    // ── Speed API ─────────────────────────────────────────────────────────────
    public void SetSpeed(float s) => _speed = Mathf.Max(0f, s);
    public void AddSpeed(float d) => _speed = Mathf.Max(0f, _speed + d);

    /// <summary>Configured top speed. Used by BodyController to scale footSpeed.</summary>
    public float GetCurrentSpeed() => _speed;

    /// <summary>
    /// Actual XZ speed this frame — works in both kinematic and physics modes.
    /// Use this for gait transitions so acceleration curves are respected.
    /// </summary>
    public float GetActualSpeed()
    {
        if (_rb == null) return 0f;

        Vector3 flat = _rb.isKinematic
            ? new Vector3(_kinematicVelocity.x, 0f, _kinematicVelocity.z)
            : new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);

        return flat.magnitude;
    }

    // ── Knockback ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Pushes the player along <paramref name="direction"/> with
    /// <paramref name="force"/>, reduced by the player's knockback resistance.
    /// Works in both physics and kinematic Rigidbody modes.
    /// </summary>
    /// <param name="direction">Normalised world-space push direction.</param>
    /// <param name="force">Raw impulse magnitude before resistance is applied.</param>
    public void ApplyKnockback(Vector3 direction, float force)
    {
        if (_rb == null) return;

        float effectiveForce = force * (1f - _knockbackResistance);
        Vector3 impulse = direction * effectiveForce;

        if (_rb.isKinematic)
        {
            // In kinematic mode we can't AddForce; translate directly one frame.
            _rb.MovePosition(_rb.position + impulse * Time.fixedDeltaTime);
        }
        else
        {
            // Clear existing XZ velocity first so the hit always feels responsive.
            _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
            _rb.AddForce(impulse, ForceMode.Impulse);
        }
    }

    /// <summary>
    /// Clamps resistance to [0, 1]. Useful for upgrades or status effects.
    /// 0 = full knockback, 1 = immune.
    /// </summary>
    public void SetKnockbackResistance(float value) =>
        _knockbackResistance = Mathf.Clamp01(value);

    // ── Tick ──────────────────────────────────────────────────────────────────
    public void Tick(float deltaTime)
    {
        if (_playerInput == null) return;

        Vector2 input = _playerInput.GetMovementVector();
        Vector3 moveDir = new Vector3(input.x, 0f, input.y);

        if (_rb.isKinematic)
            MoveKinematic(moveDir, deltaTime);
        else
            Move(moveDir);

        Rotate(moveDir, deltaTime);
    }

    // ── Pause ─────────────────────────────────────────────────────────────────
    public void StopImmediately()
    {
        if (_rb == null) return;

        _kinematicVelocity = Vector3.zero;

        if (!_rb.isKinematic)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }
    }
    public void AddKnockbackResistance(float delta) =>
     _knockbackResistance = Mathf.Clamp01(_knockbackResistance + delta);
    public void SetPaused(bool paused)
    {
        if (paused) StopImmediately();
    }

    // ── Private ───────────────────────────────────────────────────────────────

    /// <summary>Physics mode — set velocity directly.</summary>
    void Move(Vector3 direction)
    {
        Vector3 vel = direction * _speed;
        vel.y = _rb.linearVelocity.y;   // preserve gravity
        _rb.linearVelocity = vel;
    }

    public void SetKinematic(bool kinematic)
    {
        if (_rb == null) return;
        _rb.isKinematic = kinematic;
        _rb.useGravity = !kinematic;
        if (kinematic) StopImmediately();
    }

    /// <summary>
    /// Kinematic mode — use MovePosition so the Rigidbody still
    /// participates in collision callbacks (OnCollisionEnter, etc.).
    /// </summary>
    void MoveKinematic(Vector3 direction, float deltaTime)
    {
        _kinematicVelocity = direction * _speed;
        Vector3 next = _rb.position + _kinematicVelocity * deltaTime;
        _rb.MovePosition(next);
    }

    void Rotate(Vector3 direction, float deltaTime)
    {
        if (direction.sqrMagnitude < 0.01f) return;

        Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
        Quaternion next = Quaternion.RotateTowards(
            _rb.rotation, target, rotationSpeed * deltaTime);

        _rb.MoveRotation(Quaternion.Euler(0f, next.eulerAngles.y, 0f));
    }
}