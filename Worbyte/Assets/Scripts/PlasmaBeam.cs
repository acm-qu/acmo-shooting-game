using UnityEngine;

// Plasma beam visual: a white core and a cyan glow, wrapped in jagged strands that crackle while it is visible.
// Throws cubes and a little smoke where it lands.
public class PlasmaBeam : MonoBehaviour
{
    [SerializeField] private Transform muzzle; // on the face, so the beam follows the head
    [SerializeField] private LineRenderer core;
    [SerializeField] private LineRenderer glow;
    [SerializeField] private LineRenderer[] strands;
    [SerializeField] private ParticleSystem cubes;
    [SerializeField] private ParticleSystem smoke;

    [Header("Beam")]
    [SerializeField] private float duration = 0.25f;       // seconds the beam stays visible
    [SerializeField] private float travelTime = 0.05f;     // seconds to reach the target
    [SerializeField] private float crackleInterval = 0.04f; // seconds between new strand shapes
    [SerializeField] private float strandSpread = 0.18f;   // how far strands stray from the core
    [SerializeField] private float segmentLength = 0.45f;

    [Header("Impact")]
    [SerializeField] private int cubeCount = 14;
    [SerializeField] private int smokeCount = 8;

    private Vector3 end;
    private float age;
    private float nextCrackle;
    private bool landed;

    public Vector3 MuzzlePosition => muzzle.position;

    private void Awake()
    {
        age = duration;
        Show(false);
    }

    public void Fire(Vector3 target)
    {
        end = target;
        age = 0f;
        nextCrackle = 0f;
        landed = false;
        Show(true);
    }

    // After TankDrive has turned the head, so the beam never lags behind the face
    private void LateUpdate()
    {
        if (age >= duration) return;

        float reach = Mathf.Clamp01(age / travelTime);
        Vector3 start = muzzle.position;
        Vector3 tip = Vector3.Lerp(start, end, reach);
        SetEnds(core, start, tip);
        SetEnds(glow, start, tip);

        if (age >= nextCrackle)
        {
            nextCrackle = age + crackleInterval;
            for (int i = 0; i < strands.Length; i++) ShapeStrand(strands[i], i, start, tip);
        }

        // flickers, then thins out to nothing
        float fade = 1f - Mathf.Pow(age / duration, 3f);
        core.widthMultiplier = glow.widthMultiplier = fade * Random.Range(0.8f, 1.2f);
        foreach (LineRenderer strand in strands) strand.widthMultiplier = fade;

        if (reach >= 1f && !landed) Land();

        age += Time.deltaTime;
        if (age >= duration)
        {
            if (!landed) Land(); // a slow frame can skip straight past the end
            Show(false);
        }
    }

    private void Land()
    {
        landed = true;
        cubes.transform.position = smoke.transform.position = end;
        cubes.Emit(cubeCount);
        smoke.Emit(smokeCount);
    }

    private static void SetEnds(LineRenderer line, Vector3 start, Vector3 tip)
    {
        line.SetPosition(0, start);
        line.SetPosition(1, tip);
    }

    // Zigzags from one side of the core to the other; neighbouring strands take opposite sides, so they cross
    private void ShapeStrand(LineRenderer strand, int index, Vector3 start, Vector3 tip)
    {
        Vector3 along = tip - start;
        Vector3 side = Vector3.Cross(Vector3.up, along).normalized;
        Vector3 up = Vector3.Cross(along, side).normalized;

        int points = Mathf.Max(4, Mathf.CeilToInt(along.magnitude / segmentLength) + 1);
        strand.positionCount = points;
        for (int i = 0; i < points; i++)
        {
            Vector3 p = start + along * (i / (points - 1f));
            if (i > 0 && i < points - 1)
            {
                float sign = (i + index) % 2 == 0 ? 1f : -1f;
                p += (side * (sign * Random.Range(0.4f, 1f)) + up * Random.Range(-0.6f, 0.6f)) * strandSpread;
            }
            strand.SetPosition(i, p);
        }
    }

    private void Show(bool on)
    {
        core.enabled = glow.enabled = on;
        foreach (LineRenderer strand in strands) strand.enabled = on;
    }
}
