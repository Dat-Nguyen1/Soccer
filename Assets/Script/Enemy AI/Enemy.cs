using UnityEngine;

/// <summary>
/// Standard chasing enemy. Moves via EnemyManager job system with
/// sinusoidal curve movement. Damage cooldown and hurt sound are
/// handled by PlayerStatsManager.
/// </summary>
public class Enemy : BaseEnemy, IBulletPassThrough
{
    [Header("Chase")]
    public float moveSpeed = 5f;

    [Header("Contact Damage")]
    [Tooltip("Damage dealt to the player per hit.")]
    public float contactDamage = 10f;
    [Tooltip("Tag used to identify the player collider.")]
    public string playerTag = "Player";

    // ── Curve movement (set from EnemyManager on Awake) ───────────────────────
    public float CurveFrequency { get; private set; }
    public float CurveAmplitude { get; private set; }
    public float CurvePhase { get; private set; }

    // ── Private state ─────────────────────────────────────────────────────────
    Rigidbody _rb;
    Transform _player;

    // ── Properties (read by EnemyManager job) ─────────────────────────────────
    public Vector3 RigidbodyPosition => _rb != null ? _rb.position : transform.position;
    public float MoveSpeed => moveSpeed;

    // ── Unity ─────────────────────────────────────────────────────────────────
    protected override void Awake()
    {
        base.Awake();
        _rb = GetComponent<Rigidbody>();
        AssignCurveValues();
    }

    protected override void Start()
    {
        CachePlayer();
    }

    void FixedUpdate() => FixedUpdateBase();

    // ── Collision damage ──────────────────────────────────────────────────────

    void OnCollisionEnter(Collision collision) => TryDealDamage(collision.gameObject);
    void OnCollisionStay(Collision collision) => TryDealDamage(collision.gameObject);
    void OnTriggerEnter(Collider other) => TryDealDamage(other.gameObject);
    void OnTriggerStay(Collider other) => TryDealDamage(other.gameObject);

    // ── Pool reset ────────────────────────────────────────────────────────────
    protected override void OnSpawned()
    {
        CachePlayer();
        AssignCurveValues();   // re-randomise weave on each pool pull
    }

    // ── Job result ────────────────────────────────────────────────────────────
    public void ApplyJobResult(EnemyMoveData result)
    {
        if (IsFrozen || _rb == null) return;

        Vector3 newPos = result.newPosition;
        newPos.y = _rb.position.y + (_rb.linearVelocity.y * Time.fixedDeltaTime);
        _rb.MovePosition(newPos);

        if (result.newForward.sqrMagnitude > 0.001f)
            _rb.MoveRotation(Quaternion.LookRotation(result.newForward));
    }

    // ── Teleport ──────────────────────────────────────────────────────────────
    public void Teleport(Vector3 newPos)
    {
        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _rb.MovePosition(newPos);
        }
        else
        {
            transform.position = newPos;
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    void TryDealDamage(GameObject other)
    {
        if (!other.CompareTag(playerTag)) return;
        PlayerStatsManager.Instance?.TakeDamage(contactDamage);
    }

    void AssignCurveValues()
    {
        if (EnemyManager.Instance != null)
        {
            var (freq, amp, phase) = EnemyManager.Instance.GetRandomCurveValues();
            CurveFrequency = freq;
            CurveAmplitude = amp;
            CurvePhase = phase;
        }
        else
        {
            CurveFrequency = 2f;
            CurveAmplitude = 0.6f;
            CurvePhase = Random.Range(0f, Mathf.PI * 2f);
        }
    }

    void CachePlayer()
    {
        if (_player != null) return;
        GameObject p = GameObject.FindWithTag(playerTag);
        if (p != null) _player = p.transform;
        else Debug.LogError($"[{name}] Player not found.");
    }
}