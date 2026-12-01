using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Up/Down arrows: drive forward/backward.
// Left/Right arrows: rotate the robot around its own vertical (Y) axis.
// Also sets the speed of each TrackLoop so the cleats run while the robot moves.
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
    public Transform rotationCenter;        // optional: empty object at the robot's middle, so he spins in place

    void Update()
    {
        float forward = 0f;
        float turn = 0f;

#if ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (k.upArrowKey.isPressed) forward += 1f;
            if (k.downArrowKey.isPressed) forward -= 1f;
            if (k.rightArrowKey.isPressed) turn += 1f;
            if (k.leftArrowKey.isPressed) turn -= 1f;
        }
#else
        if (Input.GetKey(KeyCode.UpArrow)) forward += 1f;
        if (Input.GetKey(KeyCode.DownArrow)) forward -= 1f;
        if (Input.GetKey(KeyCode.RightArrow)) turn += 1f;
        if (Input.GetKey(KeyCode.LeftArrow)) turn -= 1f;
#endif

        // drive forward / backward along the robot's front direction
        Vector3 dir = transform.TransformDirection(forwardDirection.normalized);
        transform.position += dir * forward * moveSpeed * Time.deltaTime;

        // rotate around the robot's own Y axis (around the center point if one is set)
        Vector3 center = rotationCenter != null ? rotationCenter.position : transform.position;
        transform.RotateAround(center, transform.up, turn * turnSpeed * Time.deltaTime);

        // each track runs at its own speed: turning right makes the left track faster
        float left = Mathf.Clamp(forward + turn, -1f, 1f) * moveSpeed;
        float right = Mathf.Clamp(forward - turn, -1f, 1f) * moveSpeed;

        if (leftTrack != null) leftTrack.speed = invertLeftTrack ? -left : left;
        if (rightTrack != null) rightTrack.speed = invertRightTrack ? -right : right;
    }
}