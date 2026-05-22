using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// Bullet — instant hitscan for the rifle turret
// ─────────────────────────────────────────────────────────────────────────────
public class Bullet : BulletBase
{
    [Header("Hitscan Settings")]
    public float range = 50f;

   
    private Vector3 direction;

    /// <summary>Call this immediately after Instantiate.</summary>
    public void InitBullet(IBulletOwner owner, Vector3 dir, float weaponRange)
    {
        base.Init(owner);
        direction = dir.normalized;
        range = weaponRange;
        
        FireRaycast();
        // Hitscan resolves immediately — no per-frame movement needed
        Destroy(gameObject, 0.3f);
    }

    private void FireRaycast()
    {
        Vector3 start = transform.position;
        Vector3 end;

        if (Physics.Raycast(start, direction, out RaycastHit hit, range, targetLayer))
        {
            end = hit.point;
            OnHit(hit.collider);
            Debug.DrawLine(start, end, Color.red, 0.2f);
        }
        else
        {
            end = start + direction * range;
            Debug.DrawLine(start, end, Color.yellow, 0.2f);
        }

        
    }

    // Already resolved on init — nothing to move
    protected override void Move() { }
}


