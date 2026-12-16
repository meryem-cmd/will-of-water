using System.Collections.Generic;
using UnityEngine;

public class ChunkSpawner : MonoBehaviour
{
    public GameObject[] chunkPrefabs;
    public float spawnAhead = 30f;
    public float removeBehind = 30f;

    private float nextEdge;
    private List<GameObject> chunks = new List<GameObject>();

    void Start()
    {
        nextEdge = Camera.main.transform.position.x - 15f;
    }

    void Update()
    {
        float camX = Camera.main.transform.position.x;

        while (nextEdge < camX + spawnAhead)
        {
            SpawnChunk();
        }

        for (int i = chunks.Count - 1; i >= 0; i--)
        {
            if (chunks[i].transform.position.x < camX - removeBehind)
            {
                Destroy(chunks[i]);
                chunks.RemoveAt(i);
            }
        }
    }

    void SpawnChunk()
    {
        GameObject prefab = chunkPrefabs[Random.Range(0, chunkPrefabs.Length)];
        float y = prefab.transform.position.y;

        GameObject chunk = Instantiate(prefab, new Vector3(0f, y, 0f), Quaternion.identity);
        float width = chunk.GetComponent<SpriteRenderer>().bounds.size.x;
        chunk.transform.position = new Vector3(nextEdge + width / 2f, y, 0f);

        nextEdge += width;
        chunks.Add(chunk);
    }
}