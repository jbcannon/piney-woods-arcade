using System.Collections.Generic;
using UnityEngine;

// A puff of little feathers when a dove is hit. Call FeatherBurst.Spawn(position, sortingOrder).
// Each feather pops out, slows down, then flutters to the ground swaying, and fades.
public class FeatherBurst : MonoBehaviour
{
    private static readonly Dictionary<char, Color32> Colors = new Dictionary<char, Color32>
    {
        { 'a', new Color32(0x8d, 0x7f, 0x78, 255) },   // dove gray-brown
        { 'b', new Color32(0xb8, 0xaa, 0xa0, 255) },   // light
        { 'c', new Color32(0x6a, 0x5d, 0x5a, 255) },   // dark
        { 'd', new Color32(0xe0, 0xd8, 0xcc, 255) },   // near white (belly)
    };
    private static readonly string[][] Shapes =
    {
        new[] { "ab" }, new[] { "ba" }, new[] { "cab" }, new[] { "d" }, new[] { "b" },
        new[] { "a." , ".b" }, new[] { "dd" }, new[] { "ca" },
    };

    private Vector2 velocity;
    private float age, life, swayPhase, swaySpeed, spin;
    private SpriteRenderer sr;

    public static void Spawn(Vector3 pos, int sortingOrder, int count = 16)
    {
        for (int i = 0; i < count; i++)
        {
            int k = Random.Range(0, Shapes.Length);
            GameObject g = new GameObject("Feather");
            g.transform.position = pos + (Vector3)(Random.insideUnitCircle * 0.15f);
            g.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            SpriteRenderer r = g.AddComponent<SpriteRenderer>();
            r.sprite = DoveHuntPixels.Make("feather" + k, Shapes[k], Colors, new Vector2(0.5f, 0.5f));
            r.sortingOrder = sortingOrder + 1;
            FeatherBurst f = g.AddComponent<FeatherBurst>();
            f.sr = r;
            f.velocity = Random.insideUnitCircle.normalized * Random.Range(1.5f, 4f) + Vector2.up * 1f;
            f.life = Random.Range(1.4f, 2.4f);
            f.swayPhase = Random.Range(0f, 6.3f);
            f.swaySpeed = Random.Range(4f, 8f);
            f.spin = Random.Range(-200f, 200f);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        age += dt;

        // burst slows quickly, then a gentle fall with side-to-side flutter
        velocity *= Mathf.Exp(-4f * dt);
        velocity.y -= 1.2f * dt;
        velocity.y = Mathf.Max(velocity.y, -0.8f);
        float sway = Mathf.Sin(age * swaySpeed + swayPhase) * 0.6f * Mathf.Clamp01(age * 2f);
        transform.position += (Vector3)(velocity + new Vector2(sway, 0f)) * dt;
        transform.Rotate(0f, 0f, spin * dt);

        float fade = Mathf.Clamp01((life - age) / 0.5f);
        Color c = sr.color; c.a = fade; sr.color = c;
        if (age >= life) Destroy(gameObject);
    }
}
