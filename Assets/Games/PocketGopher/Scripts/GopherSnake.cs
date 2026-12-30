using System.Collections.Generic;
using UnityEngine;

// Pocket Gopher Dig: the pine snake (Dig Dug's Pooka).
//  - Tunnel mode: slithers along open tunnels, cell to cell. At each cell it usually
//    takes the way that gets closer to the gopher, sometimes a random one.
//  - Burrow mode: every few seconds it goes under the sand and heads straight for the
//    gopher, slowly, drawn faded. When it reaches a tunnel it pops back in.
//    (Real pine snakes are strong diggers and hunt pocket gophers in their burrows.)
//  - Stays underground. Touching the gopher catches it.
//  - Kicked sand piles up on it; enough kicks buries it for good.
//  - The last snake on a level flees: it heads for the far top corner and escapes if it gets there.
//  - Kind = Fire Ants (Dig Dug's Fygar): moves the same way, but every few seconds it stops,
//    flashes, and sprays a sting cloud 2 cells ahead (through sand too). Invasive red imported
//    fire ants are a real threat to animals that live in burrows.
// Created by GopherSoil; no setup needed in the scene.
public class GopherSnake : MonoBehaviour
{
    public enum Kind { PineSnake, FireAnts }
    [Tooltip("Set by GopherSoil before Init.")]
    public Kind kind = Kind.PineSnake;

    [Header("Speed (art pixels per second)")]
    public float tunnelSpeed = 22f;
    public float burrowSpeed = 11f;
    [Tooltip("The last snake moves this much faster while it flees.")]
    public float fleeSpeedUp = 1.1f;

    [Header("Burrowing")]
    [Tooltip("Seconds in tunnels before it burrows toward you (random between these).")]
    public float minTunnelTime = 5f;
    public float maxTunnelTime = 10f;
    [Tooltip("Burrows at least this long before it can pop back into a tunnel.")]
    public float minBurrowTime = 1.2f;
    [Range(0f, 1f)] public float burrowAlpha = 0.4f;
    [Tooltip("If another enemy is already burrowing, wait this long (random up to 2x) and try again.")]
    public float burrowRetry = 1.5f;

    // only one enemy burrows (goes ghost) at a time, like Dig Dug. A destroyed one counts as null.
    static GopherSnake burrower;

    [Header("Chasing")]
    [Tooltip("Chance to take the way toward the gopher at each cell (otherwise random).")]
    [Range(0f, 1f)] public float chaseChance = 0.7f;
    public float catchDistance = 10f;

    [Header("Getting buried (the gopher's kick)")]
    [Tooltip("Kicks needed to bury it for good.")]
    public int kicksToBury = 4;
    [Tooltip("Seconds without a kick before it shakes off one stage of sand. GopherGame sets this per level.")]
    public float shakeOffTime = 0.31f;
    public Color sandColor = new Color32(222, 200, 150, 255);

    [Header("Fire ants: sting cloud")]
    [Tooltip("Seconds between stings (random between these).")]
    public float minStingWait = 4f;
    public float maxStingWait = 7f;
    [Tooltip("Seconds it stops and flashes before the cloud comes out.")]
    public float stingWarnTime = 0.6f;
    [Tooltip("Seconds the cloud stays out.")]
    public float stingTime = 0.8f;
    [Tooltip("How many cells ahead the cloud reaches.")]
    public int stingCells = 2;
    public Color antColor = new Color32(204, 88, 42, 255);         // head and thorax: reddish
    public Color antAbdomenColor = new Color32(132, 42, 24, 255);  // abdomen: darker
    public Color antShineColor = new Color32(178, 74, 46, 255);
    public Color antLegColor = new Color32(150, 70, 40, 255);
    public Color warnColor = new Color(1f, 0.55f, 0.45f, 1f);

    [Header("Placeholder colors (pine snake: cream with dark blotches)")]
    public Color bodyColor = new Color32(226, 214, 184, 255);
    public Color blotchColor = new Color32(74, 54, 38, 255);
    public Color eyeColor = new Color32(20, 14, 10, 255);

    enum Mode { Tunnel, Burrow }
    Mode mode;

    GopherSoil soil;
    GopherPlayer player;
    SpriteRenderer sr;
    Vector2 pos, target, home;
    Vector2Int facing = Vector2Int.left;
    float tunnelTimer, burrowTime;

    bool fleeing;
    Vector2 fleeSpot;

    int buryStage;                 // 0 = free, kicksToBury = gone
    public int BuryStage => buryStage;
    float shakeTimer;
    SpriteRenderer pile;           // sand heaped on it
    Sprite[] pileSprites;

    Sprite[] slither;              // crawl frames (one placeholder frame if there's no art)
    Sprite strike;                 // mouth open, when the gopher is right in front
    [Tooltip("Crawl frames per second.")]
    public float slitherFps = 5f;
    [Tooltip("Shows the strike pose when the gopher is this close in front (art pixels).")]
    public float strikeRange = 22f;

    enum Sting { None, Warning, Cloud }
    Sting sting;
    float stingTimer;              // counts down to the next sting, then times each phase
    SpriteRenderer cloud;
    Sprite[] cloudSprites;

    // A ghost that has come out into an open tunnel can be kicked too (it's in your tunnel, so it's fair game).
    public bool CanBeKicked => mode == Mode.Tunnel || soil.IsOpenAt(pos);
    public Vector2 Pos => pos;

    // where it's heading: the gopher, or the escape corner when fleeing
    Vector2 Goal => fleeing ? fleeSpot : player.Pos;

    static readonly Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    public void Init(GopherSoil s, GopherPlayer p, Vector2Int startCell)
    {
        soil = s;
        player = p;
        home = soil.CellCenter(startCell);
        sr = gameObject.AddComponent<SpriteRenderer>();
        // real art if it's set on GopherSoil, otherwise the placeholder drawing
        Sprite[] frames = kind == Kind.FireAnts ? soil.antWalk : soil.snakeSlither;
        bool art = frames != null && frames.Length > 0;
        slither = art ? frames : new[] { kind == Kind.FireAnts ? MakeAntSprite() : MakeSprite() };
        strike = !art ? null : kind == Kind.FireAnts ? soil.antSting : soil.snakeStrike;
        sr.sprite = slither[0];
        sr.sortingOrder = 9;

        if (kind == Kind.FireAnts)
        {
            cloudSprites = new[] { MakeCloud(), MakeCloud() };    // two frames so it shimmers
            cloud = new GameObject("StingCloud").AddComponent<SpriteRenderer>();
            cloud.transform.SetParent(transform, false);
            cloud.sortingOrder = 12;
            cloud.enabled = false;
        }

        // sand pile, one size per kick stage (the last kick buries it, so one fewer sprite)
        pileSprites = new Sprite[Mathf.Max(1, kicksToBury - 1)];
        for (int i = 0; i < pileSprites.Length; i++)
        {
            float t = (i + 1f) / pileSprites.Length;
            pileSprites[i] = MakePile(Mathf.RoundToInt(Mathf.Lerp(8, 16, t)), Mathf.RoundToInt(Mathf.Lerp(4, 12, t)));
        }
        pile = new GameObject("SandPile").AddComponent<SpriteRenderer>();
        pile.transform.SetParent(transform, false);
        pile.sortingOrder = 11;            // over the snake and the gopher
        ResetToHome();
    }

    public void ResetToHome()
    {
        pos = target = home;
        mode = Mode.Tunnel;
        if (burrower == this) burrower = null;
        buryStage = 0;
        ShowPile();
        StopSting();
        tunnelTimer = NextTunnelTime();
        sr.color = Color.white;
        Draw();
    }

    void StopSting()
    {
        if (sting == Sting.Warning) sr.color = Color.white;    // stop the warning flash
        sting = Sting.None;
        stingTimer = Random.Range(minStingWait, maxStingWait);
        if (cloud != null) cloud.enabled = false;
    }

    // Fire ants only. Returns true while it's stopped to sting (so it doesn't move).
    bool UpdateSting()
    {
        if (kind != Kind.FireAnts) return false;
        stingTimer -= Time.deltaTime;

        switch (sting)
        {
            case Sting.None:
                if (stingTimer > 0f || mode != Mode.Tunnel) return false;
                sting = Sting.Warning;
                GopherAudio.Play(GopherAudio.Sfx.AntWarn, 0.7f);
                stingTimer = stingWarnTime;
                return true;

            case Sting.Warning:
                sr.color = Mathf.Repeat(stingTimer * 10f, 1f) < 0.5f ? warnColor : Color.white;
                if (stingTimer <= 0f)
                {
                    sting = Sting.Cloud;
                    GopherAudio.Play(GopherAudio.Sfx.AntSting);
                    stingTimer = stingTime;
                    sr.color = Color.white;
                    cloud.enabled = true;
                }
                return true;

            default:   // Cloud
                cloud.sprite = cloudSprites[(int)(Time.time * 10f) % 2];
                if (!player.Safe && InCloud(player.Pos)) player.Caught();
                if (stingTimer <= 0f) StopSting();
                return true;
        }
    }

    // In front of the ants, within the cloud's reach (it goes through sand).
    bool InCloud(Vector2 p)
    {
        Vector2 d = p - pos;
        float ahead = Vector2.Dot(d, facing);
        float side = Mathf.Abs(Vector2.Dot(d, new Vector2(facing.y, -facing.x)));
        return ahead > 2f && ahead < stingCells * soil.cellPx + 6f && side < 7f;
    }

    // Last one left: run for the nearer top corner, just under the surface.
    public void Flee()
    {
        if (fleeing) return;
        fleeing = true;
        GopherAudio.SetFleeing(true);          // music speeds up
        int col = pos.x < soil.WidthPx / 2f ? soil.cols - 1 : 0;   // the FAR top corner: a long run, so you can catch it
        fleeSpot = soil.CellCenter(new Vector2Int(col, soil.SurfaceRow - 1));
        tunnelSpeed *= fleeSpeedUp;
        burrowSpeed *= fleeSpeedUp;
        tunnelTimer = Mathf.Min(tunnelTimer, NextTunnelTime());
    }

    float NextTunnelTime() => fleeing ? 1.5f : Random.Range(minTunnelTime, maxTunnelTime);

    // One kick of sand. Returns true if that buried it for good.
    public bool Kick()
    {
        StopSting();                   // sand in the face stops a sting
        if (mode == Mode.Burrow) BecomeSolid();
        buryStage++;
        shakeTimer = shakeOffTime;
        if (buryStage >= kicksToBury) return true;
        ShowPile();
        return false;
    }

    // Kicked while a ghost: solid again, heading for the middle of the nearest tunnel cell once it breaks free.
    void BecomeSolid()
    {
        mode = Mode.Tunnel;
        if (burrower == this) burrower = null;
        sr.color = Color.white;
        tunnelTimer = NextTunnelTime();
        Vector2Int cell = soil.PixelToCell(pos);
        target = soil.IsOpenAt(soil.CellCenter(cell)) ? soil.CellCenter(cell) : pos;
    }

    void ShowPile()
    {
        pile.enabled = buryStage > 0;
        if (buryStage > 0) pile.sprite = pileSprites[Mathf.Min(buryStage, pileSprites.Length) - 1];
    }

    void Update()
    {
        if (soil == null) return;
        if (GopherPlayer.Dying) return;      // everything holds still while the gopher dies (the sting cloud stays up)

        // buried under sand: frozen and harmless, shakes it off a stage at a time
        if (buryStage > 0)
        {
            shakeTimer -= Time.deltaTime;
            if (shakeTimer <= 0f)
            {
                buryStage--;
                shakeTimer = shakeOffTime;
                ShowPile();
                if (buryStage == 0) GopherAudio.Play(GopherAudio.Sfx.BreakFree);
            }
            Draw();
            return;
        }

        bool stinging = UpdateSting();         // fire ants stopped to sting: stay put
        if (!stinging)
        {
            if (mode == Mode.Tunnel) UpdateTunnel();
            else UpdateBurrow();
        }

        if (fleeing && Vector2.Distance(pos, fleeSpot) < 4f)
        {
            soil.SnakeEscaped(this);
            return;
        }

        if (!player.Safe && Vector2.Distance(pos, player.Pos) < catchDistance)
            player.Caught();

        Draw();
    }

    void UpdateTunnel()
    {
        float step = tunnelSpeed * Time.deltaTime;
        Vector2 to = target - pos;
        if (to.magnitude <= step)
        {
            pos = target;
            PickNextCell();
        }
        else pos += to.normalized * step;

        tunnelTimer -= Time.deltaTime;
        if (tunnelTimer <= 0f && burrower != null && burrower != this)
            tunnelTimer = Random.Range(burrowRetry, burrowRetry * 2f);   // someone else is burrowing: wait
        else if (tunnelTimer <= 0f)
        {
            burrower = this;
            mode = Mode.Burrow;
            GopherAudio.Play(GopherAudio.Sfx.Ghost, 0.8f);
            burrowTime = 0f;
            sr.color = new Color(1f, 1f, 1f, burrowAlpha);
        }
    }

    void UpdateBurrow()
    {
        burrowTime += Time.deltaTime;

        // straight toward the goal, but never up onto the surface
        Vector2 aim = fleeing ? fleeSpot : FastestWayToPlayer();
        float maxY = soil.SurfaceRow * soil.cellPx - soil.cellPx / 2f;
        aim.y = Mathf.Min(aim.y, maxY);
        Vector2 to = aim - pos;
        float step = burrowSpeed * Time.deltaTime;
        if (to.magnitude <= step) pos = aim;
        else if (to.sqrMagnitude > 0.01f)
        {
            pos += to.normalized * step;
            facing = Mathf.Abs(to.x) >= Mathf.Abs(to.y)
                ? (to.x > 0 ? Vector2Int.right : Vector2Int.left)
                : (to.y > 0 ? Vector2Int.up : Vector2Int.down);
        }
        pos.y = Mathf.Min(pos.y, maxY);

        // back into a tunnel once it reaches the middle of an open cell
        if (burrowTime >= minBurrowTime)
        {
            Vector2Int cell = soil.PixelToCell(pos);
            Vector2 center = soil.CellCenter(cell);
            if (cell.y < soil.SurfaceRow && soil.IsOpenAt(center) && Vector2.Distance(pos, center) < 4f)
            {
                pos = target = center;
                mode = Mode.Tunnel;
                if (burrower == this) burrower = null;
                tunnelTimer = NextTunnelTime();
                sr.color = Color.white;
                PickNextCell();
            }
        }
    }

    // Where a ghost should burrow to: the tunnel cell that gets it to the gopher fastest.
    // Burrowing is slow and crawling a tunnel is fast, so for each tunnel cell:
    //   time = straight-line distance to it / burrowSpeed + tunnel distance from it to the gopher / tunnelSpeed
    // and it picks the smallest (like a lifeguard who runs along the beach, then swims).
    // Tunnel distances come from a flood fill outward from the gopher through connected tunnel cells.
    // If the gopher is closer through the sand, the gopher's own cell wins and it burrows straight there.
    float[,] tunnelDist;
    readonly Queue<Vector2Int> flood = new Queue<Vector2Int>();

    Vector2 FastestWayToPlayer()
    {
        int cols = soil.cols, rows = soil.SurfaceRow;            // underground cells only
        if (tunnelDist == null || tunnelDist.GetLength(0) != cols) tunnelDist = new float[cols, soil.rows];
        for (int x = 0; x < cols; x++)
            for (int y = 0; y < rows; y++) tunnelDist[x, y] = float.MaxValue;

        // start: open tunnel cells right around the gopher, at their real distance from it
        flood.Clear();
        for (int x = 0; x < cols; x++)
            for (int y = 0; y < rows; y++)
            {
                var c = new Vector2Int(x, y);
                if (!OpenCell(c)) continue;
                float d = Vector2.Distance(soil.CellCenter(c), player.Pos);
                if (d <= soil.cellPx * 1.5f) { tunnelDist[x, y] = d; flood.Enqueue(c); }
            }
        if (flood.Count == 0) return player.Pos;                  // gopher isn't near any tunnel: go straight at it

        while (flood.Count > 0)
        {
            Vector2Int c = flood.Dequeue();
            foreach (Vector2Int d in dirs)
            {
                Vector2Int n = c + d;
                if (n.x < 0 || n.y < 0 || n.x >= cols || n.y >= rows || !OpenCell(n)) continue;
                if (!soil.IsPathOpen(c, n)) continue;
                float nd = tunnelDist[c.x, c.y] + soil.cellPx;
                if (nd < tunnelDist[n.x, n.y]) { tunnelDist[n.x, n.y] = nd; flood.Enqueue(n); }
            }
        }

        Vector2 best = player.Pos;
        float bestTime = Vector2.Distance(pos, player.Pos) / burrowSpeed;   // straight through the sand
        for (int x = 0; x < cols; x++)
            for (int y = 0; y < rows; y++)
            {
                if (tunnelDist[x, y] == float.MaxValue) continue;
                Vector2 center = soil.CellCenter(new Vector2Int(x, y));
                float time = Vector2.Distance(pos, center) / burrowSpeed + tunnelDist[x, y] / tunnelSpeed;
                if (time < bestTime) { bestTime = time; best = center; }
            }
        return best;
    }

    bool OpenCell(Vector2Int c) => soil.IsDug(c) && soil.IsOpenAt(soil.CellCenter(c));

    // At a cell center: choose which open neighbor to go to next.
    void PickNextCell()
    {
        Vector2Int here = soil.PixelToCell(pos);
        var options = new List<Vector2Int>();
        foreach (Vector2Int d in dirs)
        {
            Vector2Int next = here + d;
            if (next.y >= soil.SurfaceRow) continue;                 // stay underground
            if (d == -facing) continue;                              // don't turn back...
            if (soil.IsPathOpen(here, next)) options.Add(d);
        }
        if (options.Count == 0 && soil.IsPathOpen(here, here - facing) && here.y - facing.y < soil.SurfaceRow)
            options.Add(-facing);                                    // ...unless it's a dead end
        if (options.Count == 0) return;                              // boxed in: wait (it will burrow out)

        Vector2Int pick = options[Random.Range(0, options.Count)];
        if (fleeing || Random.value < chaseChance)
        {
            float best = float.MaxValue;
            foreach (Vector2Int d in options)
            {
                float dist = Vector2.Distance(soil.CellCenter(here + d), Goal);
                if (dist < best) { best = dist; pick = d; }
            }
        }
        facing = pick;
        target = soil.CellCenter(here + pick);
    }

    void Draw()
    {
        // pose: strike if the gopher is just ahead, otherwise crawl frames in turn (frozen when buried)
        Vector2 d = player.Pos - pos;
        bool ahead = Vector2.Dot(d, facing) > 0f && Vector2.Dot(d, facing) < strikeRange
                     && Mathf.Abs(Vector2.Dot(d, new Vector2(facing.y, -facing.x))) < 6f;
        bool rear = kind == Kind.FireAnts ? sting != Sting.None : mode == Mode.Tunnel && ahead;
        if (strike != null && buryStage == 0 && rear) sr.sprite = strike;
        else if (buryStage == 0) sr.sprite = slither[(int)(Time.time * slitherFps) % slither.Length];

        transform.position = soil.PixelToWorld(pos);
        sr.flipX = facing == Vector2Int.left;
        float angle = facing == Vector2Int.up ? 90f : facing == Vector2Int.down ? -90f : 0f;
        transform.rotation = Quaternion.Euler(0, 0, angle);

        // pile sits upright on the snake no matter which way the snake faces
        pile.transform.rotation = Quaternion.identity;
        pile.transform.position = soil.PixelToWorld(pos + new Vector2(0f, -6f));

        // sting cloud: starts just in front and points the way the ants face
        if (cloud != null)
        {
            cloud.transform.position = soil.PixelToWorld(pos + (Vector2)facing * 6f);
            float a = facing == Vector2Int.up ? 90f : facing == Vector2Int.down ? -90f : facing == Vector2Int.left ? 180f : 0f;
            cloud.transform.rotation = Quaternion.Euler(0, 0, a);
            cloud.flipX = false;
        }
    }

    // Placeholder fire ants, 16 x 12 facing right: two big ants, each with a round darker
    // abdomen (with a shine), thin waist, reddish thorax and head, antenna and legs.
    // Bright enough to read against the dark tunnel.
    static readonly string[] antShape =
    {                                   // rows top to bottom, 9 wide, head on the right
        "...l.l.n.",                    // legs, antenna
        ".aa..t.hh",                    // abdomen, thorax, head
        "aaAaptthh",                    // A = shine, p = waist
        ".aa..t.h.",
        "..l.l.l..",                    // legs
    };

    Sprite MakeAntSprite()
    {
        const int w = 16, h = 12;
        Texture2D tex = new Texture2D(w, h);
        tex.filterMode = FilterMode.Point;
        tex.SetPixels(new Color[w * h]);                            // clear
        int[,] spots = { { 0, 6 }, { 6, 0 } };                      // bottom-left corner of each ant
        for (int i = 0; i < spots.GetLength(0); i++)
            for (int r = 0; r < antShape.Length; r++)
                for (int c = 0; c < antShape[r].Length; c++)
                {
                    char ch = antShape[r][c];
                    if (ch == '.') continue;
                    Color col = ch == 'a' ? antAbdomenColor
                              : ch == 'A' ? antShineColor
                              : ch == 't' || ch == 'h' ? antColor
                              : antLegColor;
                    tex.SetPixel(spots[i, 0] + c, spots[i, 1] + antShape.Length - 1 - r, col);
                }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), soil.pixelsPerUnit);
    }

    // Sting cloud pointing right, pivot at its left end: a swarm of red specks, thicker near the ants.
    Sprite MakeCloud()
    {
        int w = stingCells * soil.cellPx, h = 9;
        Texture2D tex = new Texture2D(w, h);
        tex.filterMode = FilterMode.Point;
        tex.SetPixels(new Color[w * h]);                            // clear
        // 2-pixel dashes (tiny ants), more of them near the colony, thinning toward the tip
        for (int i = 0; i < w * 2; i++)
        {
            int x = Random.Range(0, w - 1);
            float thick = 1f - 0.5f * x / w;
            if (Random.value > thick) continue;
            int y = h / 2 + Random.Range(-Mathf.RoundToInt(4 * thick), Mathf.RoundToInt(4 * thick) + 1);
            tex.SetPixel(x, y, antAbdomenColor);
            tex.SetPixel(x + 1, y, antColor);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0f, 0.5f), soil.pixelsPerUnit);
    }

    // Rounded heap of sand, pivot at the bottom middle.
    Sprite MakePile(int w, int h)
    {
        Texture2D t = new Texture2D(w, h);
        t.filterMode = FilterMode.Point;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float halfW = (w / 2f) * Mathf.Sqrt(1f - (y + 0.5f) / h);
                bool inside = Mathf.Abs(x + 0.5f - w / 2f) <= halfW;
                Color c = Color.clear;
                if (inside) c = Random.value < 0.18f ? sandColor * 0.85f : sandColor;
                c.a = inside ? 1f : 0f;
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), soil.pixelsPerUnit);
    }

    // 14 x 8 placeholder facing right: cream body, dark blotches, head on the right.
    Sprite MakeSprite()
    {
        const int w = 14, h = 8;
        Texture2D tex = new Texture2D(w, h);
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // wavy body 4 pixels thick, head a bit taller at the right
                int mid = 3 + Mathf.RoundToInt(Mathf.Sin(x * 0.7f));
                int halfThick = x >= w - 4 ? 3 : 2;
                bool inBody = Mathf.Abs(y - mid) < halfThick && x > 0;
                Color c = Color.clear;
                if (inBody) c = (x % 4 == 1 && x < w - 4) ? blotchColor : bodyColor;
                tex.SetPixel(x, y, c);
            }
        int headMid = 3 + Mathf.RoundToInt(Mathf.Sin((w - 2) * 0.7f));
        tex.SetPixel(w - 2, headMid + 1, eyeColor);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), soil.pixelsPerUnit);
    }
}
