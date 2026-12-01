using UnityEngine;

// Camera that follows the target's position only. It never rotates.
// Place the camera where you want it in the Scene view, then press Play:
// it keeps that same distance and angle from the robot.
// Put this on the Main Camera.
public class CameraFollow : MonoBehaviour
{
    public Transform target;          // drag the Robot (or its Center object) here
    public float smoothness = 6f;     // higher = snappier, lower = floatier

    Vector3 offset;
    Quaternion fixedRotation;

    void Start()
    {
        if (target != null) offset = transform.position - target.position;
        fixedRotation = transform.rotation;   // remember the starting view direction
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 wantedPosition = target.position + offset;
        float t = 1f - Mathf.Exp(-smoothness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, wantedPosition, t);

        // lock the rotation in world space every frame, even if the camera is inside the robot
        transform.rotation = fixedRotation;
    }
}
