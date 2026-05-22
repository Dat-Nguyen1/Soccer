using UnityEngine;

public class Weapon : MonoBehaviour
{
    [Header("Settings")]
    public float range = 50f;
    public float fireRate = 2f;
    public LayerMask targetLayer;

    [Header("Rotation")]
    public Transform rotatePart;

    //[Header("Tracer")]
    //public BulletTracer tracerPrefab;

    private float fireTimer;

    void Update()
    {
        fireTimer -= Time.deltaTime;

        if (fireTimer <= 0f)
        {
            Transform target = FindNearestTarget();

            if (target != null)
            {
                TryFire(target);
                fireTimer = 1f / fireRate;
            }
        }
    }

    void TryFire(Transform target)
    {
        // 🔥 INSTANT ROTATE HERE (ONLY HERE)
        if (rotatePart != null)
        {
            Vector3 dir = target.position - rotatePart.position;
            dir.y = 0f;

            if (dir != Vector3.zero)
                rotatePart.rotation = Quaternion.LookRotation(dir);
        }

        Vector3 start = transform.position;
        Vector3 direction = (target.position - start).normalized;

        RaycastHit hit;
        Vector3 endPoint;

        if (Physics.Raycast(start, direction, out hit, range, targetLayer))
        {
            endPoint = hit.point;
            Debug.DrawLine(start, hit.point, Color.red, 0.2f);
        }
        else
        {
            endPoint = start + direction * range;
            Debug.DrawLine(start, endPoint, Color.yellow, 0.2f);
        }

        SpawnTracer(start, endPoint);
    }

    void SpawnTracer(Vector3 start, Vector3 end)
    {
        //if (tracerPrefab == null) return;

        //BulletTracer tracer = Instantiate(tracerPrefab, start, Quaternion.identity);
        //tracer.Init(start, end);
    }

    Transform FindNearestTarget()
    {
        Collider[] targets = Physics.OverlapSphere(transform.position, range, targetLayer);

        float closestDist = Mathf.Infinity;
        Transform closest = null;

        foreach (var t in targets)
        {
            float dist = (t.transform.position - transform.position).sqrMagnitude;

            if (dist < closestDist)
            {
                closestDist = dist;
                closest = t.transform;
            }
        }

        return closest;
    }
}