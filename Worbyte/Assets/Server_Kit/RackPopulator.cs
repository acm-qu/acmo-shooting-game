using System.Collections.Generic;
using UnityEngine;

// Fills a rack with random servers and cables when you press Play.
public class RackPopulator : MonoBehaviour
{
    [Header("Drag your prefabs here")]
    public GameObject[] oneUServers;
    public GameObject[] twoUServers;
    public GameObject[] cables;

    [Header("Layout (metres)")]
    public int slots = 24;
    public float firstSlotHeight = 0.16f;
    public float slotHeight = 0.075f;

    [Header("Randomness")]
    [Range(0, 1)] public float emptyChance = 0.08f;
    [Range(0, 1)] public float twoUChance = 0.2f;
    [Range(0, 1)] public float cableChance = 0.35f;
    public int seed = 0; // 0 = different every time

    [Header("Status light odds (green is the rest)")]
    [Range(0, 1)] public float yellowChance = 0.12f;
    [Range(0, 1)] public float redChance = 0.05f;
    [Range(0, 1)] public float offChance = 0.08f;

    public Color[] cableColors = { Color.white, new Color(0.2f, 0.45f, 0.9f),
        new Color(0.95f, 0.75f, 0.15f), new Color(0.9f, 0.25f, 0.2f), new Color(0.2f, 0.75f, 0.35f) };

    readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();
    System.Random rng;

    void Start()
    {
        rng = seed == 0 ? new System.Random() : new System.Random(seed);

        int slot = 0;
        while (slot < slots)
        {
            if (Roll() < emptyChance) { slot++; continue; }

            bool big = slot + 1 < slots && twoUServers.Length > 0 && Roll() < twoUChance;
            GameObject[] list = big ? twoUServers : oneUServers;
            if (list.Length == 0) return;

            float y = firstSlotHeight + slot * slotHeight;
            GameObject server = Spawn(list[rng.Next(list.Length)], y);
            Paint(server, StatusColor(), true);

            // only higher slots, so cables never hang through the floor
            if (slot >= 6 && cables.Length > 0 && Roll() < cableChance)
            {
                GameObject cable = Spawn(cables[rng.Next(cables.Length)], y);
                Paint(cable, cableColors[rng.Next(cableColors.Length)], false);
            }
            slot += big ? 2 : 1;
        }
    }

    float Roll() { return (float)rng.NextDouble(); }

    GameObject Spawn(GameObject prefab, float y)
    {
        GameObject copy = Instantiate(prefab, transform);
        copy.transform.localPosition = new Vector3(0f, y, 0f);
        copy.transform.localRotation = Quaternion.identity;
        return copy;
    }

    Color StatusColor()
    {
        float r = Roll();
        if (r < redChance) return Color.red;
        if (r < redChance + yellowChance) return new Color(1f, 0.75f, 0f);
        if (r < redChance + yellowChance + offChance) return new Color(0.08f, 0.08f, 0.08f);
        return Color.green;
    }

    // Recolours the lights (lightsOnly) or the whole cable.
    void Paint(GameObject item, Color color, bool lightsOnly)
    {
        foreach (Renderer rend in item.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = rend.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (lightsOnly && !mats[i].name.StartsWith("LED")) continue;

                if (!cache.TryGetValue(color, out Material m))
                {
                    m = new Material(mats[i]);
                    m.color = color;
                    if (color.maxColorComponent > 0.5f)
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", color * (lightsOnly ? 1.5f : 0.15f));
                    }
                    cache[color] = m;
                }
                mats[i] = m;
            }
            rend.sharedMaterials = mats;
        }
    }
}
