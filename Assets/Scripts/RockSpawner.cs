using UnityEngine;

public class RockSpawner : MonoBehaviour
{
    public GameObject rockPrefab;
    public float delay = 1.5f;
    public float range = 4f;
    public float lifeTime = 10f;

    private float timer;

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= delay)
        {
            timer = 0f;
            SpawnRock();
        }
    }

    void SpawnRock()
    {
        Vector3 pos = new Vector3(transform.position.x + Random.Range(-range, range), transform.position.y, 0f);
        GameObject rock = Instantiate(rockPrefab, pos, Quaternion.identity);
        Destroy(rock, lifeTime);
    }
}