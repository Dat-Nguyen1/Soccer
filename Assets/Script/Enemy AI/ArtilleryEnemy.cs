using UnityEngine;

public class ArtilleryEnemy : BaseEnemy
{
    // ─────────────────────────────────────────────────────────────────────────
    #region Inspector Fields

    [Header("References")]
    [SerializeField] Transform _firePoint;
    [SerializeField] ArtilleryShell _shellPrefab;
    [SerializeField] ArtilleryLandingMarker _landingMarkerPrefab;
    [SerializeField] BulletPool _shellPool;
    [SerializeField] GameObject _muzzleVFX;

    [Header("Combat")]
    [SerializeField] LayerMask _playerLayer;
    [SerializeField] float _detectionRange = 20f;
    [SerializeField] float _damage = 25f;

    [Header("Contact Damage")]
    [Tooltip("Damage dealt to the player on contact.")]
    [SerializeField] float _contactDamage = 10f;
    [Tooltip("Tag used to identify the player collider.")]
    [SerializeField] string _playerTag = "Player";

    [Header("Shoot Cycle")]
    [Tooltip("Seconds the artillery moves before stopping to aim again.")]
    [SerializeField] float _shootInterval = 4f;
    [Tooltip("Seconds spent standing still with marker visible before firing.")]
    [SerializeField] float _aimDuration = 1.5f;

    [Header("Movement")]
    [Tooltip("Speed while repositioning between shots.")]
    [SerializeField] float _moveSpeed = 2f;
    [Tooltip("Frequency of the lateral weave while moving.")]
    [SerializeField] float _curveFrequency = 1f;
    [Tooltip("Amplitude of the lateral weave while moving.")]
    [SerializeField] float _curveAmplitude = 0.5f;
    [Tooltip("Preferred distance from the player while repositioning.")]
    [SerializeField] float _preferredDistance = 16f;

    [Header("Shell Arc")]
    [SerializeField] float _peakHeight = 14f;
    [SerializeField] float _flightDuration = 2f;

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Private State

    enum ArtilleryState { Idle, Moving, Aiming, Firing }
    ArtilleryState _state = ArtilleryState.Idle;
    float _stateTimer;
    float _phaseOffset;

    Transform _player;
    Rigidbody _rb;

    ArtilleryLandingMarker _activeMarker;
    Vector3 _targetPos;

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region BaseEnemy Overrides

    protected override void Awake()
    {
        base.Awake();

        _phaseOffset = Random.Range(0f, Mathf.PI * 2f);

        _rb = GetComponent<Rigidbody>();
        if (_rb != null)
        {
            _rb.useGravity = false;
            _rb.freezeRotation = true;
        }
    }

    protected override void OnSpawned()
    {
        _player = FindPlayerTransform();
        if (_player == null)
            Debug.LogWarning("[ArtilleryEnemy] No player found! Check _playerLayer assignment.");

        _stateTimer = Random.Range(0f, _shootInterval);
        _state = ArtilleryState.Idle;
        _activeMarker?.ForceHide();
        _activeMarker = null;
    }

    protected override void OnDied_Internal()
    {
        _activeMarker?.ForceHide();
        Destroy(gameObject);
    }

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Unity Lifecycle

    void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
        if (_player == null) return;
        if (IsDead) return;

        switch (_state)
        {
            case ArtilleryState.Idle: UpdateIdle(); break;
            case ArtilleryState.Moving: UpdateMoving(); break;
            case ArtilleryState.Aiming: UpdateAiming(); break;
            case ArtilleryState.Firing: UpdateFiring(); break;
        }
    }

    void OnDestroy()
    {
        _activeMarker?.ForceHide();
    }

    // ── Contact damage ────────────────────────────────────────────────────────

    void OnCollisionEnter(Collision collision) => TryDealContactDamage(collision.gameObject);
    void OnCollisionStay(Collision collision) => TryDealContactDamage(collision.gameObject);
    void OnTriggerEnter(Collider other) => TryDealContactDamage(other.gameObject);
    void OnTriggerStay(Collider other) => TryDealContactDamage(other.gameObject);

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region State Machine

    void UpdateIdle()
    {
        if (Vector3.Distance(transform.position, _player.position) <= _detectionRange)
            EnterMoving();
    }

    void UpdateMoving()
    {
        Move();

        if (Vector3.Distance(transform.position, _player.position) > _detectionRange) return;

        _stateTimer += Time.deltaTime;
        if (_stateTimer >= _shootInterval)
            EnterAiming();
    }

    void UpdateAiming()
    {
        FacePlayer();

        _stateTimer += Time.deltaTime;
        if (_stateTimer >= _aimDuration)
            EnterFiring();
    }

    void UpdateFiring()
    {
        Fire();
        EnterMoving();
    }

    // ── Transitions ──────────────────────────────────────────────────────────

    void EnterMoving()
    {
        _state = ArtilleryState.Moving;
        _stateTimer = 0f;
    }

    void EnterAiming()
    {
        _state = ArtilleryState.Aiming;
        _stateTimer = 0f;

        _targetPos = GetPlayerGroundPosition();
        _activeMarker = SpawnMarker(_targetPos);
    }

    void EnterFiring()
    {
        _state = ArtilleryState.Firing;
    }

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Movement & Rotation

    void Move()
    {
        if (_rb == null) return;

        Vector3 toPlayer = _player.position - transform.position;
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude;
        if (dist < 0.001f) return;

        Vector3 dir = toPlayer / dist;

        Vector3 radialMove = dist > _preferredDistance ? dir : -dir;

        Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
        float wave = Mathf.Sin(_curveFrequency * Time.time + _phaseOffset) * _curveAmplitude;
        Vector3 moveDir = (radialMove + perp * wave).normalized;

        Vector3 newPos = _rb.position + moveDir * _moveSpeed * Time.deltaTime;
        newPos.y = _rb.position.y;
        _rb.MovePosition(newPos);

        if (moveDir.sqrMagnitude > 0.001f)
            _rb.MoveRotation(Quaternion.LookRotation(moveDir));
    }

    void FacePlayer()
    {
        if (_rb == null) return;
        Vector3 toPlayer = _player.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.001f) return;
        _rb.MoveRotation(Quaternion.LookRotation(toPlayer.normalized));
    }

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Fire

    void Fire()
    {
        if (_muzzleVFX != null)
            Instantiate(_muzzleVFX, _firePoint.position, _firePoint.rotation);

        ArtilleryShell shell = SpawnShell();
        if (shell == null) return;

        shell.transform.position = _firePoint.position;
        shell.transform.rotation = _firePoint.rotation;
        shell.flightDuration = _flightDuration;
        shell.peakHeight = _peakHeight;
        shell.InitEnemy(_damage, _playerLayer);
        shell.SetTarget(_targetPos, _activeMarker);

        _activeMarker?.Lock();
        _activeMarker = null;
    }

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Helpers

    void TryDealContactDamage(GameObject other)
    {
        if (!other.CompareTag(_playerTag)) return;
        PlayerStatsManager.Instance?.TakeDamage(_contactDamage);
    }

    Vector3 GetPlayerGroundPosition()
    {
        Vector3 pos = _player.position;
        pos.y = transform.position.y;
        return pos;
    }

    ArtilleryShell SpawnShell()
    {
        if (_shellPool != null)
        {
            BulletBase b = _shellPool.Get(_firePoint.position, _firePoint.rotation);
            if (b is ArtilleryShell s) return s;
            Debug.LogWarning("[ArtilleryEnemy] Pool returned wrong bullet type.");
            return null;
        }

        if (_shellPrefab != null)
            return Instantiate(_shellPrefab);

        Debug.LogError("[ArtilleryEnemy] No shellPrefab or shellPool assigned!");
        return null;
    }

    ArtilleryLandingMarker SpawnMarker(Vector3 pos)
    {
        if (_landingMarkerPrefab == null)
        {
            Debug.LogWarning("[ArtilleryEnemy] No landingMarkerPrefab assigned.");
            return null;
        }

        ArtilleryLandingMarker m = Instantiate(_landingMarkerPrefab);
        m.Show(pos);
        return m;
    }

    Transform FindPlayerTransform()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, 1000f, _playerLayer);
        return hits.Length > 0 ? hits[0].transform.root : null;
    }

    #endregion

    // ─────────────────────────────────────────────────────────────────────────
    #region Gizmos

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 1f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, _detectionRange);

        Gizmos.color = new Color(0f, 0.5f, 1f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, _preferredDistance);

        if (_firePoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(_firePoint.position, 0.15f);
        }
    }

    #endregion
}