using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Singleton object pool for EXP orbs.
/// Pre-warms three stacks (Light / Medium / Heavy).
/// Place on an empty GameObject in the scene and assign the three prefabs.
/// </summary>
public class ExpOrbPool : MonoBehaviour
{
    public static ExpOrbPool Instance { get; private set; }

    [Header("Orb Prefabs (must have ExpOrb component)")]
    [SerializeField] ExpOrb _lightPrefab;
    [SerializeField] ExpOrb _mediumPrefab;
    [SerializeField] ExpOrb _heavyPrefab;

    [Header("Pre-warm Counts")]
    [SerializeField] int _lightPoolSize = 60;
    [SerializeField] int _mediumPoolSize = 30;
    [SerializeField] int _heavyPoolSize = 10;

    [Header("Exp Values per Orb Type")]
    [SerializeField] float _lightExp = 5f;
    [SerializeField] float _mediumExp = 20f;
    [SerializeField] float _heavyExp = 60f;

    readonly Dictionary<ExpOrbType, Stack<ExpOrb>> _pools = new();
    readonly Dictionary<ExpOrbType, ExpOrb> _prefabMap = new();
    readonly Dictionary<ExpOrbType, float> _expMap = new();

    Transform _player;
    PlayerStatsManager _stats;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _prefabMap[ExpOrbType.Light] = _lightPrefab;
        _prefabMap[ExpOrbType.Medium] = _mediumPrefab;
        _prefabMap[ExpOrbType.Heavy] = _heavyPrefab;

        _expMap[ExpOrbType.Light] = _lightExp;
        _expMap[ExpOrbType.Medium] = _mediumExp;
        _expMap[ExpOrbType.Heavy] = _heavyExp;

        Prewarm(ExpOrbType.Light, _lightPoolSize);
        Prewarm(ExpOrbType.Medium, _mediumPoolSize);
        Prewarm(ExpOrbType.Heavy, _heavyPoolSize);
    }

    void Start()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
            _player = playerObj.transform;
        else
            Debug.LogError("[ExpOrbPool] No GameObject tagged 'Player' found.");

        _stats = FindObjectOfType<PlayerStatsManager>();
        if (_stats == null)
            Debug.LogError("[ExpOrbPool] PlayerStatsManager not found in scene.");
    }

    public void Spawn(ExpOrbType type, Vector3 position)
    {
        ExpOrb orb = GetOrCreate(type);
        orb.orbType = type;
        orb.expAmount = _expMap[type];
        orb.transform.position = position;
        orb.gameObject.SetActive(true);
        orb.OnSpawn(_player, _stats);
    }

    public void Return(ExpOrb orb)
    {
        orb.gameObject.SetActive(false);
        orb.transform.SetParent(transform);
        _pools[orb.orbType].Push(orb);
    }

    void Prewarm(ExpOrbType type, int count)
    {
        _pools[type] = new Stack<ExpOrb>(count);
        for (int i = 0; i < count; i++)
            _pools[type].Push(CreateOrb(type));
    }

    ExpOrb GetOrCreate(ExpOrbType type)
    {
        if (_pools[type].Count > 0) return _pools[type].Pop();
        Debug.LogWarning($"[ExpOrbPool] {type} pool exhausted — growing.");
        return CreateOrb(type);
    }

    ExpOrb CreateOrb(ExpOrbType type)
    {
        ExpOrb orb = Instantiate(_prefabMap[type], transform);
        orb.orbType = type;
        orb.gameObject.SetActive(false);
        return orb;
    }
}