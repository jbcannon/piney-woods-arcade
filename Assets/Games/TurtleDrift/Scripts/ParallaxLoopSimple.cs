using UnityEngine;

public class ParallaxLoopSimple : MonoBehaviour
{
    public Transform part0;
    public Transform part1;
    public float baseSpeed = 2f;
    public float speedMultiplier = 1f;
    public float resetDistance = 20f;
    public KelpSpawner spawner;

    void Update()
    {
        float speed = baseSpeed * (spawner.scrollSpeed * speedMultiplier);

        part0.position += Vector3.left * speed * Time.deltaTime;
        part1.position += Vector3.left * speed * Time.deltaTime;

        if (part0.position.x < -resetDistance)
            part0.position = new Vector3(part1.position.x + resetDistance, part0.position.y, part0.position.z);

        if (part1.position.x < -resetDistance)
            part1.position = new Vector3(part0.position.x + resetDistance, part1.position.y, part1.position.z);
    }
}