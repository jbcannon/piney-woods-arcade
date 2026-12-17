using UnityEngine;

public class Pellet : MonoBehaviour
{
    private Vector2 direction;
    private float speed;
    private float maxRange;
    private float traveled;
    private SpriteRenderer sr;
    private SpriteRenderer rim;

    // Light center + dark rim so pellets show on both the dark and the bright skies
    public Color rimColor = new Color(0.12f, 0.08f, 0.1f, 1f);
    public float rimScale = 1.8f;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;
        GameObject r = new GameObject("Rim");
        r.transform.SetParent(transform, false);
        r.transform.localScale = Vector3.one * rimScale;
        rim = r.AddComponent<SpriteRenderer>();
        rim.sprite = sr.sprite;
        rim.color = rimColor;
        rim.sortingLayerID = sr.sortingLayerID;
        rim.sortingOrder = sr.sortingOrder - 1;
    }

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
            if (rim != null) { Color rc = rimColor; rc.a = c.a; rim.color = rc; }
        }

        if (traveled >= maxRange)
            Destroy(gameObject);
    }
}