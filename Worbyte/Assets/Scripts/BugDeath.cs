using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// What a bug carries on its screen, and so what killing it does
public enum BugKind { Zero, One, Parse, Clear }

// Death animation for a shot bug: flashes white, breaks into its own parts while its digit floats up,
// crumbles into cubes, and leaves a scorch mark that fades away.
public class BugDeath : MonoBehaviour
{
    public static event System.Action<BugKind> OnKilled; // shot by the player, not when a bug hits ACMO

    [SerializeField] private BugKind kind;
    [SerializeField] private Renderer digit;
    [SerializeField] private Renderer scorch;         // hidden until the bug dies
    [SerializeField] private Material effectMaterial; // unlit and transparent, tinted per renderer
    [SerializeField] private ParticleSystem shards;
    [SerializeField] private ParticleSystem chunks;
    [SerializeField] private ParticleSystem mist;

    [Header("Timing (seconds)")]
    [SerializeField] private float flashTime = 0.1f;
    [SerializeField] private float breakTime = 0.7f;  // parts fly off and shrink away
    [SerializeField] private float digitTime = 1.1f;
    [SerializeField] private float scorchTime = 2.5f;
    [SerializeField] private float scorchFade = 0.7f;

    [Header("Motion")]
    [SerializeField] private float burstSpeed = 1.3f;
    [SerializeField] private float digitRise = 0.9f;
    [SerializeField] private Color digitColor = new Color(3f, 0.3f, 0.2f);

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly Color FlashColor = new Color(3f, 3f, 3f);

    // The model's parts all share one pivot, so each one is moved and spun around its own centre instead
    class Part
    {
        public Transform transform;
        public Vector3 center, offset, velocity, spinAxis, scale;
        public Quaternion rotation;
        public float spinSpeed;

        public Part(Renderer r)
        {
            transform = r.transform;
            center = r.bounds.center;
            offset = transform.position - center;
            rotation = transform.rotation;
            scale = transform.localScale;
        }

        public void Place(Quaternion turn, float size)
        {
            transform.SetPositionAndRotation(center + turn * offset * size, turn * rotation);
            transform.localScale = scale * size;
        }
    }

    private bool dying;

    public void Die()
    {
        if (dying) return;
        dying = true;

        // harmless from here on, and later shots pass through
        GetComponent<BugChaser>().enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        StartCoroutine(Animate());
        OnKilled?.Invoke(kind);
    }

    private IEnumerator Animate()
    {
        var body = new List<Renderer>();
        foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>())
            if (r != digit && r != scorch) body.Add(r);

        Vector3 middle = body[0].bounds.center;
        Vector3 floor = new Vector3(middle.x, transform.position.y, middle.z);
        if (Physics.Raycast(middle + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 2f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            floor = hit.point;

        // 1. flash
        var materials = new List<Material[]>();
        foreach (Renderer r in body)
        {
            materials.Add(r.sharedMaterials);
            var white = new Material[r.sharedMaterials.Length];
            System.Array.Fill(white, effectMaterial);
            r.sharedMaterials = white;
            Tint(r, FlashColor);
        }
        digit.sharedMaterial = effectMaterial;
        Tint(digit, digitColor);
        Emit(shards, middle, 16);
        yield return new WaitForSeconds(flashTime);

        // 2. break apart
        var parts = new List<Part>();
        for (int i = 0; i < body.Count; i++)
        {
            body[i].sharedMaterials = materials[i];
            body[i].SetPropertyBlock(null);

            var part = new Part(body[i]);
            Vector3 outward = Vector3.ProjectOnPlane(part.center - middle, Vector3.up).normalized;
            part.velocity = (outward + Vector3.up * Random.Range(0.3f, 0.9f)) * (burstSpeed * Random.Range(0.7f, 1.2f));
            part.spinAxis = Random.onUnitSphere;
            part.spinSpeed = Random.Range(200f, 500f);
            parts.Add(part);
        }
        var number = new Part(digit);
        Vector3 numberStart = number.center;
        Emit(shards, middle, 8);
        Emit(chunks, middle, 8);

        scorch.transform.SetPositionAndRotation(floor + Vector3.up * 0.01f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        Vector3 scorchScale = scorch.transform.localScale;
        scorch.enabled = true;

        bool crumbled = false;
        for (float t = 0f; t < scorchTime + scorchFade; t += Time.deltaTime)
        {
            // 3. crumble into cubes
            if (!crumbled && t >= breakTime * 0.3f)
            {
                crumbled = true;
                Emit(chunks, middle, 16);
                Emit(mist, floor, 8);
            }

            float shrink = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(breakTime * 0.25f, breakTime, t));
            foreach (Part part in parts)
            {
                part.velocity += Physics.gravity * (0.5f * Time.deltaTime);
                part.center += part.velocity * Time.deltaTime;
                if (part.center.y < floor.y + 0.04f) // skid along the floor
                {
                    part.center.y = floor.y + 0.04f;
                    part.velocity = Vector3.ProjectOnPlane(part.velocity, Vector3.up) * 0.5f;
                }
                part.Place(Quaternion.AngleAxis(part.spinSpeed * t, part.spinAxis), shrink);
            }

            FloatDigit(number, numberStart, Mathf.Clamp01(t / digitTime));

            // 4. scorch mark
            scorch.transform.localScale = scorchScale * Mathf.SmoothStep(0f, 1f, t / (breakTime * 0.5f));
            Tint(scorch, new Color(1f, 1f, 1f, 1f - Mathf.InverseLerp(scorchTime, scorchTime + scorchFade, t)));
            yield return null;
        }
        Destroy(gameObject);
    }

    // Stands the digit up to face the camera as it rises, then fades it out
    private void FloatDigit(Part number, Vector3 start, float progress)
    {
        Transform cam = Camera.main.transform;
        Quaternion facing = Quaternion.LookRotation(-cam.up, -cam.forward) * Quaternion.Inverse(transform.rotation);

        float eased = 1f - (1f - progress) * (1f - progress);
        number.center = start + Vector3.up * (digitRise * eased);
        number.Place(Quaternion.Slerp(Quaternion.identity, facing, progress * 5f), Mathf.Lerp(1f, 1.4f, progress * 5f));

        Color color = digitColor;
        color.a = 1f - Mathf.InverseLerp(0.6f, 1f, progress);
        Tint(digit, color);
    }

    private static void Emit(ParticleSystem system, Vector3 position, int count)
    {
        system.transform.position = position;
        system.Emit(count);
    }

    private static void Tint(Renderer r, Color color)
    {
        var block = new MaterialPropertyBlock();
        block.SetColor(BaseColor, color);
        r.SetPropertyBlock(block);
    }
}
