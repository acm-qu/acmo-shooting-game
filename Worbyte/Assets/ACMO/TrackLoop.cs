using UnityEngine;

// Moves copies of one cleat around a rounded-triangle loop.
// The loop is defined by three corner markers (placed at the three hub centers)
// and a radius (how far the cleats sit from the hub centers).
public class TrackLoop : MonoBehaviour
{
    [Header("Setup")]
    public GameObject cleatTemplate;          // the single cleat (File B) from the Hierarchy
    public Transform corner1, corner2, corner3; // empty markers placed at the 3 hub centers
    public int cleatCount = 36;
    public float radius = 0.1f;               // distance from hub centers out to the cleats

    [Header("Motion")]
    public float speed = 0f;                  // distance per second; negative = reverse

    [Header("Fixes (only if cleats look wrong)")]
    public Vector3 rotationOffset = Vector3.zero; // try 90, -90 or 180 on one axis

    Transform[] cleats;
    float distance;

    // loop data, rebuilt every frame so you can tweak values while playing
    Vector3[] p = new Vector3[3];   // corner positions
    Vector3[] d = new Vector3[3];   // direction of each straight edge
    Vector3[] o = new Vector3[3];   // outward direction of each straight edge
    float[] len = new float[3];     // length of each straight edge
    float[] arc = new float[3];     // length of the rounded arc after each edge
    Vector3 n;                      // normal of the plane the loop lies in
    float total;                    // total loop length

    void Start()
    {
        cleats = new Transform[cleatCount];
        for (int i = 0; i < cleatCount; i++)
        {
            GameObject c = Instantiate(cleatTemplate, transform);
            c.SetActive(true);
            cleats[i] = c.transform;
        }
        cleatTemplate.SetActive(false); // hide the original, only copies show
    }

    void Update()
    {
        radius = Mathf.Max(radius, 0.0001f);
        Rebuild();

        distance += speed * Time.deltaTime;
        float spacing = total / cleatCount;

        for (int i = 0; i < cleatCount; i++)
        {
            Evaluate(distance + i * spacing, out Vector3 pos, out Vector3 tangent, out Vector3 outward);
            cleats[i].localPosition = pos;
            cleats[i].localRotation = Quaternion.LookRotation(tangent, outward) * Quaternion.Euler(rotationOffset);
        }
    }

    void Rebuild()
    {
        p[0] = transform.InverseTransformPoint(corner1.position);
        p[1] = transform.InverseTransformPoint(corner2.position);
        p[2] = transform.InverseTransformPoint(corner3.position);

        n = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;

        for (int i = 0; i < 3; i++)
        {
            Vector3 e = p[(i + 1) % 3] - p[i];
            len[i] = e.magnitude;
            d[i] = e / len[i];
            o[i] = Vector3.Cross(d[i], n);
        }

        total = 0f;
        for (int i = 0; i < 3; i++)
        {
            float ang = Vector3.SignedAngle(o[i], o[(i + 1) % 3], n);
            if (ang < 0f) ang += 360f;
            arc[i] = ang * Mathf.Deg2Rad * radius;
            total += len[i] + arc[i];
        }
    }

    void Evaluate(float s, out Vector3 pos, out Vector3 tangent, out Vector3 outward)
    {
        s = Mathf.Repeat(s, total);
        for (int i = 0; i < 3; i++)
        {
            if (s < len[i])
            {
                outward = o[i];
                tangent = d[i];
                pos = p[i] + o[i] * radius + d[i] * s;
                return;
            }
            s -= len[i];

            if (s < arc[i])
            {
                float angle = s / radius; // radians
                outward = Quaternion.AngleAxis(angle * Mathf.Rad2Deg, n) * o[i];
                tangent = Vector3.Cross(n, outward);
                pos = p[(i + 1) % 3] + outward * radius;
                return;
            }
            s -= arc[i];
        }
        outward = o[0];
        tangent = d[0];
        pos = p[0] + o[0] * radius;
    }
}
