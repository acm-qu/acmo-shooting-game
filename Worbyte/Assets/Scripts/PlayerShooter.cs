using UnityEngine;
using UnityEngine.InputSystem;

// Mouse: aims the head, up to 90 degrees either side of the body's front (180 in total).
// Left click: fires an instant beam from the screen that kills the first bug it hits.
[RequireComponent(typeof(TankDrive), typeof(LineRenderer))]
public class PlayerShooter : MonoBehaviour
{
    const float MaxAimAngle = 90f;

    [SerializeField] private float cooldown = 0.25f;      // seconds between shots
    [SerializeField] private float range = 20f;
    [SerializeField] private float muzzleHeight = 0.64f;  // middle of the screen, above the robot's base
    [SerializeField] private float muzzleForward = 0.15f; // from the robot's middle to the screen
    [SerializeField] private float beamTime = 0.08f;      // seconds the beam stays visible

    // Bugs are shorter than the screen, so the shot sweeps from this height up to the muzzle.
    // High enough to pass over the floor and the spawn vents.
    const float LowestHitHeight = 0.3f;
    const float HitRadius = 0.1f;

    private TankDrive drive;
    private LineRenderer beam;
    private float beamOffTime;
    private float nextShotTime;

    private void Awake()
    {
        drive = GetComponent<TankDrive>();
        beam = GetComponent<LineRenderer>();
        beam.enabled = false;
    }

    private void Update()
    {
        if (beam.enabled && Time.time >= beamOffTime) beam.enabled = false;

        Mouse mouse = Mouse.current;
        if (mouse == null || Time.timeScale == 0f) return; // the game over screen freezes time

        Aim(mouse.position.ReadValue());
        if (mouse.leftButton.wasPressedThisFrame && Time.time >= nextShotTime) Shoot();
    }

    private void Aim(Vector2 mousePosition)
    {
        Ray ray = Camera.main.ScreenPointToRay(mousePosition);
        if (!new Plane(Vector3.up, transform.position).Raycast(ray, out float distance)) return;

        Vector3 toMouse = ray.GetPoint(distance) - transform.position;
        toMouse.y = 0f;
        Vector3 front = transform.TransformDirection(drive.forwardDirection);
        drive.aimAngle = Mathf.Clamp(Vector3.SignedAngle(front, toMouse, Vector3.up), -MaxAimAngle, MaxAimAngle);
    }

    private void Shoot()
    {
        nextShotTime = Time.time + cooldown;

        Vector3 front = transform.TransformDirection(drive.forwardDirection.normalized);
        Vector3 direction = Quaternion.AngleAxis(drive.aimAngle, Vector3.up) * front;
        Vector3 low = transform.position + Vector3.up * LowestHitHeight;
        Vector3 high = transform.position + Vector3.up * muzzleHeight;
        Vector3 end = high + direction * range;

        // bug colliders are triggers, so they have to be included
        if (Physics.CapsuleCast(low, high, HitRadius, direction, out RaycastHit hit, range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        {
            end = hit.point;
            var bug = hit.collider.GetComponentInParent<BugChaser>();
            if (bug != null) Destroy(bug.gameObject);
        }

        beam.SetPosition(0, high + direction * muzzleForward);
        beam.SetPosition(1, end);
        beam.enabled = true;
        beamOffTime = Time.time + beamTime;
    }
}
