// DartProjectile.cs
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class DartProjectile : MonoBehaviour
{
    private Rigidbody2D rb;
    private ProjectilePool pool;
    private LayerMask hitLayers;
    private LayerMask damageLayers;
    private float lifetime;
    private float age;
    private bool launched;

    private void Awake() => rb = GetComponent<Rigidbody2D>();

    public void Launch(Vector2 direction, float speed, float lifetime,
                       LayerMask hitLayers, LayerMask damageLayers,
                       ProjectilePool pool)
    {
        this.pool = pool;
        this.hitLayers = hitLayers;
        this.damageLayers = damageLayers;
        this.lifetime = lifetime;
        age = 0f;
        launched = true;

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.linearVelocity = direction.normalized * speed;
        rb.angularVelocity = 0f;
    }

    private void Update()
    {
        if (!launched) return;
        if (TimeStopController.Instance != null && TimeStopController.Instance.IsFrozen) return;

        age += Time.deltaTime;
        if (age >= lifetime)
            ReturnToPool();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!launched) return;
        Debug.Log($"Hit: {collision.gameObject.name}");
        int layer = collision.gameObject.layer;

        if (IsInLayerMask(layer, damageLayers))
        {
            bool isFrozen = TimeStopController.Instance != null && TimeStopController.Instance.IsFrozen;
            if (isFrozen) return; // frozen — dart stays, player safe

            collision.gameObject.GetComponentInParent<IDamageable>()?.InstantKill();
            ReturnToPool();
            return;
        }

        if (IsInLayerMask(layer, hitLayers))
        {
            ReturnToPool();
        }
    }

    private void ReturnToPool()
    {
        launched = false;
        rb.linearVelocity = Vector2.zero;

        if (pool != null)
            pool.Return(gameObject);
        else
            Destroy(gameObject);
    }

    private void OnDisable()
    {
        launched = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    private static bool IsInLayerMask(int layer, LayerMask mask) =>
        (mask.value & (1 << layer)) != 0;
}