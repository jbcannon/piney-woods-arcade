using System.Collections.Generic;
using UnityEngine;

// Pocket Gopher Dig: the board.
//  - Draws a soil picture in code: layers that change color with depth.
//    Three soil types (deep sandhill, clayey upland, shallow limestone); GopherGame picks one per level.
//  - Puts the level's sky picture (time of day, longleaf woods) behind the board.
//  - The top row of the grid is the surface (open air). The rest is soil.
//  - The gopher carves tunnels into it as it moves (Carve).
//  - BuildLevel (called by GopherGame) wipes the board and makes a new one:
//    soil, gopher, snakes in their chambers, limestone chunks.
//  - Keeps track of the snakes and rocks, and tells GopherGame about points and level clears.
// Positions are in art pixels from the board's bottom-left corner (the screen is 320 x 180).
public class GopherSoil : MonoBehaviour
{
    [Header("Board")]
    public int cols = 20;
    [Tooltip("Includes the surface row at the top.")]
    public int rows = 10;
    [Tooltip("Size of one cell in art pixels.")]
    public int cellPx = 16;
    public int pixelsPerUnit = 18;
    [Tooltip("Moves the board in art pixels. Negative Y leaves room for the score at the top.")]
    public Vector2Int boardOffsetPx = new Vector2Int(0, -10);

    // One soil type: its layers top to bottom, and how many limestone chunks it has.
    [System.Serializable]
    public class SoilType
    {
        public string name;
        [Tooltip("How many rows deep each layer is. The last layer fills whatever is left.")]
        public int[] layerRows;
        public Color[] layerColors;
        public int rockCount = 4;
    }

    [Header("Soil types (GopherGame picks one per level, in turn)")]
    public SoilType[] soilTypes =
    {
        new SoilType { name = "DEEP SANDHILL", rockCount = 4, layerRows = new[] { 2, 2, 2, 3 },
            layerColors = new Color[] {
                new Color32(150, 132, 108, 255),   // gray-tan surface sand
                new Color32(222, 200, 150, 255),   // pale yellow sand
                new Color32(196, 112,  64, 255),   // orange-red clayey sand
                new Color32(206, 196, 168, 255) } },// shelly limestone rubble
        new SoilType { name = "CLAYEY UPLAND", rockCount = 4, layerRows = new[] { 1, 1, 4, 3 },
            layerColors = new Color[] {
                new Color32(140, 122, 100, 255),   // thin gray-brown sand
                new Color32(206, 170, 120, 255),   // tan sandy loam
                new Color32(170,  80,  50, 255),   // thick red sandy clay
                new Color32(200, 186, 156, 255) } },// limestone, deep down
        new SoilType { name = "SHALLOW LIMESTONE", rockCount = 7, layerRows = new[] { 2, 1, 1, 5 },
            layerColors = new Color[] {
                new Color32(150, 132, 108, 255),   // gray-tan sand
                new Color32(214, 190, 140, 255),   // pale sand
                new Color32(190, 120,  76, 255),   // thin orange clayey sand
                new Color32(214, 206, 180, 255) } },// lots of shelly limestone
    };
    [Tooltip("Which soil type to build next. GopherGame sets this per level.")]
    public int soilIndex;

    // the current soil type's layers (set by BuildLevel)
    int[] layerRows;
    Color[] layerColors;

    public string SoilName => soilTypes[soilIndex].name;

    [Header("Character art (empty = placeholder drawings)")]
    public Sprite gopherWalk;
    [Tooltip("Walk cycle frames (feet shuffle, head nod), one per step. Empty = just Gopher Walk.")]
    public Sprite[] gopherWalkCycle;
    public Sprite gopherDig;
    public Sprite gopherKick;
    [Tooltip("Pine snake crawl frames, played in turn.")]
    public Sprite[] snakeSlither;
    public Sprite snakeStrike;
    [Tooltip("Fire ant crawl frames (a pair of ants), played in turn.")]
    public Sprite[] antWalk;
    [Tooltip("Front ant rears up: shown while warning and stinging.")]
    public Sprite antSting;
    [Tooltip("Limestone chunks; each rock picks one at random.")]
    public Sprite[] rockSprites;
    public Sprite tuberSprite;
    public Sprite sandDollarSprite;
    public Sprite scallopSprite;
    public Sprite sharkToothSprite;
    public Sprite seaUrchinSprite;

    [Header("Sky")]
    [Tooltip("Full-screen picture behind the board (only the strip above the soil shows). GopherGame sets this per level.")]
    public Sprite sky;
    public Color shellColor = new Color32(248, 244, 228, 255);
    public Color rootColor = new Color32(92, 66, 44, 255);
    public Color grassColor = new Color32(96, 128, 56, 255);
    public Color tunnelColor = new Color32(46, 30, 22, 255);
    public Color skyColor = new Color32(150, 196, 220, 255);

    [Header("Underground light by time of day (test)")]
    [Tooltip("Lays a see-through color over everything underground: cool and dark at predawn, warm at sunrise.")]
    public bool tintByTimeOfDay = true;
    [Tooltip("Predawn, first light, dawn, sunrise, morning. Alpha = how strong.")]
    public Color[] undergroundTints =
    {
        new Color32(18, 26, 70, 90), new Color32(40, 44, 90, 55), new Color32(120, 70, 70, 35),
        new Color32(220, 130, 50, 30), new Color32(255, 255, 255, 0),
    };
    [HideInInspector] public int timeOfDay;    // set by GopherGame before BuildLevel

    [Header("Tunnels")]
    [Tooltip("Width of the tunnel the gopher carves, in art pixels.")]
    public int tunnelPx = 14;
    [Tooltip("Dark back wall in the middle of a tunnel.")]
    public Color tunnelBackColor = new Color32(36, 24, 18, 255);
    [Tooltip("Near the walls the tunnel is the soil's own color times this (curved wall in the shade).")]
    [Range(0f, 1f)] public float wallShade = 0.5f;
    [Tooltip("How far (px) from the wall the shading fades into the dark back.")]
    public float wallFade = 4f;
    [Tooltip("Share of wall-edge pixels left looking like soil, so edges are lumpy.")]
    [Range(0f, 1f)] public float edgeBumps = 0.3f;
    [Tooltip("How far (px) the walls bulge in and out, so tunnels aren't perfect squares.")]
    public float wallWobble = 2.5f;
    [Tooltip("Corners and ends are rounded to this radius (px). Keep wobble + round under half the tunnel width.")]
    public float tunnelRound = 3f;

    [Header("Snakes")]
    [Tooltip("Each snake starts in a pre-dug chamber this many cells wide.")]
    public int chamberCells = 3;
    [Tooltip("Dig Dug rule: the last snake runs for the surface. GopherGame turns this on from a set level.")]
    public bool lastSnakeFlees = true;

    Texture2D tex;
    bool[] open;          // per art pixel: true = tunnel or air (grass counts as open)
    bool[] grass;         // per art pixel: decorative grass, erased when dug through but never counts as digging
    bool[,] dug;          // per cell: has anything been dug through it
    bool texChanged;
    bool deferPaint;       // carving a whole chamber: paint once at the end
    Color32[] soilColors;  // the untouched soil picture, for redrawing tunnel walls
    static Vector2Int[] ring;   // offsets sorted by distance, for finding the nearest wall

    GopherPlayer player;
    readonly List<GopherSnake> snakes = new List<GopherSnake>();
    readonly List<GopherRock> rocks = new List<GopherRock>();

    public int WidthPx => cols * cellPx;
    public int HeightPx => rows * cellPx;
    public int SurfaceRow => rows - 1;

    // ---------- levels ----------

    // Wipes the old board and builds a new one.
    public void BuildLevel(int snakeCount, int antCount, float snakeSpeed, float shakeOffTime)
    {
        foreach (Transform child in transform)
            if (child.GetComponent<Canvas>() == null)          // keep the field note card (FieldNoteCard's canvas)
                Destroy(child.gameObject);
        snakes.Clear();
        rocks.Clear();

        SoilType type = soilTypes[Mathf.Clamp(soilIndex, 0, soilTypes.Length - 1)];
        layerRows = type.layerRows;
        layerColors = type.layerColors;

        Camera.main.backgroundColor = skyColor;
        if (sky != null)
        {
            SpriteRenderer sr = new GameObject("Sky").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.transform.position = Vector3.zero;          // the picture is exactly the camera view
            sr.sprite = sky;
            sr.sortingOrder = -10;
        }
        BuildSoil();

        // gopher starts on the surface in the middle
        GameObject g = new GameObject("Gopher");
        g.transform.SetParent(transform, false);
        player = g.AddComponent<GopherPlayer>();
        player.Init(this, CellCenter(new Vector2Int(cols / 2, SurfaceRow)));

        if (bonusRound)
        {
            SpawnGlowItems();          // no enemies, no rocks: just glowing things to dig up
            player.SetGlow(true);
        }
        else
        {
            SpawnSnakes(snakeCount, antCount, snakeSpeed, shakeOffTime);
            SpawnRocks(type.rockCount);    // after the snakes, so rocks stay clear of their chambers
            SpawnFossils();
            SpawnTubers();
        }
    }

    // ---------- pickups ----------

    [Header("Pickups")]
    [Tooltip("Fossils hidden in the limestone layer each level.")]
    public int fossilsPerLevel = 2;
    [Tooltip("Tubers buried in the shallow soil each level.")]
    public int tubersPerLevel = 2;
    [Tooltip("Tubers go in this many soil layers from the top (1 = only the top layer).")]
    public int tuberLayers = 2;

    void SpawnFossils()
    {
        int last = layerColors.Length - 1;
        for (int i = 0, tries = 0; i < fossilsPerLevel && tries < 200; tries++)
        {
            Vector2Int c = new Vector2Int(Random.Range(0, cols), Random.Range(0, SurfaceRow));
            if (LayerOfRow(c.y) != last || IsDug(c) || RockAtCell(c)) continue;
            var kind = (GopherPickup.Kind)Random.Range(1, 5);          // any fossil (not the tuber)
            MakePickup(kind, CellCenter(c));
            i++;
        }
    }

    // Roots and tubers in the shallow soil, where gophers really find their food. Dig to one to eat it.
    void SpawnTubers()
    {
        for (int i = 0, tries = 0; i < tubersPerLevel && tries < 200; tries++)
        {
            Vector2Int c = new Vector2Int(Random.Range(0, cols), Random.Range(0, SurfaceRow));
            if (LayerOfRow(c.y) >= tuberLayers || IsDug(c) || RockAtCell(c) || Mathf.Abs(c.x - cols / 2) < 2) continue;
            MakePickup(GopherPickup.Kind.Tuber, CellCenter(c) - new Vector2(0f, 4f));   // tuber sprites sit on their bottom edge
            i++;
        }
    }

    [Header("Glow bonus round")]
    [HideInInspector] public bool bonusRound;          // set by GopherGame before BuildLevel
    [Tooltip("Glowing critters hidden in the soil on a bonus round (GopherGame sets this each round).")]
    public int glowItemCount = 12;
    [Tooltip("UV light over the underground on a bonus round.")]
    public Color bonusTint = new Color32(40, 16, 110, 170);

    // Glowing critters (scorpions, glowworms, millipedes) scattered through every layer,
    // one per cell, never in the start column.
    void SpawnGlowItems()
    {
        var used = new HashSet<Vector2Int>();
        for (int i = 0, tries = 0; i < glowItemCount && tries < 500; tries++)
        {
            Vector2Int c = new Vector2Int(Random.Range(0, cols), Random.Range(0, SurfaceRow - 1));
            if (used.Contains(c) || Mathf.Abs(c.x - cols / 2) < 1) continue;
            var kind = (GopherPickup.Kind)((int)GopherPickup.Kind.Scorpion + Random.Range(0, 3));
            MakePickup(kind, CellCenter(c));
            used.Add(c);
            i++;
        }
    }

    void MakePickup(GopherPickup.Kind kind, Vector2 posPx)
    {
        GameObject go = new GameObject(kind.ToString());
        go.transform.SetParent(transform, false);
        go.AddComponent<GopherPickup>().Init(this, player, kind, posPx);
    }

    void LateUpdate()
    {
        if (texChanged) { tex.Apply(); texChanged = false; }
    }

    // ---------- snakes ----------

    // Each snake gets its own short horizontal chamber, with solid soil all around it,
    // deep enough that the gopher has a moment before they find it.
    // antCount of them are fire ants instead of pine snakes.
    void SpawnSnakes(int count, int antCount, float speed, float shakeOffTime)
    {
        for (int i = 0, tries = 0; i < count && tries < 300; tries++)
        {
            int row = Random.Range(1, SurfaceRow - 2);
            int left = Random.Range(1, cols - chamberCells - 1);
            if (!SolidAround(left - 1, row - 1, left + chamberCells, row + 1)) continue;

            Vector2Int a = new Vector2Int(left, row);
            Vector2Int b = new Vector2Int(left + chamberCells - 1, row);
            CarveLine(a, b);

            bool ants = i < antCount;
            GameObject s = new GameObject(ants ? "FireAnts" : "PineSnake");
            s.transform.SetParent(transform, false);
            GopherSnake snake = s.AddComponent<GopherSnake>();
            snake.kind = ants ? GopherSnake.Kind.FireAnts : GopherSnake.Kind.PineSnake;
            snake.tunnelSpeed *= speed;
            snake.burrowSpeed *= speed;
            snake.shakeOffTime = shakeOffTime;
            snake.Init(this, player, Random.value < 0.5f ? a : b);
            snakes.Add(snake);
            i++;
        }
    }

    // True if no cell in this rectangle has been dug yet.
    bool SolidAround(int x0, int y0, int x1, int y1)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                if (IsDug(new Vector2Int(x, y))) return false;
        return true;
    }

    // The nearest kickable snake in front of the gopher, within reach along an open tunnel.
    public GopherSnake FindKickTarget(Vector2 from, Vector2Int facing, float reach)
    {
        GopherSnake best = null;
        float bestAhead = float.MaxValue;
        foreach (GopherSnake s in snakes)
        {
            if (s == null || !s.CanBeKicked) continue;
            Vector2 d = s.Pos - from;
            float ahead = Vector2.Dot(d, facing);                         // distance in front
            float side = Mathf.Abs(Vector2.Dot(d, new Vector2(facing.y, -facing.x)));
            if (ahead < 0f || ahead > reach || side > 8f) continue;   // 8 = half a tunnel cell either side
            if (!IsOpenAt(from + (Vector2)facing * (ahead / 2f))) continue;  // no kicking through sand
            if (ahead < bestAhead) { bestAhead = ahead; best = s; }
        }
        return best;
    }

    // Buried by kicks: points by how deep it was.
    public void SnakeKicked(GopherSnake s)
    {
        if (GopherGame.instance != null) GopherGame.instance.SnakeKicked(LayerOfRow(PixelToCell(s.Pos).y));
        RemoveSnake(s);
    }

    // The last snake made it out. No points.
    public void SnakeEscaped(GopherSnake s)
    {
        RemoveSnake(s);
    }

    void RemoveSnake(GopherSnake s)
    {
        snakes.Remove(s);
        Destroy(s.gameObject);
        if (snakes.Count == 1 && lastSnakeFlees) snakes[0].Flee();            // Dig Dug rule: the last one runs for it
        if (snakes.Count == 0 && GopherGame.instance != null) GopherGame.instance.LevelCleared();
    }

    // Called when the gopher is caught: snakes go back to their chambers.
    public void ResetSnakes()
    {
        foreach (GopherSnake s in snakes) s.ResetToHome();
    }

    // ---------- limestone ----------

    // Rocks go in undug soil, not in the gopher's starting column, and not right over or
    // under a snake chamber (or they'd drop at once).
    void SpawnRocks(int rockCount)
    {
        for (int i = 0, tries = 0; i < rockCount && tries < 200; tries++)
        {
            Vector2Int c = new Vector2Int(Random.Range(1, cols - 1), Random.Range(3, SurfaceRow - 1));
            if (c.x == cols / 2) continue;
            if (IsDug(c) || IsDug(c + Vector2Int.down) || IsDug(c + Vector2Int.up)) continue;
            if (RockAtCell(c) || RockAtCell(c + Vector2Int.left) || RockAtCell(c + Vector2Int.right)) continue;

            GameObject go = new GameObject("Limestone");
            go.transform.SetParent(transform, false);
            GopherRock rock = go.AddComponent<GopherRock>();
            rock.Init(this, player, c);
            rocks.Add(rock);
            i++;
        }
    }

    bool RockAtCell(Vector2Int c)
    {
        foreach (GopherRock r in rocks)
            if (PixelToCell(r.Pos) == c) return true;
        return false;
    }

    // True if a gopher centered here would bump into a resting rock.
    public bool HitsRock(Vector2 p)
    {
        foreach (GopherRock r in rocks)
            if (r.IsSolid && Mathf.Abs(r.Pos.x - p.x) < 15f && Mathf.Abs(r.Pos.y - p.y) < 15f) return true;
        return false;
    }

    // A falling rock crushes what's under it. crushedSoFar = snakes this rock already got.
    // Returns the new total (more snakes under one rock = more points each).
    public int CrushUnder(Vector2 p, float distance, int crushedSoFar)
    {
        for (int i = snakes.Count - 1; i >= 0; i--)
        {
            GopherSnake s = snakes[i];
            if (s != null && Vector2.Distance(s.Pos, p) < distance)
            {
                crushedSoFar++;
                if (GopherGame.instance != null) GopherGame.instance.SnakeCrushed(crushedSoFar);
                RemoveSnake(s);
            }
        }
        if (!player.Safe && Vector2.Distance(player.Pos, p) < distance) player.Caught();
        return crushedSoFar;
    }

    public void RemoveRock(GopherRock r)
    {
        rocks.Remove(r);
        Destroy(r.gameObject);
    }

    // ---------- building the soil ----------

    void BuildSoil()
    {
        int w = WidthPx, h = HeightPx;
        tex = new Texture2D(w, h);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        open = new bool[w * h];
        grass = new bool[w * h];
        dug = new bool[cols, rows];

        int soilTop = SurfaceRow * cellPx;     // first pixel row of the surface (air)
        noiseSeed = Random.value * 1000f;      // a different pattern every level
        layerMap = new int[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                layerMap[i] = -1;
                if (y >= soilTop)
                {
                    open[i] = true;
                    tex.SetPixel(x, y, Color.clear);   // sky shows through
                    continue;
                }
                if (y >= soilTop - 2)
                {
                    // thin grass line on top: drawn, but open (never blocks or counts as digging)
                    open[i] = true;
                    grass[i] = true;
                    tex.SetPixel(x, y, grassColor);
                    continue;
                }
                int depth = soilTop - 1 - y;
                int layer = PixelLayer(x, depth);
                layerMap[i] = layer;
                tex.SetPixel(x, y, SoilPixel(x, y, depth, layer));
            }

        // bits mixed into the soil: roots, charcoal, pebbles, limestone clasts, shells
        AddInclusions(soilTop);
        soilColors = tex.GetPixels32();

        tex.Apply();
        Sprite s = Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.zero, pixelsPerUnit);
        SpriteRenderer sr = new GameObject("Soil").AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform, false);
        sr.sprite = s;
        sr.sortingOrder = 0;
        sr.transform.position = new Vector3(boardOffsetPx.x - w / 2f, boardOffsetPx.y - h / 2f, 0) / pixelsPerUnit;

        for (int c = 0; c < cols; c++) dug[c, SurfaceRow] = true;     // the surface is always open

        // underground light: one see-through rectangle over the soil and everything in it
        if (bonusRound || (tintByTimeOfDay && undergroundTints.Length > 0))
        {
            Color tint = bonusRound ? bonusTint : undergroundTints[Mathf.Clamp(timeOfDay, 0, undergroundTints.Length - 1)];
            if (tint.a > 0f)
            {
                Texture2D px = new Texture2D(1, 1);
                px.SetPixel(0, 0, Color.white);
                px.Apply();
                SpriteRenderer t = new GameObject("UndergroundTint").AddComponent<SpriteRenderer>();
                t.transform.SetParent(transform, false);
                t.sprite = Sprite.Create(px, new Rect(0, 0, 1, 1), Vector2.zero, 1f);
                t.color = tint;
                t.sortingOrder = 30;                                   // over soil, tunnels, animals; under the HUD
                int under = SurfaceRow * cellPx - 2;                   // stop at the grass line
                t.transform.position = sr.transform.position;
                t.transform.localScale = new Vector3(w, under, 1f) / pixelsPerUnit;
            }
        }
    }

    // ---------- soil texture ----------

    [Header("Soil details")]
    public Color organicColor = new Color32(72, 58, 46, 255);     // dark stain at the top
    public Color charcoalColor = new Color32(38, 30, 26, 255);    // from frequent fires
    public Color quartzColor = new Color32(244, 238, 222, 255);
    public Color ironstoneColor = new Color32(122, 64, 36, 255);
    public Color yellowMottleColor = new Color32(214, 166, 90, 255);
    public Color grayMottleColor = new Color32(156, 144, 132, 255);
    public Color clastLightColor = new Color32(234, 228, 208, 255);
    public Color clastDarkColor = new Color32(150, 140, 118, 255);
    public Color pitColor = new Color32(122, 112, 94, 255);

    float noiseSeed;
    int[] layerMap;       // per art pixel: soil layer (0 = top), -1 = air or grass

    float Noise(float x, float y) => Mathf.PerlinNoise(x + noiseSeed, y + noiseSeed * 0.37f);

    // Layer boundaries wander up and down instead of being straight lines.
    int PixelLayer(int x, int depth)
    {
        int boundary = 0;
        for (int i = 0; i < layerRows.Length && i < layerColors.Length - 1; i++)
        {
            boundary += layerRows[i] * cellPx;
            float wobble = (Noise(x * 0.045f, i * 7.3f) * 2f - 1f) * 5f + (Noise(x * 0.25f, i * 3.1f + 40f) * 2f - 1f) * 1.5f;
            if (depth < boundary + wobble) return i;
        }
        return layerColors.Length - 1;
    }

    Color SoilPixel(int x, int y, int depth, int layer)
    {
        int last = layerColors.Length - 1;
        Color c = layerColors[layer];

        // big soft patches, lighter and darker
        c = Shade(c, 0.88f + 0.24f * Noise(x * 0.07f, y * 0.09f + layer * 31f));

        // top layer: dark organic stain fading down from the surface
        if (layer == 0) c = Color.Lerp(c, organicColor, Mathf.Clamp01(1f - depth / 11f) * 0.55f);

        // sand layers: faint bedding lines
        if (layer > 0 && layer < last - 1 && Noise(x * 0.02f, y * 0.55f + 90f) > 0.74f) c = Shade(c, 0.93f);

        // clayey layer: red, yellow and gray mottles (wetting and drying)
        if (layer == last - 1)
        {
            float m = Noise(x * 0.16f + 200f, y * 0.16f);
            if (m > 0.70f) c = Color.Lerp(c, yellowMottleColor, 0.55f);
            else if (m < 0.26f) c = Color.Lerp(c, grayMottleColor, 0.5f);
        }

        // limestone: rough, blotchy rubble
        if (layer == last) c = Shade(c, 0.9f + 0.18f * Noise(x * 0.3f, y * 0.3f + 500f));

        // fine speckle so it reads as grains, not paint
        float r = Random.value;
        if (r < 0.09f) c = Shade(c, 0.84f);
        else if (r < 0.15f) c = Shade(c, 1.1f);
        else if (layer < last && r < 0.162f) c = quartzColor;          // bright quartz grains
        return c;
    }

    void AddInclusions(int soilTop)
    {
        int w = WidthPx;
        int last = layerColors.Length - 1;

        // roots: wandering down from the surface through the top layer
        int roots = Random.Range(9, 14);
        for (int i = 0; i < roots; i++)
        {
            int x = Random.Range(2, w - 2), len = Random.Range(6, 22);
            for (int k = 0; k < len; k++)
            {
                Put(x, soilTop - 3 - k, rootColor, -1);
                if (Random.value < 0.3f) x += Random.value < 0.5f ? -1 : 1;
                if (Random.value < 0.08f) Put(x + (Random.value < 0.5f ? -1 : 1), soilTop - 3 - k, rootColor, -1);   // side rootlet
            }
        }

        // charcoal flecks from fires, mostly near the top
        for (int i = 0; i < 50; i++)
        {
            int x = Random.Range(0, w), y = soilTop - 3 - (int)(Random.value * Random.value * 50f);
            Put(x, y, charcoalColor, -1);
            if (Random.value < 0.4f) Put(x + 1, y, charcoalColor, -1);
        }

        // pebbles in the sand and clay: quartz and ironstone
        for (int i = 0; i < 30; i++)
        {
            int x = Random.Range(1, w - 3), y = Random.Range(2, soilTop - 4);
            int layer = LayerAtPixel(x, y);
            if (layer < 0 || layer == last) continue;
            Color pc = Random.value < 0.5f ? Shade(quartzColor, 0.85f) : ironstoneColor;
            Put(x, y, pc, layer); Put(x + 1, y, pc, layer);
            if (Random.value < 0.6f) Put(x, y + 1, pc, layer);
            Put(x + 1, y + 1, Shade(pc, 1.25f), layer);                     // highlight
        }

        // limestone: clasts (light chunks with a dark lower edge), pits, and shells
        int limeArea = 0;
        for (int i = 0; i < layerMap.Length; i++) if (layerMap[i] == last) limeArea++;
        for (int i = 0; i < limeArea / 110; i++)
        {
            int cx = Random.Range(2, w - 2), cy = Random.Range(2, soilTop - 2);
            if (LayerAtPixel(cx, cy) != last) continue;
            int rx = Random.Range(1, 4), ry = Random.Range(1, 3);
            Color body = Random.value < 0.7f ? clastLightColor : Shade(clastDarkColor, 1.15f);
            for (int y = -ry; y <= ry; y++)
                for (int x = -rx; x <= rx; x++)
                {
                    float d = (x * x) / (float)(rx * rx + 0.5f) + (y * y) / (float)(ry * ry + 0.5f);
                    if (d > 1f) continue;
                    bool lowerEdge = d > 0.45f && (y < 0 || x > 0);
                    Put(cx + x, cy + y, lowerEdge ? clastDarkColor : body, last);
                }
        }
        for (int i = 0; i < limeArea / 55; i++)
            Put(Random.Range(0, w), Random.Range(0, soilTop), pitColor, last);
        for (int i = 0; i < limeArea / 200; i++)
            DrawShell(Random.Range(2, w - 6), Random.Range(2, soilTop - 6), last);

        // a little shell hash in the layer just above the limestone
        for (int i = 0; i < limeArea / 800 + 2; i++)
            DrawShell(Random.Range(2, w - 6), Random.Range(2, soilTop - 6), last - 1);
    }

    // Shells from the old seafloor. Rows are top to bottom; # = shell, r = rib (a bit darker),
    // d = shaded edge. Ribs run in stripes and nothing sits inside like eyes (they looked like skulls).
    static readonly string[][] shellShapes =
    {
        new[] { "#r#r#", "#r#r#", ".#r#.", "..#.." },              // scallop: ribbed fan, hinge at the bottom
        new[] { ".##.", "####", "###d", ".dd." },                   // sand dollar: plain disc, shaded underside
        new[] { ".##", "#..", "#.." },                              // broken clam
        new[] { "##...", ".rr#.", "...##" },                        // high-spired snail (turritella), lying down
    };

    void DrawShell(int x0, int y0, int layer)
    {
        if (LayerAtPixel(x0 + 2, y0 + 2) != layer) return;
        string[] shape = shellShapes[Random.Range(0, shellShapes.Length)];
        bool flip = Random.value < 0.5f;
        for (int r = 0; r < shape.Length; r++)
            for (int c = 0; c < shape[r].Length; c++)
            {
                char ch = shape[r][flip ? shape[r].Length - 1 - c : c];
                if (ch == '.') continue;
                Color col = ch == 'r' ? Shade(shellColor, 0.86f) : ch == 'd' ? Shade(shellColor, 0.78f) : shellColor;
                Put(x0 + c, y0 + shape.Length - 1 - r, col, layer);
            }
    }

    int LayerAtPixel(int x, int y)
    {
        if (x < 0 || y < 0 || x >= WidthPx || y >= HeightPx) return -1;
        return layerMap[y * WidthPx + x];
    }

    // Paint one soil pixel (only on soil, and only in this layer unless layer = -1).
    void Put(int x, int y, Color c, int layer)
    {
        int l = LayerAtPixel(x, y);
        if (l < 0 || (layer >= 0 && l != layer)) return;
        tex.SetPixel(x, y, c);
    }

    // Which soil layer (0 = top) a row of cells is in.
    public int LayerOfRow(int row) => LayerAt(SurfaceRow - 1 - row);

    int LayerAt(int rowFromTop)
    {
        int sum = 0;
        for (int i = 0; i < layerRows.Length && i < layerColors.Length; i++)
        {
            sum += layerRows[i];
            if (rowFromTop < sum) return i;
        }
        return layerColors.Length - 1;
    }

    static Color Shade(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, 1f);

    // ---------- digging ----------

    // Clears a tunnel-sized square around this point.
    // Returns true if any new soil was dug (so the gopher moves at digging speed).
    public bool Carve(Vector2 centerPx)
    {
        int half = tunnelPx / 2;
        int cx = Mathf.RoundToInt(centerPx.x), cy = Mathf.RoundToInt(centerPx.y);
        bool dugAny = false;
        for (int y = cy - half; y < cy - half + tunnelPx; y++)
            for (int x = cx - half; x < cx - half + tunnelPx; x++)
            {
                if (x < 0 || y < 0 || x >= WidthPx || y >= HeightPx) continue;
                int i = y * WidthPx + x;
                if (grass[i])
                {
                    // dig through the grass line: erase it, but it isn't digging
                    grass[i] = false;
                    tex.SetPixel(x, y, tunnelColor);
                    texChanged = true;
                    continue;
                }
                if (open[i]) continue;
                open[i] = true;
                tex.SetPixel(x, y, tunnelColor);
                dugAny = true;
            }
        if (dugAny)
        {
            texChanged = true;
            const int m = 16;                // a change reaches this far: wall distance + rounding + shading
            if (!deferPaint) PaintTunnels(cx - half - m, cy - half - m, cx - half + tunnelPx + m, cy - half + tunnelPx + m);
        }

        Vector2Int cell = PixelToCell(centerPx);
        if (InBounds(cell)) dug[cell.x, cell.y] = true;
        return dugAny;
    }

    // ---------- tunnel look (drawing only: open[] still decides where things can go) ----------

    bool IsSoil(int x, int y) =>
        x < 0 || x >= WidthPx || y < 0 || (y < HeightPx && !open[y * WidthPx + x]);

    static float Hash(int x, int y)
    {
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return (h ^ (h >> 16)) / 4294967295f;
    }

    // Wall bulge at this pixel, 0..wallWobble: slow noise stretched to its full range.
    float Wobble(int x, int y)
    {
        float n = Mathf.PerlinNoise(x * 0.09f + noiseSeed * 1.3f, y * 0.09f + noiseSeed * 0.7f);
        n = Mathf.Clamp01((n - 0.3f) / 0.4f);
        return wallWobble * n * n * (3f - 2f * n);
    }

    // Redraws the open tunnel pixels in this box so tunnels look like irregular round tubes:
    //  1. wavy walls: distance to the real wall, minus a slow noise bulge
    //  2. rounded: a pixel looks open only if a circle of radius tunnelRound fits there
    //  3. shading: walls tinted by the soil they're cut through, fading into a dark textured back,
    //     shadow under the ceiling, a little light on the floor; a few lumps along the edge.
    // Pixels that are open but don't look open are drawn as soil (things can still move there).
    void PaintTunnels(int x0, int y0, int x1, int y1)
    {
        if (ring == null)
        {
            var list = new List<Vector2Int>();
            for (int dy = -6; dy <= 6; dy++)
                for (int dx = -6; dx <= 6; dx++)
                    if ((dx != 0 || dy != 0) && dx * dx + dy * dy <= 36) list.Add(new Vector2Int(dx, dy));
            list.Sort((a, b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));
            ring = list.ToArray();
        }
        int top = SurfaceRow * cellPx - 2;          // grass line and sky above: always open, never repainted
        int r = Mathf.CeilToInt(tunnelRound);
        const int shadeReach = 5;
        int m = shadeReach + r;
        int bx = x0 - m, by = y0 - m, bw = x1 - x0 + 2 * m, bh = y1 - y0 + 2 * m;

        // 1. wavy distance to the wall (-1 = soil, 99 = sky)
        float[] dw = new float[bw * bh];
        for (int j = 0; j < bh; j++)
            for (int k = 0; k < bw; k++)
            {
                int x = bx + k, y = by + j;
                if (IsSoil(x, y)) { dw[j * bw + k] = -1f; continue; }
                if (y >= top) { dw[j * bw + k] = 99f; continue; }
                float d = 7f;
                foreach (var o in ring)
                    if (IsSoil(x + o.x, y + o.y)) { d = o.magnitude; break; }
                dw[j * bw + k] = d - Wobble(x, y);
            }

        // 2. looks open only where a circle of radius tunnelRound fits
        bool[] vis = new bool[bw * bh];
        float need = tunnelRound + 0.5f;
        for (int j = r; j < bh - r; j++)
            for (int k = r; k < bw - r; k++)
            {
                float v = dw[j * bw + k];
                if (v <= 0.5f) continue;
                if (v >= 99f) { vis[j * bw + k] = true; continue; }
                bool fits = false;
                for (int dy = -r; dy <= r && !fits; dy++)
                    for (int dx = -r; dx <= r; dx++)
                        if (dx * dx + dy * dy <= tunnelRound * tunnelRound && dw[(j + dy) * bw + k + dx] >= need) { fits = true; break; }
                vis[j * bw + k] = fits;
            }

        // 3. paint
        for (int y = Mathf.Max(0, y0); y < Mathf.Min(top, y1); y++)
            for (int x = Mathf.Max(0, x0); x < Mathf.Min(WidthPx, x1); x++)
            {
                int i = y * WidthPx + x;
                if (!open[i] || grass[i]) continue;
                int j = y - by, k = x - bx;
                if (!vis[j * bw + k]) { tex.SetPixel(x, y, soilColors[i]); continue; }

                // nearest pixel that doesn't look open: how far, which way, and its soil color
                float d = 6f;
                Vector2Int toWall = Vector2Int.zero;
                foreach (var o in ring)
                {
                    if (o.sqrMagnitude > shadeReach * shadeReach) break;
                    if (!vis[(j + o.y) * bw + k + o.x]) { d = o.magnitude; toWall = o; break; }
                }
                int wx = Mathf.Clamp(x + toWall.x, 0, WidthPx - 1), wy = Mathf.Clamp(y + toWall.y, 0, HeightPx - 1);
                Color wall = soilColors[wy * WidthPx + wx];

                if (d < 1.5f && Hash(x, y) < edgeBumps)            // a few lumps right on the edge
                {
                    tex.SetPixel(x, y, Shade(soilColors[i], 0.82f));
                    continue;
                }
                float fade = wallFade * (0.6f + 0.9f * Mathf.PerlinNoise(x * 0.07f + noiseSeed * 2.1f, y * 0.07f + 5f));
                float t = Mathf.Clamp01((d - 1f) / fade);
                Color c = Color.Lerp(Shade(wall, wallShade), tunnelBackColor, Mathf.Sqrt(t));
                float blotch = Mathf.PerlinNoise(x * 0.25f + noiseSeed, y * 0.25f + noiseSeed);
                float f = 0.86f + 0.22f * blotch + 0.1f * (Hash(x + 7, y) - 0.5f);
                if (d < 3f)
                {
                    if (toWall.y > 0) f *= 0.78f;                  // ceiling above: shadow
                    else if (toWall.y < 0) f *= 1.15f;             // floor below: a little light
                }
                tex.SetPixel(x, y, Shade(c, f));
            }
    }

    // True if a gopher centered here would dig fresh soil (more than a stray pixel or two).
    public bool WouldDig(Vector2 centerPx)
    {
        int half = tunnelPx / 2;
        int cx = Mathf.RoundToInt(centerPx.x), cy = Mathf.RoundToInt(centerPx.y);
        int closed = 0;
        for (int y = cy - half; y < cy - half + tunnelPx; y++)
            for (int x = cx - half; x < cx - half + tunnelPx; x++)
            {
                if (x < 0 || y < 0 || x >= WidthPx || y >= HeightPx) continue;
                if (!open[y * WidthPx + x]) closed++;
            }
        return closed > 2;
    }

    // Digs a straight tunnel between two cells (for the snakes' starting chambers).
    // Doesn't touch the gopher's load.
    void CarveLine(Vector2Int a, Vector2Int b)
    {
        Vector2 from = CellCenter(a), to = CellCenter(b);
        int steps = Mathf.CeilToInt(Vector2.Distance(from, to));
        deferPaint = true;
        for (int i = 0; i <= steps; i++) Carve(Vector2.Lerp(from, to, steps == 0 ? 0f : (float)i / steps));
        deferPaint = false;
        int pad = tunnelPx / 2 + 16;
        PaintTunnels(Mathf.FloorToInt(Mathf.Min(from.x, to.x)) - pad, Mathf.FloorToInt(Mathf.Min(from.y, to.y)) - pad,
                     Mathf.CeilToInt(Mathf.Max(from.x, to.x)) + pad, Mathf.CeilToInt(Mathf.Max(from.y, to.y)) + pad);
    }

    public bool IsOpenAt(Vector2 p)
    {
        int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y);
        if (x < 0 || y < 0 || x >= WidthPx || y >= HeightPx) return false;
        return open[y * WidthPx + x];
    }

    // True if there's a tunnel from one cell's center to the next one's.
    public bool IsPathOpen(Vector2Int a, Vector2Int b)
    {
        if (!InBounds(a) || !InBounds(b)) return false;
        Vector2 from = CellCenter(a), to = CellCenter(b);
        int steps = Mathf.CeilToInt(Vector2.Distance(from, to));
        for (int i = 0; i <= steps; i++)
            if (!IsOpenAt(Vector2.Lerp(from, to, steps == 0 ? 0f : (float)i / steps))) return false;
        return true;
    }

    // ---------- mounds ----------

    [Header("Mounds")]
    [Tooltip("Size of the mound a full load makes (art px). Smaller loads make smaller mounds (by area).")]
    public Vector2Int fullMound = new Vector2Int(18, 10);
    [Tooltip("Each dump is its own mound, nudged left or right by up to this many px.")]
    public float moundJitter = 5f;

    // Dumped sand: a new mound on the surface above this spot, sized by how much was dumped
    // (fraction 0..1 of a full load). Mounds pile up side by side instead of growing.
    public void AddMound(float xPx, float fraction)
    {
        float k = Mathf.Sqrt(Mathf.Clamp01(fraction));
        int w = Mathf.Max(4, Mathf.RoundToInt(fullMound.x * k));
        int h = Mathf.Max(2, Mathf.RoundToInt(fullMound.y * k));
        var m = new GameObject("Mound").AddComponent<SpriteRenderer>();
        m.transform.SetParent(transform, false);
        m.sprite = MakeMound(w, h);
        m.sortingOrder = 5;                    // behind the gopher
        float x = Mathf.Round(xPx + Random.Range(-moundJitter, moundJitter));
        m.transform.position = PixelToWorld(new Vector2(x, SurfaceRow * cellPx));
    }

    // Rounded pile of fresh pale sand, pivot at the bottom middle.
    public Sprite MakeMound(int w, int h)
    {
        Texture2D t = new Texture2D(w, h);
        t.filterMode = FilterMode.Point;
        Color sand = layerColors.Length > 1 ? layerColors[1] : layerColors[0];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float halfW = (w / 2f) * Mathf.Sqrt(1f - (y + 0.5f) / h);
                bool inside = Mathf.Abs(x + 0.5f - w / 2f) <= halfW;
                Color c = Color.clear;
                if (inside)
                {
                    c = Random.value < 0.15f ? Shade(sand, 0.88f) : sand;
                    if (x + 0.5f < w / 2f - halfW + 1.5f) c = Shade(sand, 0.8f);   // shaded left edge
                }
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), pixelsPerUnit);
    }

    // ---------- grid helpers ----------

    public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < cols && c.y < rows;
    public bool IsDug(Vector2Int c) => InBounds(c) && dug[c.x, c.y];

    public Vector2 CellCenter(Vector2Int c) => new Vector2(c.x * cellPx + cellPx / 2f, c.y * cellPx + cellPx / 2f);

    public Vector2Int PixelToCell(Vector2 p) =>
        new Vector2Int(Mathf.FloorToInt(p.x / cellPx), Mathf.FloorToInt(p.y / cellPx));

    // Nearest cell center line to a coordinate (same spacing on both axes).
    public float NearestCenterLine(float v) => Mathf.Round((v - cellPx / 2f) / cellPx) * cellPx + cellPx / 2f;

    // Board art pixels -> world position, snapped to whole art pixels.
    public Vector3 PixelToWorld(Vector2 p)
    {
        float x = Mathf.Round(p.x) + boardOffsetPx.x - WidthPx / 2f;
        float y = Mathf.Round(p.y) + boardOffsetPx.y - HeightPx / 2f;
        return new Vector3(x, y, 0) / pixelsPerUnit;
    }
}
