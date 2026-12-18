using UnityEngine;
using UnityEngine.InputSystem;

// Mouse: aims the head at a point on the floor, up to 90 degrees either side of the body's front (180 in total).
// Left click: fires a beam from the face to that point. It stops early at the first bug or obstacle; bugs die.
[DefaultExecutionOrder(-1)] // before TankDrive, so the head turns in the same frame
[RequireComponent(typeof(TankDrive))]
public class PlayerShooter : MonoBehaviour
{
    const float MaxAimAngle = 90f;

    [SerializeField] private PlasmaBeam beam;
    [SerializeField] private float cooldown = 0.25f; // seconds between shots
    [SerializeField] private float minRange = 0.8f;  // keeps the beam off the robot's own body
    [SerializeField] private float maxRange = 20f;
    [SerializeField] private float pivotHeight = 0.1f; // how far the robot's pivot sits above the floor

    // Bugs are shorter than the face, so the shot sweeps from this height up to the face.
    // High enough to pass over the floor and the spawn vents.
    const float LowestHitHeight = 0.3f;
    const float HitRadius = 0.1f;

    private TankDrive drive;
    private float aimDistance;
    private float nextShotTime;

    private Vector3 FloorPosition => transform.position + Vector3.down * pivotHeight;

    private void Awake()
    {
        drive = GetComponent<TankDrive>();
        aimDistance = minRange;
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || Time.timeScale == 0f) return; // the game over screen freezes time

        Aim(mouse.position.ReadValue());
        if (mouse.leftButton.wasPressedThisFrame && Time.time >= nextShotTime) Shoot();
    }

    private void Aim(Vector2 mousePosition)
    {
        Ray ray = Camera.main.ScreenPointToRay(mousePosition);
        if (!new Plane(Vector3.up, FloorPosition).Raycast(ray, out float distance)) return;

        Vector3 toMouse = ray.GetPoint(distance) - FloorPosition;
        Vector3 front = transform.TransformDirection(drive.forwardDirection);
        drive.aimAngle = Mathf.Clamp(Vector3.SignedAngle(front, toMouse, Vector3.up), -MaxAimAngle, MaxAimAngle);
        aimDistance = Mathf.Clamp(toMouse.magnitude, minRange, maxRange);
    }

    private void Shoot()
    {
        nextShotTime = Time.time + cooldown;
        drive.SnapHeadToAim(); // so the beam always leaves from the front of the face

        Vector3 front = transform.TransformDirection(drive.forwardDirection.normalized);
        Vector3 direction = Quaternion.AngleAxis(drive.aimAngle, Vector3.up) * front;
        Vector3 floor = FloorPosition;
        Vector3 end = floor + direction * aimDistance;

        Vector3 low = floor + Vector3.up * LowestHitHeight;
        Vector3 high = floor;
        high.y = beam.MuzzlePosition.y;

        // bug colliders are triggers, so they have to be included
        if (Physics.CapsuleCast(low, high, HitRadius, direction, out RaycastHit hit, aimDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        {
            end = hit.point;
            var bug = hit.collider.GetComponentInParent<BugChaser>();
            if (bug != null) Destroy(bug.gameObject);
        }

        beam.Fire(end);
    }
}
