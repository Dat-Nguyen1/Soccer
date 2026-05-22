using UnityEngine;

/// <summary>
/// One pooled EXP orb.
///
/// LAYER SETUP (required):
///   • Assign every ExpOrb prefab to the "ExpOrb" layer.
///   • In Physics Layer Collision Matrix make only ExpOrb ↔ Player collide.
///   • The SphereCollider on this orb must NOT be a trigger (so OnTriggerEnter on the player fires).
///
/// Colors:  Light = light blue | Medium = light green | Heavy = yellow
/// States:  Idle (bob + spin) → Attracted (fly to player) → Collected (return to pool)
/// </summary>
public class ExpOrb : MonoBehaviour
{
    // ── Set by pool ───────────────────────────────────────────────────────────
    [HideInInspector] public ExpOrbType orbType;
    [HideInInspector] public float expAmount;

    // ── Bob tuning ────────────────────────────────────────────────────────────
    [Header("Idle Bob")]
    [SerializeField] float _bobHeight = 0.2f;
    [SerializeField] float _bobSpeed = 2f;
    [SerializeField] float _rotateSpeed = 90f;

    // ── Colors ────────────────────────────────────────────────────────────────
    static readonly Color LightColor = new UnityEngine.Color(0.678f, 0.847f, 0.902f);
    static readonly Color MediumColor = new UnityEngine.Color(0.565f, 0.933f, 0.565f);
    static readonly Color HeavyColor = new UnityEngine.Color(1.000f, 0.843f, 0.000f);

    // ── Runtime ───────────────────────────────────────────────────────────────
    Transform _player;
    PlayerStatsManager _stats;
    Renderer _renderer;
    bool _attracted;
    float _bobOffset;
    Vector3 _spawnPos;

    void Awake()
    {
        _renderer = GetComponentInChildren<Renderer>();
    }

    // ── Pool handshake ────────────────────────────────────────────────────────

    public void OnSpawn(Transform player, PlayerStatsManager stats)
    {
        _player = player;
        _stats = stats;
        _attracted = false;
        _spawnPos = transform.position;
        _bobOffset = UnityEngine.Random.Range(0f, UnityEngine.Mathf.PI * 2f);
        ApplyColor();
    }

    /// <summary>Called by PlayerPickupStats.OnTriggerEnter when the player's magnet sphere overlaps this orb.</summary>
    public void Attract() => _attracted = true;

    // ── Unity ─────────────────────────────────────────────────────────────────

    void Update()
    {
        if (_attracted)
            FlyToPlayer();
        else
            BobAndSpin();
    }

    // ── Idle ──────────────────────────────────────────────────────────────────

    void BobAndSpin()
    {
        float y = _spawnPos.y + UnityEngine.Mathf.Sin(UnityEngine.Time.time * _bobSpeed + _bobOffset) * _bobHeight;
        transform.position = new UnityEngine.Vector3(_spawnPos.x, y, _spawnPos.z);
        transform.Rotate(UnityEngine.Vector3.up, _rotateSpeed * UnityEngine.Time.deltaTime, Space.World);
    }

    // ── Attracted ─────────────────────────────────────────────────────────────

    void FlyToPlayer()
    {
        if (_player == null || PlayerPickupStats.Instance == null) return;

        float dist = UnityEngine.Vector3.Distance(transform.position, _player.position);
        float speed = PlayerPickupStats.Instance.AttractBaseSpeed
                    + (1f / UnityEngine.Mathf.Max(dist, 0.1f)) * PlayerPickupStats.Instance.AttractAccel;

        transform.position = UnityEngine.Vector3.MoveTowards(
            transform.position,
            _player.position,
            speed * UnityEngine.Time.deltaTime
        );

        transform.Rotate(UnityEngine.Vector3.up, _rotateSpeed * 3f * UnityEngine.Time.deltaTime, Space.World);

        if (dist <= PlayerPickupStats.Instance.CollectRadius)
            Collect();
    }

    void Collect()
    {
        _stats?.GainExp(expAmount);
        ExpOrbPool.Instance.Return(this);
    }

    // ── Color ─────────────────────────────────────────────────────────────────

    void ApplyColor()
    {
        if (_renderer == null) return;

        UnityEngine.Color c = orbType switch
        {
            ExpOrbType.Light => LightColor,
            ExpOrbType.Medium => MediumColor,
            ExpOrbType.Heavy => HeavyColor,
            _ => UnityEngine.Color.white
        };

        var mpb = new UnityEngine.MaterialPropertyBlock();
        _renderer.GetPropertyBlock(mpb);
        mpb.SetColor("_Color", c);
        _renderer.SetPropertyBlock(mpb);
    }
}