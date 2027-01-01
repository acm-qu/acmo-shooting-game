using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// W/S or Up/Down arrows: drive forward/backward.
// A/D or Left/Right arrows: rotate the robot around its own vertical (Y) axis.
// Each track's speed follows the keys through an overdamped spring (smooth, no overshoot);
// the body's motion comes from the two track speeds, like a real tank.
// The head lags behind the body's turning through an underdamped spring (overshoots, then settles).
public class TankDrive : MonoBehaviour
{
    [Header("Tracks")]
    public TrackLoop leftTrack;
    public TrackLoop rightTrack;
    public bool invertLeftTrack = false;    // tick if the left cleats run the wrong way
    public bool invertRightTrack = false;   // tick if the right cleats run the wrong way

    [Header("Movement")]
    public float moveSpeed = 2f;            // units per second
    public float turnSpeed = 90f;           // degrees per second
    public Vector3 forwardDirection = Vector3.forward; // which local axis is the robot's front

    [Header("Track spring (overdamped)")]
    public float trackFrequency = 12f;      // rad/s: higher = reaches full speed sooner
    [Range(1.01f, 4f)] public float trackDamping = 1.3f;

    [Header("Head spring (underdamped)")]
    // names of the head meshes inside the body model; they turn together around their shared center
    public string[] headParts = { "ACMO_Body.051", "ACMO_Body.036" };
    public float headFrequency = 14f;       // rad/s: higher = faster wobble
    [Range(0.05f, 0.99f)] public float headDamping = 0.35f; // lower = more wobble

    [System.NonSerialized] public float aimAngle; // where the head should point, in degrees from the body's front

    Spring left, right, headYaw;
    float bodyYaw;                          // total degrees turned, unwrapped so the head spring never jumps at 360

    Transform[] head;
    Vector3[] headRestPos, headPivot;       // in each part's parent space
    Quaternion[] headRestRot;

    CharacterController controller;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        var found = new System.Collections.Generic.List<Transform>();
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (System.Array.IndexOf(headParts, t.name) >= 0) found.Add(t);
        if (found.Count != headParts.Length)
            Debug.LogWarning($"TankDrive: found {found.Count} of {headParts.Length} head parts", this);
        head = found.ToArray();
        if (head.Length == 0) return;

        // shared vertical axis through the middle of the head, so the parts never split apart
        Bounds b = new Bounds(head[0].position, Vector3.zero);
        foreach (Transform t in head)
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);

        headRestPos = new Vector3[head.Length];
        headRestRot = new Quaternion[head.Length];
        headPivot = new Vector3[head.Length];
        for (int i = 0; i < head.Length; i++)
        {
            headRestPos[i] = head[i].localPosition;
            headRestRot[i] = head[i].localRotation;
            headPivot[i] = head[i].parent.InverseTransformPoint(b.center);
        }
    }

    // Skips the head's spring, for when it has to face the aim right now
    public void SnapHeadToAim()
    {
        headYaw.x = bodyYaw + aimAngle;
        headYaw.v = 0f;
    }

    void Update()
    {
        float forward = 0f;
        float turn = 0f;

#if ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (k.upArrowKey.isPressed || k.wKey.isPressed) forward += 1f;
            if (k.downArrowKey.isPressed || k.sKey.isPressed) forward -= 1f;
            if (k.rightArrowKey.isPressed || k.dKey.isPressed) turn += 1f;
            if (k.leftArrowKey.isPressed || k.aKey.isPressed) turn -= 1f;
        }
#else
        if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) forward += 1f;
        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) forward -= 1f;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) turn += 1f;
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) turn -= 1f;
#endif

        float dt = Time.deltaTime;

        // turning right makes the left track faster
        left.Step(forward + turn, trackFrequency, trackDamping, dt);
        right.Step(forward - turn, trackFrequency, trackDamping, dt);

        // body motion from the smoothed tracks: average = drive, difference = turn
        float drive = (left.x + right.x) * 0.5f;
        float spin = (left.x - right.x) * 0.5f;

        Vector3 dir = transform.TransformDirection(forwardDirection.normalized);
        Vector3 move = dir * drive * moveSpeed * dt;
        if (controller != null)
            controller.Move(move);          // stops at walls and obstacles
        else
            transform.position += move;     // no CharacterController: passes through everything

        float turnDegrees = spin * turnSpeed * dt;
        transform.Rotate(0f, turnDegrees, 0f); // the prefab's pivot is the robot's middle, so it spins in place
        bodyYaw += turnDegrees;

        float l = Mathf.Clamp(left.x, -1f, 1f) * moveSpeed;
        float r = Mathf.Clamp(right.x, -1f, 1f) * moveSpeed;
        if (leftTrack != null) leftTrack.speed = invertLeftTrack ? -l : l;
        if (rightTrack != null) rightTrack.speed = invertRightTrack ? -r : r;

        if (head.Length > 0)
        {
            // the head's own heading chases the body's heading plus the aim; the gap is applied as a twist around the head's center
            headYaw.Step(bodyYaw + aimAngle, headFrequency, headDamping, dt);
            float lag = headYaw.x - bodyYaw;
            for (int i = 0; i < head.Length; i++)
            {
                Quaternion q = Quaternion.AngleAxis(lag, head[i].parent.InverseTransformDirection(transform.up));
                head[i].localPosition = headPivot[i] + q * (headRestPos[i] - headPivot[i]);
                head[i].localRotation = q * headRestRot[i];
            }
        }
    }
}
