using UnityEngine;

// Lines up all child racks automatically.
[ExecuteAlways]
public class RackRow : MonoBehaviour
{
    public int racksPerRow = 5;
    public float spacing = 0.8f;    // side to side
    public float aisle = 2f;        // between rows

    void Update()
    {
        int perRow = Mathf.Max(1, racksPerRow);
        for (int i = 0; i < transform.childCount; i++)
        {
            transform.GetChild(i).localPosition =
                new Vector3((i % perRow) * spacing, 0f, -(i / perRow) * aisle);
        }
    }
}