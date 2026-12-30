using System.Collections.Generic;
using UnityEngine;

// The spring river look for Turtle Drift. KelpSpawner adds this when its River Art box is ticked
// (untick it to get the old kelp sea back). Art loads from Resources/River (Tools/art/export_turtle_river.py).
//  - Swaps the three parallax layers for the river layers (same scrolling, new pictures).
//  - The water surface is a ceiling: the turtle can poke its head up but not leave the water.
//  - Builds each obstacle pair: a top piece (floating at the surface or reaching in from the bank) and a
//    bottom piece (on the riverbed), picked so the gap between them is fair. They sway or bob.
//  - Sends harmless critters (and now and then a rare sight) past at two depths behind the riverbed layers.
public class RiverArt : MonoBehaviour
{
    const float PPU = 18f;
    const int SWAY = 32, SWIM = 16;           // frame counts (Tools/art/export_turtle_river.py)

    [Header("Water")]
    [Tooltip("Tea-colored blackwater creek (Resources/RiverBlack). Untick for the clear spring river (Resources/River).")]
    public bool blackwater = true;
    public int waterlineRow = 49;             // waterline, in art pixels from the top of the far picture
    public int farRaisePx = 18;               // far picture sits this much higher (less sky, more water)
    public int midRaisePx = 7;                // middle riverbed sits this much higher (its bottom stays behind the near layer)
    public float swimForceScale = 0.8f;       // smaller strokes than the kelp game, to suit the shorter water
    public float ceilingBelowWater = 0.75f;   // the turtle's center stays this far under the waterline (units)
    public float turtleStartY = 0.5f;
    public float turtleScale = 0.675f;        // smaller turtle (and hit box) than the kelp game, easier to steer
    public float fallScale = 1.1f;            // the turtle sinks this much faster than in the kelp game
    public float midSpeed = 0.5f;             // middle riverbed scroll speed (near layer = 1)

    [Header("Obstacles")]
    public float gapMin = 3.5f;               // open water between top and bottom piece (units); turtle hit box is 1 tall
    public float gapMax = 5.0f;
    public int easyStart = 12;                // the first obstacles are one piece only, and never the gator or moss
    public int bankReachPx = 90;              // bank pieces (moss, limb) never hang lower than this below the screen top (px)
    public float hitBoxShrink = 0.78f;        // hit outlines are this much of the art, so brushing a tip is OK
    public float swayFps = 8f;                // 32 sway frames: one gentle sway every 4 s
    public float swimFps = 8.3f;              // 16 swim frames: one lazy tail beat every 1.9 s

    [Header("Light and life")]
    public int maxBeams = 3;                  // light through canopy gaps
    public Vector2 beamEvery = new Vector2(2.5f, 6f);
    public float beamBrightness = 1f;
    public int speckCount = 80;               // tiny drifting specks in the water
    public float splashSpeed = 1f;            // turtle must hit the surface at least this fast to splash

    [Header("Critters")]
    [Range(0, 1)] public float hidingFishChance = 0.35f;   // share of obstacles with fish lurking behind them
    [Range(0, 1)] public float dartChance = 0.3f;
    [Range(0, 1)] public float minnowSchoolChance = 0.3f; // share of those lurkers that are a school of minnows instead
    public Vector2Int minnowCount = new Vector2Int(3, 12);  // fish per school          // share of those fish that bolt when the turtle comes (the rest stay put)
    public Vector2 dartDistance = new Vector2(1.5f, 3.5f); // hiding fish bolt when the turtle gets this close (units)
    public int maxCritters = 7;
    public Vector2 critterEvery = new Vector2(0.8f, 2.2f);   // seconds between critters (random in this range)
    public Vector2 rareEvery = new Vector2(4f, 8f);      // seconds between rare sights (wreck, dugout, ...)
    [Range(0, 1)] public float minnowChance = 0.15f;      // share of critters that are a school of minnows
    [Range(0, 1)] public float hoverChance = 0.3f;        // share of fish that just hang in the water

    enum Kind { Float, Bank, Bottom }

    class Piece
    {
        public string name; public int frames; public Kind kind; public int anchor; public bool mirror; public float fps;
        public Sprite[] sprites;
        public Piece(string n, int f, Kind k, int a = 0, bool m = true, float fps = 0f)
        { name = n; frames = f; kind = k; anchor = a; mirror = m; this.fps = fps; }
        public float H => sprites[0].rect.height / PPU;
        public float W => sprites[0].rect.width / PPU;
    }

    // anchor: Float = the row (art px from the top of the sprite) that sits on the waterline;
    //         Bank  = how far above the top of the screen the sprite's top starts (px)
    readonly List<Piece> tops = new List<Piece>
    {
        new Piece("hang_snag", 0, Kind.Float, 5),           // wood: still
        new Piece("hang_rootwad", 0, Kind.Float, 15),
        new Piece("hang_hyacinth", SWAY, Kind.Float, 21),
        new Piece("alligator", SWIM, Kind.Float, 10, false, -1f),
        new Piece("hang_limb", 0, Kind.Bank, 8),
        new Piece("hang_moss", SWAY, Kind.Bank, 4),
    };
    readonly List<Piece> bottoms = new List<Piece>
    {
        new Piece("eelgrass_tall", SWAY, Kind.Bottom),
        new Piece("eelgrass_short", SWAY, Kind.Bottom),
        new Piece("stand_knees", 0, Kind.Bottom),
        new Piece("stand_stump", 0, Kind.Bottom),
        new Piece("stand_logs", 0, Kind.Bottom),
    };

    KelpSpawner spawner;
    Camera cam;
    Rigidbody2D turtle;
    ParallaxLoop farLoop, midLoop, nearLoop;
    SpriteRenderer[] surfaceParts;
    SpriteRenderer turtleSr;
    Dictionary<string, Sprite> turtleSwap;
    Sprite[] surfaceFrames;
    float beamTimer, nextSplash;
    int spawned;
    Transform lastPair; float lastHalf;
    readonly List<GameObject> beams = new List<GameObject>();
    float top, floor, waterY;
    float critterTimer, rareTimer;
    readonly List<Transform> critters = new List<Transform>();

    void Awake()
    {
        folder = blackwater ? "RiverBlack/" : "River/";
        spawner = GetComponent<KelpSpawner>();
        cam = Camera.main;
        top = cam.transform.position.y + cam.orthographicSize;
        floor = cam.transform.position.y - cam.orthographicSize;
        waterY = top - (waterlineRow - farRaisePx) / PPU;

        foreach (Piece p in tops) Load(p);
        foreach (Piece p in bottoms) Load(p);
        SwapLayers();

        TurtleController t = FindFirstObjectByType<TurtleController>();
        if (t != null)
        {
            turtle = t.GetComponent<Rigidbody2D>();
            Vector3 pos = t.transform.position;
            t.transform.position = new Vector3(pos.x, turtleStartY, pos.z);   // before its Start() saves the spot
            t.swimForce *= swimForceScale;
            t.fartChance /= 3f;     // heavier turtle, more taps: a third as many double-tap farts
            t.transform.localScale *= turtleScale;
            turtle.gravityScale *= fallScale;
            // the turtle redrawn at his on-screen size (brown in blackwater): same frame names as his real sheets,
            // swapped in by name after the Animator sets each frame
            turtleSr = t.GetComponentInChildren<SpriteRenderer>();
            turtleSwap = new Dictionary<string, Sprite>();
            foreach (Sprite sp in Resources.LoadAll<Sprite>(folder.TrimEnd('/')))
                if (sp.name.StartsWith("turtle_")) turtleSwap[sp.name] = sp;
        }
        // the old background bubbles are replaced by the drifting specks (the turtle's own bubbles stay)
        foreach (string n in new[] { "Bubbles_Far", "Bubbles_Foreground" })
        {
            GameObject b = GameObject.Find(n);
            if (b != null) b.SetActive(false);
        }
        // bubbles stop at the surface: the turtle's pop there, the background ones are cut off there
        Sprite[] warmBubbles = null;
        if (blackwater)
        {
            // amber bubbles for tea-colored water (same three sizes, same order)
            List<Sprite> wb = new List<Sprite>(Resources.LoadAll<Sprite>("RiverBlack/bubbles_sheet"));
            wb.Sort((x, y) => string.CompareOrdinal(x.name, y.name));
            if (wb.Count > 0) warmBubbles = wb.ToArray();
        }
        foreach (TurtleBubbles tb in FindObjectsByType<TurtleBubbles>(FindObjectsSortMode.None))
        {
            tb.surfaceY = waterY;
            if (warmBubbles != null && tb.bubbleSprites != null && tb.bubbleSprites.Length == warmBubbles.Length)
                tb.bubbleSprites = warmBubbles;
            // the smaller turtle gets fewer, smaller bubbles: drop the biggest size (asks for it get the medium one)
            if (tb.bubbleSprites != null && tb.bubbleSprites.Length > 2)
                tb.bubbleSprites = new[] { tb.bubbleSprites[0], tb.bubbleSprites[1] };
            tb.minBubbles = 1; tb.maxBubbles = 2; tb.fartBubbles = 4;
            tb.puffChance = 0.35f;   // only about one stroke in three makes bubbles
        }
        foreach (ParticleSystem ps in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            ps.gameObject.AddComponent<SurfacePop>().surfaceY = waterY;
        MakeSurfaceLine();
        MakeSpecks();
        beamTimer = 0.5f;

        critterTimer = Random.Range(1f, 3f);
        rareTimer = Random.Range(rareEvery.x, rareEvery.y);
    }

    static string folder = "River/";
    static Sprite Get(string name)
    {
        Sprite s = Resources.Load<Sprite>(folder + name);
        if (s == null) Debug.LogError("RiverArt: missing sprite " + folder + name);
        return s;
    }

    static Sprite[] Frames(string name, int count)
    {
        if (count == 0) return new[] { Get(name) };
        Sprite[] f = new Sprite[count];
        for (int i = 0; i < count; i++) f[i] = Get(name + "_" + i);
        return f;
    }

    void Load(Piece p) { p.sprites = Frames(p.name, p.frames); }

    // ---------- background layers ----------

    void SwapLayers()
    {
        foreach (ParallaxLoop loop in FindObjectsByType<ParallaxLoop>(FindObjectsSortMode.None))
        {
            SpriteRenderer sr0 = loop.part0.GetComponent<SpriteRenderer>();
            string old = sr0.sprite != null ? sr0.sprite.name : "";
            string layer;
            if (old.StartsWith("far")) { layer = "layer_far"; farLoop = loop; }
            else if (old.StartsWith("sand")) { layer = "layer_mid"; midLoop = loop; loop.speedMultiplier = midSpeed; }
            else { layer = "layer_near"; nearLoop = loop; loop.baseSpeed = 1f; loop.speedMultiplier = 1f; }   // exactly the obstacles' speed
            loop.overlap = 1f / PPU;   // copies overlap by exactly 1 px (the pictures repeat their first column at the end):
                                       // whole pixels, so they never jitter, and no gap column can show between them

            Sprite s = Get(layer);
            float h = s.rect.height / PPU;
            float y = layer == "layer_far" ? farRaisePx / PPU                // far fills the screen (raised)
                    : layer == "layer_mid" ? floor + h / 2f + midRaisePx / PPU     // middle sits higher
                    : floor + h / 2f;                                             // near sits on the floor
            Transform[] parts = { loop.part0, loop.part1, loop.part2 };
            for (int i = 0; i < 3; i++)
            {
                parts[i].GetComponent<SpriteRenderer>().sprite = s;
                parts[i].localScale = Vector3.one;
                Vector3 p = parts[i].position;
                parts[i].position = new Vector3(i == 0 ? -s.rect.width / PPU / 2f : p.x, y, p.z);   // ParallaxLoop lines the rest up from part0
            }
        }
    }

    // the water surface seen from the side: a wavy light line in front of everything, scrolling with the near layer
    void MakeSurfaceLine()
    {
        surfaceFrames = Frames("surface_line", 8);
        Sprite s = surfaceFrames[0];
        if (s == null) return;
        surfaceParts = new SpriteRenderer[3];
        GameObject holder = new GameObject("SurfaceLine");
        Transform[] parts = new Transform[3];
        float w = s.rect.width / PPU;
        for (int i = 0; i < 3; i++)
        {
            GameObject go = new GameObject("SurfaceLine_" + i);
            go.transform.SetParent(holder.transform, false);
            go.transform.position = new Vector3(i * (w - 1f / PPU) + 0.5f / PPU, waterY - 0.5f / PPU, -4f);   // in front of obstacles and turtle (odd width: half-pixel center)
            surfaceParts[i] = go.AddComponent<SpriteRenderer>();
            surfaceParts[i].sprite = s;
            parts[i] = go.transform;
        }
        ParallaxLoop loop = holder.AddComponent<ParallaxLoop>();
        loop.part0 = parts[0]; loop.part1 = parts[1]; loop.part2 = parts[2];
        loop.spawner = spawner;
        loop.baseSpeed = 1f; loop.speedMultiplier = 1f; loop.overlap = 1f / PPU;
    }

    // Pixel grid: things that move with a layer start on that layer's pixel grid, so both round to the same screen
    // pixel every frame and never jitter against each other. Odd-sized sprites sit half a pixel over (center pivot).
    // a whole-pixel line on a layer's grid (its part0 center is half a pixel over when the picture is odd-sized)
    public static float GridBase(ParallaxLoop layer)
    {
        if (layer == null) return 0f;
        int w = Mathf.RoundToInt(layer.part0.GetComponent<SpriteRenderer>().sprite.rect.width);
        return layer.part0.position.x - (w % 2) * 0.5f / PPU;
    }

    float Align(float x, ParallaxLoop layer, float sizePx)
    {
        float b = GridBase(layer);
        float odd = (Mathf.RoundToInt(sizePx) % 2) * 0.5f;
        return b + (Mathf.Round((x - b) * PPU - odd) + odd) / PPU;
    }

    public static float SnapY(float y, float sizePx)
    {
        float odd = (Mathf.RoundToInt(sizePx) % 2) * 0.5f;
        return (Mathf.Round(y * PPU - odd) + odd) / PPU;
    }

    float LayerSpeed(ParallaxLoop loop)
    {
        return loop == null ? spawner.scrollSpeed * 0.5f : loop.baseSpeed * spawner.scrollSpeed * loop.speedMultiplier;
    }

    // ---------- the water surface is a ceiling ----------

    void LateUpdate()
    {
        if (turtle == null) return;
        if (turtleSwap != null && turtleSr != null && turtleSr.sprite != null
            && turtleSwap.TryGetValue(turtleSr.sprite.name, out Sprite bw) && bw != turtleSr.sprite)
            turtleSr.sprite = bw;
        float ceiling = waterY - ceilingBelowWater;
        if (turtle.position.y > ceiling)
        {
            turtle.position = new Vector2(turtle.position.x, ceiling);
            turtle.transform.position = new Vector3(turtle.transform.position.x, ceiling, turtle.transform.position.z);
            if (turtle.linearVelocity.y > splashSpeed && Time.time > nextSplash)
            {
                Splash(turtle.position.x + 0.3f);
                nextSplash = Time.time + 0.6f;
            }
            if (turtle.linearVelocity.y > 0f) turtle.linearVelocity = new Vector2(turtle.linearVelocity.x, 0f);
        }
    }

    // ---------- obstacles ----------

    // Called by KelpSpawner instead of building kelp.
    public void SpawnObstacles(float x, float z)
    {
        // try random pairs until the gap between them is fair
        for (int tries = 0; tries < 60; tries++)
        {
            bool easy = spawned < easyStart;
            Piece t, b;
            if (easy)
            {
                // warm-up: a single top or bottom piece, never the gator or the long moss
                t = null; b = null;
                if (Random.value < 0.5f)
                {
                    t = tops[Random.Range(0, tops.Count)];
                    if (t.name == "alligator" || t.name == "hang_moss") continue;
                }
                else b = bottoms[Random.Range(0, bottoms.Count)];
            }
            else
            {
                t = Random.value < 0.15f ? null : tops[Random.Range(0, tops.Count)];
                b = (t != null && Random.value < 0.15f) ? null : bottoms[Random.Range(0, bottoms.Count)];
            }

            float raise = 0f;                                    // bank pieces can sit higher, and long ones always do
            if (t != null && t.kind == Kind.Bank)
            {
                int minRaise = Mathf.Max(0, Mathf.RoundToInt(t.H * PPU) - t.anchor - bankReachPx);
                raise = Random.Range(minRaise, minRaise + 40) / PPU;
            }
            float sink = b != null ? Random.Range(0, Mathf.RoundToInt(b.H * PPU * 0.35f)) / PPU : 0f;   // bottom pieces sink into the bed

            float topLow = waterY;
            float topCenter = 0f;
            if (t != null)
            {
                float spriteTop = t.kind == Kind.Float ? waterY + t.anchor / PPU : top + t.anchor / PPU + raise;
                topCenter = spriteTop - t.H / 2f;
                topLow = spriteTop - t.H;
            }
            float bottomHigh = floor;
            float bottomCenter = 0f;
            if (b != null)
            {
                bottomHigh = floor - sink + b.H;
                bottomCenter = floor - sink + b.H / 2f;
            }

            float gap = topLow - bottomHigh;
            if (gap < gapMin || (!easy && gap > gapMax)) continue;

            // wide pieces (the gator) start far enough right to slide in, not pop in
            float half = Mathf.Max(t != null ? t.W / 2f : 0f, b != null ? b.W / 2f : 0f) + 0.7f;
            float edge = cam.orthographicSize * cam.aspect;
            GameObject pair = new GameObject("RiverObstacles");
            float px = Mathf.Max(x, edge + half);
            if (lastPair != null) px = Mathf.Max(px, lastPair.position.x + lastHalf + half + 1f);   // never crowd the last pair
            pair.transform.position = new Vector3(Align(px, nearLoop, 0f), 0f, z);   // obstacles move with the near layer
            lastPair = pair.transform; lastHalf = half;
            if (t != null) MakeObstacle(pair.transform, t, topCenter);
            if (b != null) MakeObstacle(pair.transform, b, bottomCenter);
            pair.AddComponent<KelpMover>().destroyX = -(edge + half + 0.5f);   // moves, scores when passed, cleared on a lost life
            if (Random.value < hidingFishChance) HideFish(pair.transform, t, topLow, b, bottomHigh);
            spawned++;
            return;
        }
    }

    // 1-3 fish lurking just behind an obstacle; they bolt when the turtle comes close
    void HideFish(Transform pair, Piece t, float topLow, Piece b, float bottomHigh)
    {
        if (t == null && b == null) return;
        if (Random.value < minnowSchoolChance)
        {
            // a school of minnows milling about behind the obstacle; it bursts away when the turtle comes
            GameObject sc = new GameObject("MinnowSchool");
            sc.transform.SetParent(pair, false);
            sc.transform.localPosition = new Vector3(Mathf.Round(Random.Range(-1f, 1f) * PPU) / PPU,
                                                     SnapY(Random.Range(floor + 1.5f, waterY - 1.2f), 0f), 0.3f);
            sc.AddComponent<MinnowSchool>().Setup(Get("minnow_near"), Random.Range(minnowCount.x, minnowCount.y + 1),
                Random.value < 0.5f, turtle != null ? turtle.transform : null, Random.Range(dartDistance.x, dartDistance.y) + 0.5f,
                floor + 0.5f, waterY - 0.5f);
            return;
        }
        string[] fish = { "shoal_bass", "sunfish", "sunfish", "gar" };
        int n = Random.Range(1, 3);
        for (int i = 0; i < n; i++)
        {
            bool low = b != null && (t == null || Random.value < 0.6f);
            float y = low ? Random.Range(floor + 1.2f, bottomHigh - 0.4f) : Random.Range(topLow + 0.4f, waterY - 0.8f);
            Sprite[] frames = Frames(fish[Random.Range(0, fish.Length)] + "_mid", SWIM);
            GameObject go = new GameObject("HidingFish");
            go.transform.SetParent(pair, false);
            Rect r = frames[0].rect;
            float ox = (Mathf.Round(Random.Range(-1f, 1f) * PPU) + (Mathf.RoundToInt(r.width) % 2) * 0.5f) / PPU;
            go.transform.localPosition = new Vector3(ox, SnapY(y, r.height), 0.3f);   // just behind the obstacle pieces
            go.transform.localScale = new Vector3(Random.value < 0.5f ? 1f : -1f, 1f, 1f);
            go.AddComponent<SpriteRenderer>().sprite = frames[0];
            go.AddComponent<KelpSway>().Setup(frames, swimFps * 0.6f);              // resting: slow tail
            if (Random.value < dartChance)
                go.AddComponent<Darter>().Setup(turtle != null ? turtle.transform : null,
                    Random.Range(dartDistance.x, dartDistance.y), floor + 0.6f, waterY - 0.6f);
        }
    }

    void MakeObstacle(Transform parent, Piece p, float centerY)
    {
        GameObject go = new GameObject(p.name);
        go.transform.SetParent(parent, false);
        bool flip = p.mirror && Random.value < 0.5f;
        Rect r = p.sprites[0].rect;
        float ox = (Mathf.Round(Random.Range(-0.6f, 0.6f) * PPU) + (Mathf.RoundToInt(r.width) % 2) * 0.5f) / PPU;
        go.transform.localPosition = new Vector3(ox, SnapY(centerY, r.height), 0f);
        go.transform.localScale = new Vector3(flip ? -1f : 1f, 1f, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = p.sprites[0];

        // hit outline traced from the art, pulled in a little toward the middle
        PolygonCollider2D poly = go.AddComponent<PolygonCollider2D>();
        for (int i = 0; i < poly.pathCount; i++)
        {
            Vector2[] pts = poly.GetPath(i);
            for (int j = 0; j < pts.Length; j++) pts[j] *= hitBoxShrink;
            poly.SetPath(i, pts);
        }

        if (p.sprites.Length > 1)
            go.AddComponent<KelpSway>().Setup(p.sprites, p.fps < 0f ? swimFps : swayFps);
    }

    // ---------- critters and rare sights ----------

    void Update()
    {
        critters.RemoveAll(c => c == null);
        beams.RemoveAll(b => b == null);

        if (surfaceParts != null)
        {
            Sprite f = surfaceFrames[(int)(Time.time * 6f) % surfaceFrames.Length];   // waves roll along the line
            foreach (SpriteRenderer sr in surfaceParts) sr.sprite = f;
        }

        beamTimer -= Time.deltaTime;
        if (beamTimer <= 0f)
        {
            beamTimer = Random.Range(beamEvery.x, beamEvery.y);
            if (beams.Count < maxBeams) SpawnBeam();
        }

        critterTimer -= Time.deltaTime;
        if (critterTimer <= 0f)
        {
            critterTimer = Random.Range(critterEvery.x, critterEvery.y);
            if (critters.Count < maxCritters) SpawnCritter();
        }

        rareTimer -= Time.deltaTime;
        if (rareTimer <= 0f)
        {
            rareTimer = Random.Range(rareEvery.x, rareEvery.y);
            SpawnRare();
        }
    }

    // far: behind the middle riverbed layer (z between far and mid). mid: between the middle and near layers.
    const float FarZ = -0.5f, MidZ = -1.5f, FarFishZ = -1.2f;   // far fish swim just in front of the middle layer

    void SpawnCritter()
    {
        string[] fish = { "shoal_bass", "shoal_bass", "sunfish", "sunfish", "gar" };
        if (Random.value < 0.15f)
        {
            SpawnGround("crayfish_near", true);   // creeps along the front sand, shoots off backward when the turtle comes
            return;
        }
        if (Random.value < minnowChance)
        {
            // a school of minnows out in the middle water, drifting by (they never bolt, they're far away)
            float layerSpeed = LayerSpeed(midLoop);
            bool right = Random.value < 0.5f;
            float sw = Random.Range(0.4f, 0.9f);
            float signed = Random.value < hoverChance ? 0f : (right ? layerSpeed + sw * 0.7f : -sw);
            GameObject sc = new GameObject("MinnowSchool");
            sc.transform.position = new Vector3(Align(signed - layerSpeed > 0f ? -11f : 11f, midLoop, 0f),
                                                SnapY(Random.Range(floor + 38f / PPU + 0.8f, waterY - 1.2f), 0f), MidZ);
            sc.AddComponent<MinnowSchool>().Setup(Get("minnow_mid"), Random.Range(minnowCount.x, minnowCount.y + 1),
                right, null, 0f, floor + 0.5f, waterY - 0.5f);
            sc.AddComponent<RiverCritter>().Setup(this, midLoop, signed, true, 0f);
            critters.Add(sc.transform);
            return;
        }
        string n = fish[Random.Range(0, fish.Length)];
        bool far = Random.value < 0.5f;
        Sprite[] frames = Frames(n + (far ? "_far" : "_mid"), SWIM);
        // far fish stay above the middle layer's top, mid fish above the near layer's top
        float lowY = floor + (far ? 50f : 38f) / PPU + 0.5f;
        float y = Random.Range(lowY, waterY - 1f);
        Launch(n, frames, far ? FarFishZ : MidZ, y, midLoop, Random.Range(0.4f, 1.1f), true);
    }

    void SpawnRare()
    {
        if (Random.value < 0.35f)
        {
            SpawnGround(Random.value < 0.5f ? "mussels_near" : "mussel_lure_near", false);   // mussels on the front sand
            return;
        }
        string[] bed = { "wreck_mid", "dugout_mid" };
        // something on the riverbed, half hidden behind the near layer
        Sprite s = Get(bed[Random.Range(0, bed.Length)]);
        float y = floor + Random.Range(16, 22) / PPU + s.rect.height / PPU / 2f;   // keel buried in the sand behind the near layer
        Launch(s.name, new[] { s }, MidZ, y, midLoop, 0f, false);
    }

    // a critter on the front sand, in front of the near layer (behind the obstacles), riding along with it
    void SpawnGround(string name, bool flees)
    {
        Sprite[] frames = flees ? Frames(name, 4) : new[] { Get(name) };   // the crayfish has 4 scuttle frames
        Sprite s = frames[0];
        if (s == null) return;
        Rect r = s.rect;
        float x = cam.orthographicSize * cam.aspect + r.width / PPU / 2f + 0.5f;
        float y = floor + Random.Range(7, 14) / PPU + r.height / PPU / 2f;
        GameObject go = new GameObject("Ground_" + name);
        go.transform.position = new Vector3(Align(x, nearLoop, r.width), SnapY(y, r.height), -2.6f);
        if (flees) go.transform.localScale = new Vector3(-1f, 1f, 1f);   // crayfish faces the incoming turtle (art faces right)
        go.AddComponent<SpriteRenderer>().sprite = s;
        if (frames.Length > 1) go.AddComponent<KelpSway>().Setup(frames, 8f);
        go.AddComponent<Crawler>().Setup(this, nearLoop, flees ? 0.2f : 0f, flees, turtle != null ? turtle.transform : null,
                                         Random.Range(dartDistance.x, dartDistance.y) + 1f);
        critters.Add(go.transform);
    }

    void Launch(string name, Sprite[] frames, float z, float y, ParallaxLoop layer, float swim, bool drift)
    {
        // three ways to move: hang still in the water (drifts by with the background), swim left with the
        // current, or swim right upstream fast enough to really cross the screen left to right
        bool facesRight = Random.value < 0.5f;
        float signed = 0f;
        if (swim > 0f && Random.value >= hoverChance)
            signed = facesRight ? LayerSpeed(layer) + swim * 0.7f : -swim;
        float net = signed - LayerSpeed(layer);
        float startX = net > 0f ? -12f : 12f;                               // enter from the side it moves away from
        GameObject go = new GameObject("Critter_" + name);
        Rect fr = frames[0].rect;
        go.transform.position = new Vector3(Align(startX, layer, fr.width), SnapY(y, fr.height), z);
        go.transform.localScale = new Vector3(facesRight ? 1f : -1f, 1f, 1f);   // art faces right
        go.AddComponent<SpriteRenderer>().sprite = frames[0];
        if (frames.Length > 1) go.AddComponent<KelpSway>().Setup(frames, swimFps);
        RiverCritter c = go.AddComponent<RiverCritter>();
        c.Setup(this, layer, signed, drift, fr.height);
        critters.Add(go.transform);
    }

    public float SpeedOf(ParallaxLoop layer) => LayerSpeed(layer);

    // ---------- light, specks, splash ----------

    // a shaft of light through a gap in the canopy: fades in, flickers like leaves moving overhead, fades out
    void SpawnBeam()
    {
        Sprite s = Get("light_beam_" + Random.Range(0, 3));
        if (s == null) return;
        float h = s.rect.height / PPU;
        GameObject go = new GameObject("LightBeam");
        go.transform.position = new Vector3(Random.Range(-6f, 10f), SnapY(waterY - h / 2f, s.rect.height), -2.5f);   // in front of the riverbed, behind obstacles
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.color = new Color(1f, 1f, 1f, 0f);
        go.AddComponent<LightBeam>().Setup(this, farLoop, Random.Range(6f, 11f), beamBrightness);
        beams.Add(go);
    }

    static Sprite pixel;
    static Sprite Pixel()
    {
        if (pixel != null) return pixel;
        Texture2D tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
        tex.SetPixel(0, 0, Color.white); tex.Apply();
        pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), PPU);
        return pixel;
    }

    // tiny pale specks hanging in the water at two depths; they scroll with their layer and wobble slowly
    void MakeSpecks()
    {
        GameObject holder = new GameObject("Specks");
        for (int i = 0; i < speckCount; i++)
        {
            bool near = i % 3 == 0;
            GameObject go = new GameObject("Speck");
            go.transform.SetParent(holder.transform, false);
            go.transform.position = new Vector3(Random.Range(-9.5f, 9.5f), Random.Range(floor + 1f, waterY - 0.2f), near ? -2.6f : -1.2f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Pixel();
            Color c = blackwater ? new Color(0.95f, 0.82f, 0.55f) : new Color(0.86f, 0.96f, 0.9f);   // gold or pale specks
            c.a = near ? Random.Range(0.45f, 0.75f) : Random.Range(0.2f, 0.4f);
            sr.color = c;
            go.AddComponent<Speck>().Setup(this, near ? nearLoop : midLoop, floor + 1f, waterY - 0.2f);
        }
    }

    // a few drops thrown up where the turtle hits the surface
    void Splash(float x)
    {
        for (int i = 0; i < 9; i++)
        {
            GameObject go = new GameObject("Drop");
            go.transform.position = new Vector3(x + Random.Range(-0.35f, 0.35f), waterY, -4.5f);
            if (Random.value < 0.3f) go.transform.localScale = new Vector3(2f, 2f, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Pixel();
            sr.color = blackwater ? new Color32(236, 220, 180, 255) : new Color32(228, 246, 240, 255);
            go.AddComponent<Drop>().Setup(this, nearLoop, new Vector2(Random.Range(-1.3f, 1.3f), Random.Range(2.2f, 4.2f)), waterY);
        }
    }
}

// Moves a critter or rare sight: scrolls with its layer, swims on its own, drifts a pixel up and down.
public class RiverCritter : MonoBehaviour
{
    RiverArt river;
    ParallaxLoop layer;
    float swim, baseY, phase, heightPx;
    bool drift;

    public void Setup(RiverArt r, ParallaxLoop l, float swimSpeed, bool driftUpDown, float spriteHeightPx)
    {
        river = r; layer = l; swim = swimSpeed; drift = driftUpDown; heightPx = spriteHeightPx;
        baseY = transform.position.y; phase = Random.Range(0f, 10f);
    }

    void Update()
    {
        Vector3 p = transform.position;
        p.x += (swim - river.SpeedOf(layer)) * Time.deltaTime;
        if (drift) p.y = RiverArt.SnapY(baseY + Mathf.Sin((Time.time + phase) * 2f * Mathf.PI / 7.7f) / 18f, heightPx);   // whole-pixel bob
        transform.position = p;
        if (p.x < -14f || p.x > 14f) Destroy(gameObject);
    }
}

// Background bubbles (Particle System): any bubble that reaches the water surface is gone.
public class SurfacePop : MonoBehaviour
{
    public float surfaceY;
    ParticleSystem ps;
    ParticleSystem.Particle[] buf;

    void Awake() { ps = GetComponent<ParticleSystem>(); }

    void LateUpdate()
    {
        if (ps == null) return;
        int max = ps.main.maxParticles;
        if (buf == null || buf.Length < max) buf = new ParticleSystem.Particle[max];
        int n = ps.GetParticles(buf);
        bool local = ps.main.simulationSpace == ParticleSystemSimulationSpace.Local;
        bool changed = false;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = local ? transform.TransformPoint(buf[i].position) : buf[i].position;
            if (p.y > surfaceY) { buf[i].remainingLifetime = 0f; changed = true; }
        }
        if (changed) ps.SetParticles(buf, n);
    }
}

// A shaft of light: drifts with the far layer, fades in, flickers, fades out.
// It copies the far layer's own movement each frame (not just its speed), so the two always land on the same
// screen pixels and the beam never steps out of time with the trees behind it.
public class LightBeam : MonoBehaviour
{
    ParallaxLoop layer; SpriteRenderer sr;
    float life, t, peak, p1, p2, lastRef, wrap;

    public void Setup(RiverArt r, ParallaxLoop l, float lifetime, float brightness)
    {
        layer = l; life = lifetime; peak = brightness; sr = GetComponent<SpriteRenderer>();
        p1 = Random.Range(0f, 10f); p2 = Random.Range(0f, 10f);
        if (layer != null)
        {
            lastRef = layer.part0.position.x;
            wrap = 3f * (layer.part0.GetComponent<SpriteRenderer>().sprite.rect.width / 18f - layer.overlap);   // part0's loop jump
            // start exactly on the layer's pixel grid (odd-width beams sit half a pixel over: center pivot)
            float b = RiverArt.GridBase(layer);
            float odd = (Mathf.RoundToInt(sr.sprite.rect.width) % 2) * 0.5f;
            transform.position = new Vector3(b + (Mathf.Round((transform.position.x - b) * 18f - odd) + odd) / 18f,
                                             transform.position.y, transform.position.z);
        }
    }

    void Update()
    {
        t += Time.deltaTime;
        float fade = Mathf.Min(Mathf.SmoothStep(0f, 1f, t / 2f), Mathf.SmoothStep(0f, 1f, (life - t) / 2.5f));
        float flicker = 0.8f + 0.12f * Mathf.Sin(t * 1.7f + p1) + 0.08f * Mathf.Sin(t * 3.3f + p2);   // leaves moving overhead
        sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(fade * flicker * peak));
        if (layer != null)
        {
            float d = layer.part0.position.x - lastRef;
            if (d > wrap / 2f) d -= wrap;                            // part0 looped to the right end: not a real move
            lastRef = layer.part0.position.x;
            transform.position += new Vector3(d, 0f, 0f);
        }
        if (t >= life) Destroy(gameObject);
    }
}

// A speck in the water: scrolls with its layer, wobbles, wraps around to the right side.
public class Speck : MonoBehaviour
{
    RiverArt river; ParallaxLoop layer;
    float low, high, baseY, phase, rate;

    public void Setup(RiverArt r, ParallaxLoop l, float lowY, float highY)
    {
        river = r; layer = l; low = lowY; high = highY;
        baseY = transform.position.y; phase = Random.Range(0f, 10f); rate = Random.Range(0.15f, 0.35f);
    }

    void Update()
    {
        Vector3 p = transform.position;
        p.x -= (river.SpeedOf(layer) + 0.1f) * Time.deltaTime;                  // a little faster than the bed: the current
        p.y = baseY + Mathf.Sin((Time.time + phase) * rate * 2f * Mathf.PI) * 0.15f;
        if (p.x < -9.8f) { p.x = 9.8f; baseY = Random.Range(low, high); }
        transform.position = p;
    }
}

// A splash drop: flies up, falls back, gone when it reaches the water again.
public class Drop : MonoBehaviour
{
    RiverArt river; ParallaxLoop layer;
    Vector2 v; float surface;

    public void Setup(RiverArt r, ParallaxLoop l, Vector2 velocity, float surfaceY)
    {
        river = r; layer = l; v = velocity; surface = surfaceY;
    }

    void Update()
    {
        v.y -= 14f * Time.deltaTime;
        Vector3 p = transform.position;
        p.x += (v.x - river.SpeedOf(layer)) * Time.deltaTime;
        p.y += v.y * Time.deltaTime;
        transform.position = p;
        if (v.y < 0f && p.y < surface) Destroy(gameObject);
    }
}

// A fish hiding behind an obstacle: rides along with it, then bolts away (forward, up or down) when the turtle
// gets close, tail beating fast, and swims off the screen.
public class Darter : MonoBehaviour
{
    Transform turtle; KelpSway sway;
    float trigger, low, high;
    bool darting; Vector2 v;

    public void Setup(Transform turtleTransform, float triggerDistance, float lowY, float highY)
    {
        turtle = turtleTransform; trigger = triggerDistance; low = lowY; high = highY;
        sway = GetComponent<KelpSway>();
    }

    void Update()
    {
        if (!darting)
        {
            if (turtle != null && transform.position.x - turtle.position.x < trigger) Dart();
            return;
        }
        v.x += Mathf.Sign(v.x) * 6f * Time.deltaTime;               // speeding up as it flees
        Vector3 p = transform.position + (Vector3)(v * Time.deltaTime);
        if (p.y < low || p.y > high) { v.y = 0f; p.y = Mathf.Clamp(p.y, low, high); }
        transform.position = p;
        if (p.x > 15f || p.x < -15f) Destroy(gameObject);
    }

    void Dart()
    {
        darting = true;
        transform.SetParent(null, true);                              // no longer rides with the obstacle
        if (Random.value < 0.35f)
        {
            // dive under the turtle and away behind it (left)
            transform.localScale = new Vector3(-1f, 1f, 1f);
            v = new Vector2(-Random.Range(4f, 6f), -Random.Range(1.5f, 3f));
        }
        else
        {
            // bolt ahead (right), a little up or down
            transform.localScale = new Vector3(1f, 1f, 1f);
            v = new Vector2(Random.Range(3f, 6f), Random.Range(-2.5f, 2.5f));
        }
        if (sway != null) sway.framesPerSecond *= 4f;                 // tail beating hard
    }
}

// Something on the front sand: rides with the near layer, may creep forward. A crayfish (flees) shoots off
// backward, tail first, in a quick hop when the turtle gets close, lands, and scampers away off the screen.
public class Crawler : MonoBehaviour
{
    RiverArt river; ParallaxLoop layer; Transform turtle; KelpSway legs;
    float walk, trigger, groundY, vx, vy, t;
    bool flees, fled, landed;

    public void Setup(RiverArt r, ParallaxLoop l, float walkSpeed, bool fleesTurtle, Transform turtleTransform, float triggerDistance)
    {
        river = r; layer = l; walk = walkSpeed; flees = fleesTurtle; turtle = turtleTransform; trigger = triggerDistance;
        groundY = transform.position.y;
        legs = GetComponent<KelpSway>();
    }

    void Update()
    {
        Vector3 p = transform.position;
        float scroll = river.SpeedOf(layer);
        if (flees && !fled && turtle != null && p.x - turtle.position.x < trigger)
        {
            fled = true; walk = 0f;
            if (legs != null) legs.framesPerSecond = 0f;              // legs tucked during the tail flip
            vx = Random.Range(6f, 8f);                                // tail flip: backward, away from the turtle
            vy = Random.Range(2.5f, 3.5f);
        }
        if (fled && !landed)
        {
            vx = Mathf.MoveTowards(vx, 2.5f, 10f * Time.deltaTime);
            vy -= 12f * Time.deltaTime;
            p.y += vy * Time.deltaTime;
            if (p.y <= groundY && vy < 0f)
            {
                p.y = groundY; landed = true; vx = Random.Range(2.5f, 3.5f);
                if (legs != null) legs.framesPerSecond = 20f;         // scampering: legs going fast
            }
        }
        if (landed)
        {
            // scamper: quick little steps, a pixel up and down, still backing away until it's off the screen
            t += Time.deltaTime;
            p.y = groundY + ((int)(t * 14f) % 2) / 18f;
        }
        p.x += (vx - walk - scroll) * Time.deltaTime;
        if (!fled) p.y = groundY;
        transform.position = p;
        if (p.x < -14f || p.x > 16f) Destroy(gameObject);
    }
}

// A school of minnows built from single 7x4 fish: random count and spacing, each fish wandering on its own
// (and turning now and then). With a turtle to watch, the school bursts away when it gets close: each fish a
// split second apart, most ahead (right), some diving down and back (left). Positions snap to whole pixels.
public class MinnowSchool : MonoBehaviour
{
    const float PPU = 18f;
    Transform[] fish; Vector2[] home, pos, vel; float[] seed, delay, face;
    Transform turtle; float trigger, low, high;
    bool dashing;

    public void Setup(Sprite sprite, int count, bool facingRight, Transform turtleTransform, float triggerDistance, float lowY, float highY)
    {
        turtle = turtleTransform; trigger = triggerDistance; low = lowY; high = highY;
        fish = new Transform[count]; home = new Vector2[count]; pos = new Vector2[count]; vel = new Vector2[count];
        seed = new float[count]; delay = new float[count]; face = new float[count];
        float spreadX = Random.Range(0.5f, 0.6f + count * 0.12f), spreadY = Random.Range(0.25f, 0.7f);
        for (int i = 0; i < count; i++)
        {
            GameObject go = new GameObject("Minnow");
            go.transform.SetParent(transform, false);
            go.AddComponent<SpriteRenderer>().sprite = sprite;
            face[i] = (facingRight ^ Random.value < 0.15f) ? 1f : -1f;   // a few face the other way
            go.transform.localScale = new Vector3(face[i], 1f, 1f);
            fish[i] = go.transform;
            home[i] = new Vector2(Random.Range(-spreadX, spreadX), Random.Range(-spreadY, spreadY));
            seed[i] = Random.Range(0f, 100f);
            pos[i] = Wander(i);
        }
        Update();
    }

    void Update()
    {
        if (!dashing)
        {
            for (int i = 0; i < fish.Length; i++)
            {
                // milling: each fish wanders slowly around its spot; it only turns when it clearly heads the other way
                Vector2 p = Wander(i);
                float speed = (p.x - pos[i].x) / Mathf.Max(Time.deltaTime, 0.001f);
                if (speed * face[i] < -0.25f) face[i] = -face[i];
                fish[i].localScale = new Vector3(face[i], 1f, 1f);
                pos[i] = p;
                fish[i].localPosition = new Vector3((Mathf.Round(p.x * PPU) + 0.5f) / PPU, Mathf.Round(p.y * PPU) / PPU, 0f);
            }
            if (turtle != null && trigger > 0f && transform.position.x - turtle.position.x < trigger) Dash();
            return;
        }

        bool any = false;
        for (int i = 0; i < fish.Length; i++)
        {
            if (fish[i] == null) continue;
            any = true;
            if (delay[i] > 0f) { delay[i] -= Time.deltaTime; continue; }
            vel[i].x += Mathf.Sign(vel[i].x) * 8f * Time.deltaTime;
            Vector3 w = fish[i].position + (Vector3)(vel[i] * Time.deltaTime);
            if (w.y < low || w.y > high) { vel[i].y = 0f; w.y = Mathf.Clamp(w.y, low, high); }
            fish[i].position = w;
            if (w.x < -15f || w.x > 15f) Destroy(fish[i].gameObject);
        }
        if (!any) Destroy(gameObject);
    }

    Vector2 Wander(int i)
    {
        float t = Time.time * 0.5f + seed[i];
        return home[i] + new Vector2((Mathf.PerlinNoise(t, seed[i]) - 0.5f) * 0.9f, (Mathf.PerlinNoise(seed[i], t) - 0.5f) * 0.45f);
    }

    void Dash()
    {
        dashing = true;
        transform.SetParent(null, true);                              // stop riding with the obstacle
        bool back = Random.value < 0.35f;                             // the whole school picks one way to go
        float vy = back ? -Random.Range(1f, 2.5f) : Random.Range(-2f, 2f);
        for (int i = 0; i < fish.Length; i++)
        {
            float dir = back ? -1f : 1f;
            vel[i] = new Vector2(dir * Random.Range(5f, 8f), vy + Random.Range(-0.8f, 0.8f));
            delay[i] = Random.Range(0f, 0.15f);
            fish[i].localScale = new Vector3(dir, 1f, 1f);
        }
    }
}
