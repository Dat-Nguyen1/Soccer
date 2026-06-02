using UnityEngine;

public class DartTrap : TrapBase
{
    [Header("Dart Trap")]
    [SerializeField] private GameObject dartPrefab;
    [SerializeField] private Transform spawnPoint;

    [SerializeField]
    private Vector2 fireDirection = Vector2.right;

    [SerializeField] private float dartSpeed = 12f;
    [SerializeField] private float dartLifetime = 4f;
    [SerializeField] private int poolSize = 8;

    [SerializeField] private LayerMask hitLayers;
    [SerializeField] private LayerMask damageLayers;

    [SerializeField] private bool autoFaceDirection = true;

    private ProjectilePool pool;
    private Vector2 normalizedDirection;

    protected override void Start()
    {
        base.Start();

        if (dartPrefab == null)
        {
            Debug.LogError($"[DartTrap] Missing Dart Prefab on '{name}'", this);
            enabled = false;
            return;
        }

        spawnPoint ??= transform;

        normalizedDirection =
            fireDirection.sqrMagnitude > 0.001f
            ? fireDirection.normalized
            : Vector2.right;

        pool = new ProjectilePool(dartPrefab, transform, poolSize);

        if (autoFaceDirection)
            transform.rotation = DirToRotation(normalizedDirection);
    }

    protected override void Fire()
    {
        GameObject dart = pool.Get();

        Transform dartTransform = dart.transform;
        dartTransform.SetPositionAndRotation(
            spawnPoint.position,
            DirToRotation(normalizedDirection)
        );

        if (!dart.TryGetComponent(out DartProjectile projectile))
        {
            Debug.LogError(
                $"[DartTrap] '{dartPrefab.name}' is missing DartProjectile component.",
                this);

            pool.Return(dart);
            return;
        }

        projectile.Launch(
            normalizedDirection,
            dartSpeed,
            dartLifetime,
            hitLayers,
            damageLayers,
            pool);
    }

    private static Quaternion DirToRotation(Vector2 dir)
    {
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        return Quaternion.Euler(0f, 0f, angle);
    }

#if UNITY_EDITOR
    protected override void OnDrawGizmosSelected()
    {
        Vector2 dir =
            fireDirection.sqrMagnitude > 0.001f
            ? fireDirection.normalized
            : Vector2.right;

        Vector3 origin =
            spawnPoint != null
            ? spawnPoint.position
            : transform.position;

        Gizmos.color = Color.red;
        Gizmos.DrawRay(origin, dir * 3f);

        Vector3 tip = origin + (Vector3)(dir * 3f);

        Gizmos.DrawLine(
            tip,
            tip + (Vector3)(Quaternion.Euler(0, 0, 150) * dir) * 0.4f);

        Gizmos.DrawLine(
            tip,
            tip + (Vector3)(Quaternion.Euler(0, 0, -150) * dir) * 0.4f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(origin, 0.12f);
    }
#endif
}