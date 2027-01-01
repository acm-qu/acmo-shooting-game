using UnityEngine;

public class BugChaser : MonoBehaviour, ISpeedScalable
{
    [SerializeField] private Transform target;
    [SerializeField] private float speed = 2f;
    [SerializeField] private bool destroyOnHit = true;

    private PlayerHealth targetHealth;
    private float speedMultiplier = 1f;

    // The sphere used to feel for walls: as wide as the bug, and high enough to clear the floor and the spawn vents
    const float BodyRadius = 0.5f;
    const float BodyHeight = 0.65f;
    const float WallGap = 0.1f;

    private Vector3 wallNormal;  // points away from the wall it is following, zero = heading straight for the target
    private Vector3 wallStart;   // where it ran into that wall
    private float wallSide;      // which way it is going around: 1 or -1

    // Called by EnemySpawner when the bug spawns
    public void SetSpeedMultiplier(float multiplier)
    {
        speedMultiplier = multiplier;
    }

    private void Start()
    {
        if (target == null)
        {
            var found = FindFirstObjectByType<PlayerHealth>();
            if (found != null) target = found.transform;
        }
        if (target != null) targetHealth = target.GetComponentInParent<PlayerHealth>();
    }

    private void Update()
    {
        if (target == null || (targetHealth != null && targetHealth.IsDead)) return;

        Vector3 dir = target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;

        float step = speed * speedMultiplier * Time.deltaTime;
        Vector3 heading = Steer(dir, step);
        if (heading == Vector3.zero) return;

        transform.rotation = Quaternion.LookRotation(heading);
        transform.position += heading * step;
    }

    // Straight to the target. If a wall is in the way, follow it until the way is open
    // and the target is closer than it was from where the bug ran into the wall.
    private Vector3 Steer(Vector3 toTarget, float step)
    {
        Vector3 straight = toTarget.normalized;
        bool blocked = HitsWall(straight, step + WallGap, out Vector3 normal);

        if (wallNormal == Vector3.zero)
        {
            if (!blocked) return straight;
            wallNormal = normal;
            wallStart = transform.position;
            wallSide = Vector3.Dot(Vector3.Cross(Vector3.up, normal), straight) >= 0f ? 1f : -1f;
        }
        else if (!blocked)
        {
            Vector3 fromStart = target.position - wallStart;
            fromStart.y = 0f;
            if (toTarget.magnitude < fromStart.magnitude - WallGap)
            {
                wallNormal = Vector3.zero;
                return straight;
            }
        }

        // the wall is gone, e.g. its chunk was removed
        if (!HitsWall(-wallNormal, step + BodyRadius * transform.localScale.x, out normal))
        {
            wallNormal = Vector3.zero;
            return blocked ? Vector3.zero : straight;
        }

        // a few tries, because following one wall can lead into another
        for (int i = 0; i < 3; i++)
        {
            wallNormal = normal;
            Vector3 along = Vector3.Cross(Vector3.up, wallNormal) * wallSide;
            if (!HitsWall(along, step + WallGap, out normal)) return along;
        }
        return Vector3.zero;
    }

    private bool HitsWall(Vector3 direction, float distance, out Vector3 normal)
    {
        normal = Vector3.zero;
        float size = transform.localScale.x; // Parse and Clear bugs are bigger
        Vector3 body = transform.position + Vector3.up * (BodyHeight * size);
        if (!Physics.SphereCast(body, BodyRadius * size, direction, out RaycastHit hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
        if (hit.collider.GetComponentInParent<PlayerHealth>() != null) return false;

        normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
        return normal != Vector3.zero;
    }

    private void OnTriggerEnter(Collider other)
    {
        var health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        health.TakeDamage(1);
        if (destroyOnHit) Destroy(gameObject);
    }
}