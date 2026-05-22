using UnityEngine;

/// <summary>
/// Gunner enemy — keeps a preferred distance from the player and
/// fires a straight bullet on a cooldown. Uses BaseEnemy for health/death.
///
/// Shoot cycle:
///   MOVING   — strafes/approaches until ShootInterval elapses
///   STOPPING — stands still for <aimDuration>, rotating to face player
///   FIRING   — fires burst then immediately returns to MOVING
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class GunnerEnemy : BaseEnemy
{
    [Header("Movement")]
    public float moveSpeed = 3f;
    [Tooltip("Gunner tries to stay at this distance from the player.")]
    public float preferredDistance = 10f;
    [Tooltip("How close it must be before it starts backing away.")]
    public float tooCloseDistance = 6f;

    [Header("Curve Movement")]
    public float curveFrequency = 1.5f;
    public float curveAmplitude = 0.8f;

    [Header("Shooting")]
    [Tooltip("Gunner only fires when the player is within this distance.")]
    public float shootRange = 14f;
    [Tooltip("Seconds the gunner moves before stopping to shoot again.")]
    public float shootInterval = 3f;
    [Tooltip("Seconds the gunner stands still while aiming before firing.")]
    public float aimDuration = 0.8f;
    [Tooltip("Number of shots fired per stop.")]
    public int burstCount = 1;
    [Tooltip("Delay between shots in a burst.")]
    public float burstDelay = 0.15f;

    public GameObject bulletPrefab;
    public Transform muzzlePoint;
    public float bulletSpeed = 15f;
    public float damage = 15f;
    [Tooltip("Small random angle (degrees) added to each shot.")]
    public float spreadAngle = 4f;
    public LayerMask playerLayer;

    [Header("Contact Damage")]
    [Tooltip("Damage dealt to the player on contact.")]
    public float contactDamage = 10f;
    [Tooltip("Tag used to identify the player collider.")]
    public string playerTag = "Player";

    [Header("Audio")]
    public SoundDefinition shootSound;

    [Header("Barrel Animation")]
    [Tooltip("Transform of the barrel that spins on its local X axis while firing.")]
    [SerializeField] Transform barrelRoot;
    [Tooltip("Spin speed in degrees per second while firing.")]
    [SerializeField] float barrelSpeedDeg = 360f;

    // ── State machine ─────────────────────────────────────────────────────────
    enum GunnerState { Moving, Aiming, Firing }
    GunnerState _gunnerState = GunnerState.Moving;

    float _stateTimer;
    int _burstShotsFired;
    float _burstTimer;

    // ── Private ───────────────────────────────────────────────────────────────
    Rigidbody _rb;
    Transform _player;
    float _phaseOffset;

    // ── Unity ─────────────────────────────────────────────────────────────────
    protected override void Awake()
    {
        base.Awake();
        _rb = GetComponent<Rigidbody>();
        _phaseOffset = Random.Range(0f, Mathf.PI * 2f);

        if (_rb != null)
        {
            _rb.useGravity = false;
            _rb.freezeRotation = true;
        }
    }

    protected override void Start()
    {
        base.Start();
        CachePlayer();
        // Stagger first shot so not all gunners fire simultaneously
        _stateTimer = Random.Range(0f, shootInterval);
    }

    void Update()
    {
        if (IsDead || IsFrozen || _player == null) return;

        switch (_gunnerState)
        {
            case GunnerState.Moving: UpdateMoving(); break;
            case GunnerState.Aiming: UpdateAiming(); break;
            case GunnerState.Firing: UpdateFiring(); break;
        }
    }

    // ── Contact damage ────────────────────────────────────────────────────────

    void OnCollisionEnter(Collision collision) => TryDealContactDamage(collision.gameObject);
    void OnCollisionStay(Collision collision) => TryDealContactDamage(collision.gameObject);
    void OnTriggerEnter(Collider other) => TryDealContactDamage(other.gameObject);
    void OnTriggerStay(Collider other) => TryDealContactDamage(other.gameObject);

    // ── Pool reset ────────────────────────────────────────────────────────────
    protected override void OnSpawned()
    {
        CachePlayer();
        _gunnerState = GunnerState.Moving;
        _stateTimer = Random.Range(0f, shootInterval);
        _phaseOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    // ── State: Moving ─────────────────────────────────────────────────────────

    void UpdateMoving()
    {
        Move();

        float dist = Vector3.Distance(transform.position, _player.position);
        if (dist > shootRange) return;   // too far — keep moving, don't count down

        _stateTimer += Time.deltaTime;
        if (_stateTimer >= shootInterval)
            EnterAiming();
    }

    // ── State: Aiming (standing still, rotating to face player) ──────────────

    void UpdateAiming()
    {
        FacePlayer();

        _stateTimer += Time.deltaTime;
        if (_stateTimer >= aimDuration)
            EnterFiring();
    }

    // ── State: Firing (still, fires burst then returns to moving) ─────────────

    void UpdateFiring()
    {
        FacePlayer();
        SpinBarrel(Time.deltaTime);

        // Tick burst cooldown
        _burstTimer -= Time.deltaTime;
        if (_burstTimer > 0f) return;

        Shoot();
        _burstShotsFired++;
        _burstTimer = burstDelay;

        if (_burstShotsFired >= burstCount)
            EnterMoving();
    }

    // ── Transitions ───────────────────────────────────────────────────────────

    void EnterMoving()
    {
        _gunnerState = GunnerState.Moving;
        _stateTimer = 0f;
    }

    void EnterAiming()
    {
        _gunnerState = GunnerState.Aiming;
        _stateTimer = 0f;
    }

    void EnterFiring()
    {
        _gunnerState = GunnerState.Firing;
        _burstShotsFired = 0;
        _burstTimer = 0f;   // fire immediately on first tick
    }

    // ── Movement & rotation helpers ───────────────────────────────────────────

    void Move()
    {
        Vector3 toPlayer = _player.position - transform.position;
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude;
        if (dist < 0.001f) return;

        Vector3 dir = toPlayer / dist;

        Vector3 radialMove = Vector3.zero;
        if (dist > preferredDistance)
            radialMove = dir;
        else if (dist < tooCloseDistance)
            radialMove = -dir;

        Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
        float wave = Mathf.Sin(curveFrequency * Time.time + _phaseOffset) * curveAmplitude;
        Vector3 moveDir = (radialMove + perp * wave).normalized;

        Vector3 newPos = _rb.position + moveDir * moveSpeed * Time.deltaTime;
        newPos.y = _rb.position.y;
        _rb.MovePosition(newPos);

        // Face movement direction, not player, while moving
        if (moveDir.sqrMagnitude > 0.001f)
            _rb.MoveRotation(Quaternion.LookRotation(moveDir));
    }

    void FacePlayer()
    {
        Vector3 toPlayer = _player.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.001f) return;
        _rb.MoveRotation(Quaternion.LookRotation(toPlayer.normalized));
    }

    // ── Barrel animation ──────────────────────────────────────────────────────

    void SpinBarrel(float dt)
    {
        if (barrelRoot == null) return;
        barrelRoot.Rotate(barrelSpeedDeg * dt, 0f, 0f, Space.Self);
    }

    // ── Shoot ─────────────────────────────────────────────────────────────────

    void Shoot()
    {
        if (bulletPrefab == null || _player == null) return;

        Vector3 origin = muzzlePoint != null ? muzzlePoint.position : transform.position;

        // Flat direction — no Y so bullet never angles up or down
        Vector3 toPlayer = _player.position - origin;
        toPlayer.y = 0f;
        toPlayer.Normalize();

        toPlayer = Quaternion.Euler(
            0f,                                      // no vertical spread
            Random.Range(-spreadAngle, spreadAngle), // horizontal spread only
            0f) * toPlayer;

        GameObject go = Instantiate(bulletPrefab, origin, Quaternion.LookRotation(toPlayer));
        var bullet = go.GetComponent<EnemyBullet>();
        if (bullet != null)
        {
            bullet.speed = bulletSpeed;
            bullet.InitEnemy(damage, playerLayer);
        }

        if (shootSound != null)
            AudioSoundManager.Play(shootSound, origin);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    void TryDealContactDamage(GameObject other)
    {
        if (!other.CompareTag(playerTag)) return;
        PlayerStatsManager.Instance?.TakeDamage(contactDamage);
    }

    void CachePlayer()
    {
        if (_player != null) return;
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) _player = p.transform;
        else Debug.LogWarning($"[GunnerEnemy:{name}] Player not found.");
    }
}