using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Tiny far-off doves for atmosphere (not shootable). Three things happen at random:
//   - a dove flies in from a side and drops into the pine canopy (fades out "into" the trees)
//   - a dove flies out of the canopy and off a side
//   - a dove flies in and lands on the far power line, sits a while, then leaves
// Positions are in background art pixels (320x180, y down), matching dove_field.py / dove_pines.py.
public class BackgroundDoves : MonoBehaviour
{
    [Header("Tree fliers")]
    public float minGap = 3f;              // seconds between birds going in / out of the trees
    public float maxGap = 8f;
    public int maxFliers = 3;

    [Header("Wire flock (builds up, a few leave at a time)")]
    public int maxOnWire = 14;
    public float arriveMin = 2f, arriveMax = 6f;     // seconds between arrivals
    [Range(0f, 1f)] public float pairChance = 0.3f;  // sometimes two come in together
    [Range(0f, 1f)] public float clumpChance = 0.65f; // land near birds already sitting
    public float flushMin = 18f, flushMax = 40f;     // seconds between departures
    public int leaveMin = 1, leaveMax = 3;           // how many leave together

    [Header("Look")]
    public float speed = 28f;              // art pixels per second
    public Color haze = new Color(0.82f, 0.8f, 0.86f, 0.8f);   // faded, far away
    public int sortingOrder = 2;           // above the backgrounds (0, 1); z keeps it behind the hunter
    public float[] phaseBrightness = { 0.45f, 0.6f, 0.8f, 0.95f, 1f };  // darker in the predawn phases

    // Far power line wire spans ((x0, y0), (x1, y1)) and sag, from dove_field.power_line()
    static readonly Vector4[] spans =
    {
        new Vector4(14, 101, 88, 102),  new Vector4(18, 102, 92, 103),
        new Vector4(88, 102, 163, 100), new Vector4(92, 103, 167, 101),
        new Vector4(163, 100, 236, 102), new Vector4(167, 101, 240, 103),
        new Vector4(236, 102, 309, 101), new Vector4(240, 103, 313, 102),
    };
    const float Sag = 3f;
    // Tops of the main pine crowns (x, top y), from dove_pines.woods(); birds disappear a few px below
    static readonly Vector2[] canopy =
    {
        new Vector2(66, 76), new Vector2(80, 81), new Vector2(94, 82), new Vector2(108, 88), new Vector2(122, 88),
        new Vector2(136, 76), new Vector2(150, 76), new Vector2(164, 88), new Vector2(178, 88), new Vector2(192, 84),
        new Vector2(206, 77), new Vector2(220, 91), new Vector2(234, 86), new Vector2(248, 87), new Vector2(262, 93),
        new Vector2(276, 86), new Vector2(290, 79), new Vector2(304, 80),
    };

    // 3x2 px doves (same as the tiny wire doves in dove_field.py)
    static readonly Dictionary<char, Color32> cols = new Dictionary<char, Color32>
        { { 'M', new Color32(0x6a, 0x4a, 0x5e, 255) }, { 'h', new Color32(0xa5, 0x6a, 0x6a, 255) } };
    Sprite sit1, sit2, fly1, fly2;

    int fliers, onWire;                                      // onWire counts birds on their way in too
    readonly List<SpriteRenderer> sitters = new List<SpriteRenderer>();
    readonly HashSet<SpriteRenderer> leaving = new HashSet<SpriteRenderer>();
    readonly Dictionary<SpriteRenderer, float> fade = new Dictionary<SpriteRenderer, float>();   // 0-1 per bird
    readonly List<Vector2> taken = new List<Vector2>();     // wire spots in use (span index, x)
    float bright = 0.45f;

    void Start()
    {
        Vector2 feet = new Vector2(0.5f, 0f);
        sit1 = DoveHuntPixels.Make("bg_sit1", new[] { "..h", "MMM" }, cols, feet);
        sit2 = DoveHuntPixels.Make("bg_sit2", new[] { "...", "MMh" }, cols, feet);
        fly1 = DoveHuntPixels.Make("bg_fly1", new[] { "M.M", ".h." }, cols, feet);
        fly2 = DoveHuntPixels.Make("bg_fly2", new[] { ".h.", "M.M" }, cols, feet);
        StartCoroutine(TreeSpawner());
        StartCoroutine(WireSpawner());
        StartCoroutine(Flusher());
    }

    void Update()
    {
        int phase = SunriseManager.Instance != null ? SunriseManager.Instance.CurrentPhase : 0;
        float target = phaseBrightness[Mathf.Clamp(phase, 0, phaseBrightness.Length - 1)];
        bright = Mathf.MoveTowards(bright, target, Time.deltaTime * 0.3f);
        foreach (var kv in fade)
            if (kv.Key != null)
                kv.Key.color = new Color(haze.r * bright, haze.g * bright, haze.b * bright, kv.Value * haze.a);
    }

    IEnumerator TreeSpawner()
    {
        yield return new WaitForSeconds(Random.Range(0.5f, 2f));
        while (true)
        {
            if (fliers < maxFliers)
                StartCoroutine(Random.value < 0.5f ? IntoTrees() : OutOfTrees());
            yield return new WaitForSeconds(Random.Range(minGap, maxGap));
        }
    }

    IEnumerator WireSpawner()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(arriveMin, arriveMax));
            int n = Random.value < pairChance ? 2 : 1;
            for (int i = 0; i < n && onWire < maxOnWire; i++)
                StartCoroutine(ToWire(i * Random.Range(0.2f, 0.6f)));
        }
    }

    IEnumerator Flusher()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(flushMin, flushMax));
            int n = Mathf.Min(Random.Range(leaveMin, leaveMax + 1), sitters.Count);
            for (int i = 0; i < n; i++)
            {
                var pick = sitters[Random.Range(0, sitters.Count)];
                if (leaving.Add(pick))
                    yield return new WaitForSeconds(Random.Range(0f, 0.5f));   // they go nearly together
            }
        }
    }

    // ---------- the three trips ----------
    IEnumerator IntoTrees()
    {
        Vector2 c = canopy[Random.Range(0, canopy.Length)];
        Vector2 end = new Vector2(c.x, c.y + Random.Range(3, 7));
        Vector2 start = SidePoint(end.x < 160 ? -1 : (Random.value < 0.5f ? -1 : 1));
        SpriteRenderer b = NewBird();
        fliers++;
        yield return Fly(b, start, end);
        yield return Fade(b, 1f, 0f, 0.35f);
        fliers--;
        Done(b);
    }

    IEnumerator OutOfTrees()
    {
        Vector2 c = canopy[Random.Range(0, canopy.Length)];
        Vector2 start = new Vector2(c.x, c.y + Random.Range(3, 7));
        Vector2 end = SidePoint(Random.value < 0.5f ? -1 : 1);
        end.y = Mathf.Min(end.y, start.y - 10);                // climb out of the trees
        SpriteRenderer b = NewBird();
        fliers++;
        Place(b, start); b.sprite = fly1;
        fade[b] = 0f;
        StartCoroutine(Fade(b, 0f, 1f, 0.35f));
        yield return Fly(b, start, end);
        fliers--;
        Done(b);
    }

    IEnumerator ToWire(float delay)
    {
        int si; float x;
        if (!PickWireSpot(out si, out x)) yield break;
        Vector2 spot = new Vector2(si, x);
        taken.Add(spot);
        onWire++;
        if (delay > 0f) yield return new WaitForSeconds(delay);
        Vector2 perch = new Vector2(x, WireY(si, x));
        Vector2 start = SidePoint(x < 160 ? -1 : 1);
        start.y = Mathf.Min(start.y, perch.y - 15);            // come in from above and glide down
        SpriteRenderer b = NewBird();
        yield return Fly(b, start, perch);

        // sit, glancing around now and then, until the flusher picks this bird
        b.sprite = sit1;
        sitters.Add(b);
        while (!leaving.Contains(b))
        {
            float glance = Random.Range(1.5f, 5f);
            for (float t = 0f; t < glance && !leaving.Contains(b); t += Time.deltaTime)
                yield return null;
            b.sprite = b.sprite == sit1 ? sit2 : sit1;
        }
        sitters.Remove(b);
        leaving.Remove(b);
        taken.Remove(spot);

        Vector2 end = SidePoint(Random.value < 0.5f ? -1 : 1);
        end.y = Mathf.Min(end.y, perch.y - 20);
        yield return Fly(b, perch, end);
        onWire--;
        Done(b);
    }

    // ---------- helpers ----------
    SpriteRenderer NewBird()
    {
        var go = new GameObject("BackgroundDove");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = sortingOrder;
        sr.sprite = fly1;
        sr.color = Color.clear;
        fade[sr] = 1f;
        return sr;
    }

    void Done(SpriteRenderer b)
    {
        fade.Remove(b);
        if (b != null) Destroy(b.gameObject);
    }

    // Straight flight with a little bob, wings flapping; glides the last bit when landing.
    IEnumerator Fly(SpriteRenderer b, Vector2 from, Vector2 to)
    {
        float dist = Vector2.Distance(from, to);
        float dur = dist / (speed * Random.Range(0.85f, 1.15f));
        float bob = Random.Range(0.6f, 1.4f), phase = Random.value * 6f, flap = Random.Range(7f, 10f);
        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            if (b == null) yield break;
            float k = t / dur;
            Vector2 p = Vector2.Lerp(from, to, k);
            p.y += Mathf.Sin(t * 5f + phase) * bob * (1f - k);           // bob fades out on approach
            Place(b, p);
            bool gliding = k > 0.85f;
            b.sprite = gliding ? fly1 : ((int)(t * flap) % 2 == 0 ? fly1 : fly2);
            yield return null;
        }
        if (b != null) Place(b, to);
    }

    IEnumerator Fade(SpriteRenderer b, float from, float to, float dur)
    {
        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            if (b == null) yield break;
            fade[b] = Mathf.Lerp(from, to, t / dur);
            yield return null;
        }
        if (b != null) fade[b] = to;
    }

    // art pixel (x right, y down, 320x180) -> world, snapped to whole art pixels
    void Place(SpriteRenderer b, Vector2 art)
    {
        float x = Mathf.Round(art.x), y = Mathf.Round(art.y);
        b.transform.position = new Vector3((x - 160f) / 18f, (90f - y) / 18f, 0.5f);   // z 0.5: behind the hunter
    }

    Vector2 SidePoint(int side)
    {
        return new Vector2(side < 0 ? -6f : 326f, Random.Range(55f, 95f));
    }

    static float WireY(int si, float x)
    {
        Vector4 s = spans[si];
        float t = (x - s.x) / Mathf.Max(1f, s.z - s.x);
        return s.y + (s.w - s.y) * t + 4f * Sag * t * (1f - t);
    }

    bool PickWireSpot(out int si, out float x)
    {
        for (int tries = 0; tries < 12; tries++)
        {
            if (taken.Count > 0 && Random.value < clumpChance)
            {
                Vector2 near = taken[Random.Range(0, taken.Count)];        // doves bunch up on a wire
                si = (int)near.x;
                x = near.y + (Random.value < 0.5f ? -1f : 1f) * Random.Range(4, 8);
            }
            else
            {
                si = Random.Range(0, spans.Length);
                x = Random.Range(spans[si].x + 5f, spans[si].z - 5f);
            }
            x = Mathf.Round(x);
            Vector4 s = spans[si];
            if (x < s.x + 4f || x > s.z - 4f) continue;                    // not right on a pole
            bool free = true;
            foreach (Vector2 o in taken)
                if (Mathf.Abs(o.y - x) < 4f && Mathf.Abs(WireY((int)o.x, o.y) - WireY(si, x)) < 2f) { free = false; break; }
            if (free) return true;
        }
        si = 0; x = 0; return false;
    }
}
