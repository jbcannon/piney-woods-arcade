using UnityEngine;

public class DoveSpawner : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject dovePrefab;

    [Header("Spawn Timing")]
    public float minInterval = 2f;
    public float maxInterval = 5f;

    [Header("Spawn Area")]
    public float spawnX = 11f;        // how far offscreen they appear
    public float minSpawnY = 0.5f;
    public float maxSpawnY = 3.5f;

    [Header("Group Chances")]
    [Range(0f, 1f)] public float pairChance = 0.3f;    // 30% chance of a pair
    [Range(0f, 1f)] public float coveyChance = 0.15f;  // 15% chance of a covey

    private float nextSpawnTime;
    private bool spawning = true;

    private void Start()
    {
        nextSpawnTime = Time.time + Random.Range(minInterval, maxInterval);
    }

    private void Update()
    {
        if (!spawning) return;
        if (Time.time >= nextSpawnTime)
        {
            SpawnGroup();
            nextSpawnTime = Time.time + Random.Range(minInterval, maxInterval);
        }
    }

    private void SpawnGroup()
    {
        bool fromLeft = Random.value < 0.5f;
        float startX = fromLeft ? -spawnX : spawnX;
        float baseY = Random.Range(minSpawnY, maxSpawnY);

        int count;
        float roll = Random.value;
        if (roll < coveyChance)
            count = Random.Range(3, 5);       // covey
        else if (roll < coveyChance + pairChance)
            count = 2;                         // pair
        else
            count = 1;                         // single

        for (int i = 0; i < count; i++)
        {
            // Stagger group members slightly so they don't overlap perfectly
            Vector3 spawnPos = new Vector3(
                startX + Random.Range(-0.5f, 0.5f),
                baseY + Random.Range(-0.5f, 0.5f),
                0f);

            GameObject go = Instantiate(dovePrefab, spawnPos, Quaternion.identity);
            DoveController dc = go.GetComponent<DoveController>();
            if (dc != null) dc.Initialize(fromLeft);
        }
    }

    public void StopSpawning() => spawning = false;
}