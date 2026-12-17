using System.Collections.Generic;
using UnityEngine;

// Wispy gray smoke after each shot: several ragged puffs of mixed sizes push out along
// the barrel, slow down, rise, spread a little, and fade. Edges are see-through so they
// don't read as solid circles. Call MuzzleSmoke.Spawn(muzzle position, shot direction).
public class MuzzleSmoke : MonoBehaviour
{
    private static readonly Dictionary<char, Color32> Colors = new Dictionary<char, Color32>
    {
        { 'a', new Color32(0xd6, 0xd2, 0xcc, 255) },   // core
        { 'b', new Color32(0xd6, 0xd2, 0xcc, 150) },   // thinner
        { 'c', new Color32(0xd6, 0xd2, 0xcc, 70) },    // wisp at the edges
    };

    public static float startAlpha = 0.4f;
    private const int ShapesPerSize = 8;
    private const int MaxRadius = 5;

    private Vector2 velocity;
    private float age, life;
    private int radius, shape;
    private SpriteRenderer sr;

    public static void Spawn(Vector3 pos, Vector2 dir, int count = 7)
    {
        dir = dir.normalized;
        for (int i = 0; i < count; i++)
        {
            GameObject g = new GameObject("Smoke");
            g.transform.position = pos + (Vector3)(dir * Random.Range(0f, 0.5f) + Random.insideUnitCircle * 0.12f);
            SpriteRenderer r = g.AddComponent<SpriteRenderer>();
            r.sortingOrder = 10;
            MuzzleSmoke m = g.AddComponent<MuzzleSmoke>();
            m.sr = r;
            m.velocity = dir * Random.Range(0.4f, 2f) + Random.insideUnitCircle * 0.35f;
            m.life = Random.Range(0.7f, 1.6f);
            m.radius = Random.Range(1, 4);                      // mixed sizes
            m.shape = Random.Range(0, ShapesPerSize);
            m.ShowSize(m.radius);
        }
    }

    // A ragged blob: noisy edge, dense middle, thin wispy rim. A fixed set of shapes per size.
    private static Sprite Blob(int r, int k)
    {
        string key = "smoke" + r + "_" + k;
        Random.State saved = Random.state;
        Random.InitState(r * 101 + k * 7919);
        int n = r * 2 + 3;
        string[] rows = new string[n];
        float c = (n - 1) / 2f;
        for (int y = 0; y < n; y++)
        {
            char[] row = new char[n];
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / (r + 0.8f);
                d += Random.Range(-0.35f, 0.35f);              // ragged edge
                row[x] = d < 0.45f ? 'a' : d < 0.8f ? 'b' : d < 1.05f ? 'c' : '.';
            }
            rows[y] = new string(row);
        }
        Random.state = saved;
        return DoveHuntPixels.Make(key, rows, Colors, new Vector2(0.5f, 0.5f));
    }

    private void ShowSize(int r)
    {
        sr.sprite = Blob(Mathf.Min(r, MaxRadius), shape);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        float t = age / life;

        velocity *= Mathf.Exp(-3f * dt);                    // the push dies off fast
        velocity += new Vector2(0.1f, 0.45f) * dt;          // then it rises and drifts a little
        transform.position += (Vector3)velocity * dt;

        ShowSize(radius + (t < 0.35f ? 0 : (t < 0.7f ? 1 : 2)));   // spreads as it fades

        Color col = Color.white;
        col.a = startAlpha * (1f - t) * (1f - t);           // fades fast, then lingers faintly
        sr.color = col;
        if (age >= life) Destroy(gameObject);
    }
}
