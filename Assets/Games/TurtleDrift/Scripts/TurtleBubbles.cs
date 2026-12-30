using System.Collections.Generic;
using UnityEngine;

// Bubbles from the turtle:
//  - Puff(): a few bubbles from the mouth each time it swims
//  - Fart(): bigger, greenish bubbles from the tail (TurtleController calls it
//    sometimes when Space is tapped twice quickly)
// Bubbles rise, wobble, drift back with the current and fade out.
// Plain sprites moved by this script (no Particle System), so they stay pixel-crisp.
public class TurtleBubbles : MonoBehaviour
{
    [Header("Art")]
    [Tooltip("Drag bubbles_sheet here (sliced into 3 sizes). The sprites below fill in automatically.")]
    public Texture2D bubbleSheet;
    public Sprite[] bubbleSprites;          // small, medium, big

    [Header("Mouth Puff")]
    [Tooltip("From the turtle's center (tilts with it). Shown as a yellow dot in the Scene view when Turtle is selected.")]
    public Vector2 mouthOffset = new Vector2(1.8f, 0.55f);
    public int minBubbles = 3;
    public int maxBubbles = 5;
    [Range(0, 1)] public float puffChance = 1f;   // share of swim strokes that make bubbles at all
    public float spread = 0.15f;            // random start offset (units)

    [Header("Fart")]
    [Tooltip("Shown as a green dot in the Scene view.")]
    public Vector2 tailOffset = new Vector2(-1.9f, 0.25f);
    public int fartBubbles = 7;
    public Color fartTint = new Color(0.70f, 0.71f, 0.49f);   // swampy sage (#b2b47e)
    public float fartDriftBoost = 1.6f;    // fart bubbles fall behind faster

    [Header("Motion")]
    public float minRise = 1.2f;            // units per second
    public float maxRise = 2.2f;
    public float driftBack = 1.5f;          // drift left with the current (units per second)
    public float wobbleAmount = 0.12f;
    public float wobbleSpeed = 9f;
    public float minLife = 0.7f;            // seconds
    public float maxLife = 1.3f;

    [Tooltip("Bubbles pop when they reach this height (the water surface). RiverArt sets it; the kelp sea has no surface.")]
    public float surfaceY = float.PositiveInfinity;

    [Header("Follow the swim")]
    [Tooltip("How much of the turtle's upward speed mouth bubbles start with, so they don't get left at the flipper.")]
    public float inheritVelocity = 0.9f;
    [Tooltip("How fast that push fades (higher = bubbles fall behind sooner).")]
    public float inheritFade = 6f;

    class Bubble
    {
        public Transform t;
        public SpriteRenderer sr;
        public Color color;
        public Vector3 start;
        public float rise, drift, boost, life, age, phase;
    }

    private List<Bubble> bubbles = new List<Bubble>();
    private int sortingOrder;
    private Rigidbody2D rb;

    void Start()
    {
        SpriteRenderer turtleSr = GetComponent<SpriteRenderer>();
        sortingOrder = turtleSr != null ? turtleSr.sortingOrder + 1 : 0;   // in front of the turtle
        rb = GetComponent<Rigidbody2D>();
    }

#if UNITY_EDITOR
    // Editor only: when the sheet is dragged in, fill bubbleSprites with its slices in order.
    void OnValidate()
    {
        if (bubbleSheet == null) return;
        string path = UnityEditor.AssetDatabase.GetAssetPath(bubbleSheet);
        var list = new List<Sprite>();
        foreach (Object o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite sp) list.Add(sp);
        list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        bubbleSprites = list.ToArray();
    }

    // Editor only: dots in the Scene view showing where bubbles start
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(transform.TransformPoint(mouthOffset), 0.1f);
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(transform.TransformPoint(tailOffset), 0.1f);
    }
#endif

    // Called by TurtleController when the turtle swims
    public void Puff()
    {
        if (Random.value > puffChance) return;   // not every stroke
        float boost = rb != null ? Mathf.Max(0f, rb.linearVelocity.y) * inheritVelocity : 0f;
        int count = Random.Range(minBubbles, maxBubbles + 1);
        for (int i = 0; i < count; i++)
        {
            int size = Random.value < 0.5f ? 0 : (Random.value < 0.7f ? 1 : 2);   // mostly small
            Spawn(mouthOffset, size, Color.white, 1f, boost);
        }
    }

    // Called by TurtleController, sometimes, on a quick double tap
    public void Fart()
    {
        for (int i = 0; i < fartBubbles; i++)
        {
            int size = Random.value < 0.3f ? 1 : 2;                               // mostly big
            Spawn(tailOffset, size, fartTint, fartDriftBoost, 0f);
        }
    }

    void Spawn(Vector2 offset, int size, Color tint, float driftMultiplier, float boost)
    {
        if (bubbleSprites == null || bubbleSprites.Length == 0) return;
        size = Mathf.Min(size, bubbleSprites.Length - 1);

        GameObject go = new GameObject("Bubble");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = bubbleSprites[size];
        sr.sortingOrder = sortingOrder;
        sr.color = tint;

        Bubble b = new Bubble();
        b.t = go.transform;
        b.sr = sr;
        b.color = tint;
        b.start = transform.TransformPoint(offset) + (Vector3)(Random.insideUnitCircle * spread);
        b.start.z = transform.position.z - 0.01f;
        b.rise = Random.Range(minRise, maxRise);
        b.drift = driftBack * driftMultiplier;
        b.boost = boost;
        b.life = Random.Range(minLife, maxLife);
        b.phase = Random.Range(0f, 6.28f);
        b.t.position = b.start;
        bubbles.Add(b);
    }

    void Update()
    {
        for (int i = bubbles.Count - 1; i >= 0; i--)
        {
            Bubble b = bubbles[i];
            b.age += Time.deltaTime;
            if (b.age >= b.life)
            {
                Destroy(b.t.gameObject);
                bubbles.RemoveAt(i);
                continue;
            }

            float x = b.start.x - b.drift * b.age + Mathf.Sin(b.age * wobbleSpeed + b.phase) * wobbleAmount;
            // steady rise, plus the turtle's push that fades out quickly
            float y = b.start.y + b.rise * b.age + b.boost / inheritFade * (1f - Mathf.Exp(-inheritFade * b.age));
            if (y >= surfaceY)                      // reached the surface: pop
            {
                Destroy(b.t.gameObject);
                bubbles.RemoveAt(i);
                continue;
            }
            b.t.position = new Vector3(x, y, b.start.z);

            // fade out over the last 30% of its life
            Color c = b.color;
            c.a = Mathf.Clamp01((b.life - b.age) / (b.life * 0.3f));
            b.sr.color = c;
        }
    }
}
