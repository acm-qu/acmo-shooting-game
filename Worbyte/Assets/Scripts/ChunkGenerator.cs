using System.Collections.Generic;
using UnityEngine;

// Builds the map out of square chunks around the player, forever.
// - Chunks appear just outside the camera view as the player moves.
// - Chunks far away get removed to save memory.
// - Each grid spot always gets the SAME chunk and rotation (from the seed),
//   so if you walk away and come back, the place looks the same.
// Put this on an empty GameObject called "ChunkGenerator".
public class ChunkGenerator : MonoBehaviour
{
    [SerializeField] private Transform player;           // drag ACMO here
    [SerializeField] private GameObject[] chunkPrefabs;  // your chunk prefabs (A, B, C, D...)
    [SerializeField] private float chunkSize = 20f;      // width of one chunk in meters
    [SerializeField] private int viewRadius = 2;         // chunks kept around the player in each direction
    [SerializeField] private int seed = 12345;           // change it to get a different map

    // grid position -> spawned chunk
    private readonly Dictionary<Vector2Int, GameObject> spawned = new Dictionary<Vector2Int, GameObject>();
    private Vector2Int lastPlayerCell = new Vector2Int(int.MinValue, int.MinValue);

    private void Update()
    {
        if (player == null || chunkPrefabs.Length == 0) return;

        Vector2Int cell = WorldToCell(player.position);
        if (cell == lastPlayerCell) return;   // only rebuild when the player enters a new chunk
        lastPlayerCell = cell;

        SpawnAround(cell);
        RemoveFarFrom(cell);
    }

    private Vector2Int WorldToCell(Vector3 pos)
    {
        return new Vector2Int(Mathf.RoundToInt(pos.x / chunkSize), Mathf.RoundToInt(pos.z / chunkSize));
    }

    private void SpawnAround(Vector2Int center)
    {
        for (int x = -viewRadius; x <= viewRadius; x++)
        for (int z = -viewRadius; z <= viewRadius; z++)
        {
            Vector2Int cell = new Vector2Int(center.x + x, center.y + z);
            if (!spawned.ContainsKey(cell))
                spawned[cell] = SpawnChunk(cell);
        }
    }

    private void RemoveFarFrom(Vector2Int center)
    {
        var toRemove = new List<Vector2Int>();
        foreach (var cell in spawned.Keys)
        {
            // keep one extra ring so chunks don't pop in and out at the edge
            if (Mathf.Abs(cell.x - center.x) > viewRadius + 1 || Mathf.Abs(cell.y - center.y) > viewRadius + 1)
                toRemove.Add(cell);
        }
        foreach (var cell in toRemove)
        {
            Destroy(spawned[cell]);
            spawned.Remove(cell);
        }
    }

    private GameObject SpawnChunk(Vector2Int cell)
    {
        // Same seed + same cell = same random numbers every time.
        var rng = new System.Random(Hash(seed, cell.x, cell.y));
        GameObject prefab = chunkPrefabs[rng.Next(chunkPrefabs.Length)];
        float angle = 90f * rng.Next(4);   // 0, 90, 180 or 270 degrees

        Vector3 pos = new Vector3(cell.x * chunkSize, 0f, cell.y * chunkSize);
        GameObject chunk = Instantiate(prefab, pos, Quaternion.Euler(0f, angle, 0f), transform);
        chunk.name = $"Chunk {cell.x},{cell.y}";
        return chunk;
    }

    private static int Hash(int seed, int x, int y)
    {
        unchecked
        {
            int h = seed;
            h = h * 73856093 ^ x;
            h = h * 19349663 ^ y;
            return h;
        }
    }
}
