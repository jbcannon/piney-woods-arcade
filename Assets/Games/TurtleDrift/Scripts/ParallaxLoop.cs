using UnityEngine;

public class ParallaxLoop : MonoBehaviour
{
    public Transform part0;
    public Transform part1;
    public Transform part2;
    public float baseSpeed = 2f;
    public float speedMultiplier = 1f;
    public KelpSpawner spawner;
    [Tooltip("How much each copy overlaps the next (units), so no seam line shows between them.")]
    public float overlap = 0.02f;

    private float step;     // distance between copies

    void Start()
    {
        SpriteRenderer sr = part0.GetComponent<SpriteRenderer>();
        step = sr.bounds.size.x - overlap;

        // Line the copies up exactly, starting from part0, so hand placement can't leave a gap
        part1.position = new Vector3(part0.position.x + step, part1.position.y, part1.position.z);
        part2.position = new Vector3(part1.position.x + step, part2.position.y, part2.position.z);
    }

    void Update()
    {
        float speed = baseSpeed * (spawner.scrollSpeed * speedMultiplier);
        Vector3 move = Vector3.left * speed * Time.deltaTime;

        part0.position += move;
        part1.position += move;
        part2.position += move;

        // When a copy scrolls far off the left, move it to the right end of the chain
        if (part0.position.x < -step * 1.5f)
            part0.position = new Vector3(part2.position.x + step, part0.position.y, part0.position.z);
        if (part1.position.x < -step * 1.5f)
            part1.position = new Vector3(part0.position.x + step, part1.position.y, part1.position.z);
        if (part2.position.x < -step * 1.5f)
            part2.position = new Vector3(part1.position.x + step, part2.position.y, part2.position.z);
    }
}
