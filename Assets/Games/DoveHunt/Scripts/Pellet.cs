using UnityEngine;

public class Pellet : MonoBehaviour
{
    private Vector2 direction;
    private float speed;
    private float maxRange;
    private float traveled;
    private SpriteRenderer sr;

    private void Awake() => sr = GetComponent<SpriteRenderer>();

    public void Initialize(Vector2 dir, float spd, float range)
    {
        direction = dir.normalized;
        speed = spd;
        maxRange = range;
    }

    private void Update()
    {
        float step = speed * Time.deltaTime;
        transform.Translate(direction * step, Space.World);
        traveled += step;

        // Fade out with distance
        if (sr != null)
        {
            Color c = sr.color;
            c.a = 1f - (traveled / maxRange);
            sr.color = c;
        }

        if (traveled >= maxRange)
            Destroy(gameObject);
    }
}