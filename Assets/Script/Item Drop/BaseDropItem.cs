using UnityEngine;

public abstract class BaseDropItem : MonoBehaviour
{
    [HideInInspector] public string itemId;

    [Header("Idle Bob")]
    [SerializeField] protected float bobHeight = 0.2f;
    [SerializeField] protected float bobSpeed = 2f;
    [SerializeField] protected float rotateSpeed = 90f;

    protected Transform Player { get; private set; }
    public bool IsAttracted { get; private set; }

    float _bobOffset;
    Vector3 _spawnPos;
    float _ejectTimer;
    Vector3 _ejectVelocity;

    public virtual void OnSpawn(Transform player)
    {
        Player = player;
        IsAttracted = false;
        _ejectTimer = 0f;
        _ejectVelocity = Vector3.zero;
        _spawnPos = transform.position;
        _bobOffset = Random.Range(0f, Mathf.PI * 2f);
        OnSpawnSetup();
    }

    protected virtual void OnSpawnSetup() { }

    protected void ReturnToPool() => ItemDropManager.Instance.Return(this);

    public void EjectThenAttract(Vector3 ejectVelocity, float ejectDuration)
    {
        _ejectVelocity = ejectVelocity;
        _ejectTimer = ejectDuration;
        _spawnPos = transform.position;
    }

    public void Attract()
    {
        if (_ejectTimer > 0f) return;
        IsAttracted = true;
    }

    protected virtual void Update()
    {
        if (_ejectTimer > 0f)
        {
            _ejectTimer -= Time.deltaTime;
            transform.position += _ejectVelocity * Time.deltaTime;
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);

            if (_ejectTimer <= 0f)
                IsAttracted = true;
        }
        else if (IsAttracted)
        {
            FlyToPlayer();
        }
        else
        {
            BobAndSpin();
        }
    }

    protected virtual void BobAndSpin()
    {
        float y = _spawnPos.y + Mathf.Sin(Time.time * bobSpeed + _bobOffset) * bobHeight;
        transform.position = new Vector3(_spawnPos.x, y, _spawnPos.z);
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
    }

    protected virtual void FlyToPlayer()
    {
        if (PlayerPickupStats.Instance == null) return;

        // Fly toward the player root, not the MagnetZone child
        Transform target = PlayerPickupStats.Instance.PlayerTransform;
        float dist = Vector3.Distance(transform.position, target.position);
        float speed = PlayerPickupStats.Instance.AttractBaseSpeed
                    + (1f / Mathf.Max(dist, 0.1f)) * PlayerPickupStats.Instance.AttractAccel;

        transform.position = Vector3.MoveTowards(
            transform.position, target.position, speed * Time.deltaTime);
        transform.Rotate(Vector3.up, rotateSpeed * 3f * Time.deltaTime, Space.World);

        if (dist <= PlayerPickupStats.Instance.CollectRadius)
            OnCollected();
    }

    protected abstract void OnCollected();
}