using System.Collections.Generic;
using UnityEngine;

public class RandomRackColors : MonoBehaviour
{
    static readonly Color[] wireColors =
{
    new Color(0.34f, 0.34f, 0.34f), // grey
    new Color(0.02f, 0.02f, 0.73f), // slate blue
    new Color(0.30f, 0.30f, 0.29f), // black
    new Color(0.71f, 0.03f, 0.11f), // brick red
    new Color(0.04f, 0.61f, 0.02f)  // sage green
};

    [Range(0, 1)] public float yellowChance = 0.05f;
    [Range(0, 1)] public float redChance = 0.05f;
    [Range(0, 1)] public float offChance = 0.15f;

    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

void Start()
    {
        foreach (Renderer rend in GetComponentsInChildren<Renderer>())
        {
            Material[] mats = rend.materials; // this rack's own copies
            for (int i = 0; i < mats.Length; i++)
            {
                string label = rend.name + " " + mats[i].name;

                if (label.Contains("Wire_"))
                {
                    mats[i].color = wireColors[Random.Range(0, wireColors.Length)];
                    mats[i].SetFloat("_Smoothness", 0.1f); // URP
                    mats[i].SetFloat("_Glossiness", 0.1f); // Built-in
                }
                else if (label.Contains("Light_"))
                {
                    Color c = StatusColor();
                    mats[i].color = c;
                    mats[i].EnableKeyword("_EMISSION");
                    mats[i].SetColor("_EmissionColor", c * 1.5f);
                }
            }
            rend.materials = mats;
        }
    }

    Color StatusColor()
    {
        float r = Random.value;
        if (r < redChance) return Color.red;
        if (r < redChance + yellowChance) return new Color(1f, 0.75f, 0f);
        if (r < redChance + yellowChance + offChance) return new Color(0.08f, 0.08f, 0.08f);
        return Color.green;
    }
}
