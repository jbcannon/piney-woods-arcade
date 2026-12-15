using UnityEngine;

public class TestSpawner : MonoBehaviour
{
    public GameObject dovePrefab;

    private void Update()
    {
        // Press Space to spawn a test dove
        if (Input.GetKeyDown(KeyCode.Space))
        {
            SpawnTestDove();
        }
    }

    private void SpawnTestDove()
    {
        if (dovePrefab == null) return;

        // Spawn from the left, flying right, at a random height
        Vector3 spawnPos = new Vector3(-11f, Random.Range(0f, 3f), 0f);
        Debug.Log("SPAWNER: Spawning dove at " + spawnPos);
        GameObject go = Instantiate(dovePrefab, spawnPos, Quaternion.identity);

        DoveController dc = go.GetComponent<DoveController>();
        Debug.Log("SPAWNER: DoveController found: " + (dc != null));
        if (dc != null) dc.Initialize(true);
    }
}