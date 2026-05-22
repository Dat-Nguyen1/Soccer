using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public PlayerMovement movement;
    public PlayerInput input;

    BodyController _legs;
    bool _initialized;
    bool _wasPlaying = true;

    void Awake() => _legs = GetComponent<BodyController>();
    void Start() => Initialize();

    void Initialize()
    {
        input?.Initialize();
        movement?.Initialize(input);
        _initialized = true;
        Debug.Log("[PlayerController] Spider mech initialized.");
    }

    void Update()
    {
        if (!_initialized) return;

        bool isPlaying = GameManager.Instance == null || GameManager.Instance.IsPlaying;
        if (!isPlaying)
        {
            if (_wasPlaying) movement?.StopImmediately();
            _wasPlaying = false;
            return;
        }

        _wasPlaying = true;
        movement?.Tick(Time.deltaTime);
    }

    void OnDestroy() => input?.Uninitialize();

    public void UpgradeLeg()
    {
        if (!_initialized) return;

        for (int i = 0; i < _legs.legs.Length; i++)
        {
            if (!_legs.legs[i].active)   // now reads from LegEntry.active
            {
                _legs.SetLegActive(i, true);
                break;
            }
        }
    }
}