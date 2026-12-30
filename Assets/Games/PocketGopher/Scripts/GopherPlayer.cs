using UnityEngine;

// Pocket Gopher Dig: the gopher.
//  - Arrow keys or WASD. Moves along the grid lines like Dig Dug:
//    it can only turn when it's lined up with a row or column.
//    Press a new direction early and it keeps going until it reaches the corner, then turns.
//  - Digs wherever it goes. Slower through fresh soil, faster in old tunnels and on the surface.
//  - Each new cell dug adds 1 to the sand load. Full = can't dig fresh soil.
//    Reaching the surface dumps the load into a mound.
//  - Space kicks sand at a snake in front (Dig Dug's pump): 4 kicks buries it.
//  - Caught by a snake or crushed by limestone: loses a life (GopherGame), respawns at the start.
//  - Placeholder art drawn in code (a brown blob with orange teeth).
// Created by GopherSoil; no setup needed in the scene.
public class GopherPlayer : MonoBehaviour
{
    [Header("Speed (art pixels per second)")]
    public float walkSpeed = 40f;         // old tunnels and the surface
    public float digSpeed = 26f;          // fresh soil

    [Tooltip("How close (art pixels) to a corner counts as being at it, for turning.")]
    public float turnTolerance = 4f;

    [Header("Sand load")]
    [Tooltip("Tiles of sand the gopher can carry. Full = can't dig fresh soil until it dumps on the surface.")]
    public int maxLoad = 10;
    public int load;

    [Header("Kick sand (Space)")]
    [Tooltip("How far in front the kick reaches, in art pixels.")]
    public float kickReach = 20f;
    [Tooltip("Seconds the gopher stands still for each kick.")]
    public float kickTime = 0.15f;
    public Color kickSandColor = new Color32(222, 200, 150, 255);

    [Header("Caught")]
    [Tooltip("Seconds of blinking after respawning, when snakes can't catch you.")]
    public float safeTime = 2f;

    [Header("Placeholder colors")]
    public Color furColor = new Color32(140, 96, 60, 255);
    public Color bellyColor = new Color32(186, 140, 96, 255);
    public Color toothColor = new Color32(240, 160, 48, 255);
    public Color eyeColor = new Color32(20, 14, 10, 255);

    GopherSoil soil;
    SpriteRenderer sr;
    SpriteRenderer kickSpray;
    Vector2 pos, startPos;                    // center, in board art pixels
    Vector2Int facing = Vector2Int.right;
    Vector2Int lastPressed;
    bool digging;
    float kickTimer, safeTimer;
    bool playingLastFrame;                    // so the Space that starts a level isn't also a kick
    bool moving;
    int lastStep;
    Sprite placeholder;

    [Header("On the surface")]
    [Tooltip("How far down (art pixels) he is drawn so his feet touch the dirt under the grass line.")]
    public int surfaceDrop = 3;

    [Header("Walk bob")]
    [Tooltip("Steps per second: the walking sprite bobs up a pixel on every other step.")]
    public float stepRate = 8f;

    [Tooltip("Gopher color under the UV light on the glow bonus round (soft pink, like the real thing).")]
    public Color glowColor = new Color32(255, 176, 200, 255);

    public Vector2 Pos => pos;

    // Bonus round: shows over the violet UV tint, glowing pink.
    public void SetGlow(bool on)
    {
        sr.sortingOrder = on ? 32 : 10;
        sr.color = on ? glowColor : Color.white;
    }
    public bool Safe => safeTimer > 0f || dyingTimer > 0f;

    [Tooltip("Seconds everything freezes after getting caught, so you see what got you (the sting cloud, the snake).")]
    public float dieTime = 1.4f;
    public Color hurtColor = new Color32(255, 90, 70, 255);
    public static bool Dying;              // snakes and ants freeze while this is true
    float dyingTimer;
    bool lastLife;
    Color aliveColor = Color.white;

    static readonly Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    public void Init(GopherSoil s, Vector2 startPx)
    {
        soil = s;
        Dying = false;
        pos = startPos = startPx;
        sr = gameObject.AddComponent<SpriteRenderer>();
        placeholder = MakeSprite();
        sr.sprite = soil.gopherWalk != null ? soil.gopherWalk : placeholder;
        sr.sortingOrder = 10;
        transform.position = soil.PixelToWorld(pos + GroundFix());

        ShowLoad();

        // kick spray: a little cloud of sand specks
        kickSpray = new GameObject("KickSand").AddComponent<SpriteRenderer>();
        kickSpray.transform.SetParent(transform, false);
        kickSpray.sprite = MakeSpray();
        kickSpray.sortingOrder = 12;
        kickSpray.enabled = false;
    }

    // Caught by a snake or crushed: lose a life. If there are lives left, back to the
    // start, blink for a moment, snakes go home.
    public void Caught()
    {
        if (Safe) return;                     // only once per catch
        // freeze on the spot first; Respawn() runs when the death moment is over
        lastLife = GopherGame.instance != null && !GopherGame.instance.LoseLife();
        dyingTimer = dieTime;
        Dying = true;
        aliveColor = sr.color;
        kickSpray.enabled = false;
    }

    void Respawn()
    {
        Dying = false;
        sr.color = aliveColor;
        sr.flipY = false;
        if (lastLife) { GopherGame.instance.GameOver(); return; }
        safeTimer = safeTime;
        pos = startPos;
        facing = Vector2Int.right;
        soil.ResetSnakes();
        transform.position = soil.PixelToWorld(pos + GroundFix());
        UpdateLook();
    }

    void Update()
    {
        if (soil == null) return;
        if (GopherGame.instance != null && !GopherGame.instance.Playing)
        {
            playingLastFrame = false;
            return;
        }
        bool justStarted = !playingLastFrame;
        playingLastFrame = true;

        // death moment: flash red, flip belly-up, then respawn
        if (dyingTimer > 0f)
        {
            dyingTimer -= Time.deltaTime;
            sr.color = Mathf.Repeat(dyingTimer * 6f, 1f) < 0.5f ? hurtColor : aliveColor;
            sr.flipY = dyingTimer < dieTime * 0.6f;
            if (dyingTimer <= 0f) Respawn();
            return;
        }

        if (safeTimer > 0f)
        {
            safeTimer -= Time.deltaTime;
            sr.enabled = safeTimer <= 0f || Mathf.Repeat(safeTimer * 8f, 1f) < 0.5f;
        }

        // one kick at a time: mashing faster than the kick itself does nothing
        if (GameKeys.Pressed(GameKeys.Kick) && kickTimer <= 0f && !justStarted) Kick();
        if (kickTimer > 0f) kickTimer -= Time.deltaTime;

        // sand spray in front while kicking
        kickSpray.enabled = kickTimer > 0f;
        kickSpray.transform.position = soil.PixelToWorld(pos + (Vector2)facing * 10f + GroundFix());
        kickSpray.transform.rotation = Quaternion.identity;

        Vector2Int want = kickTimer > 0f ? Vector2Int.zero : ReadInput();
        moving = false;
        if (want != Vector2Int.zero)
        {
            Vector2 before = pos;
            Move(want, (digging ? digSpeed : walkSpeed) * Time.deltaTime);
            moving = pos != before;

            // full of sand: old tunnels and the surface only, no fresh soil
            if (load >= maxLoad && soil.WouldDig(pos)) pos = before;

            // can't dig into limestone
            if (soil.HitsRock(pos)) pos = before;
        }

        // entering a cell nobody has dug yet adds a tile of sand to the load
        Vector2Int cell = soil.PixelToCell(pos);
        bool newCell = !soil.IsDug(cell);
        digging = soil.Carve(pos);
        if (newCell && soil.IsDug(cell)) load = Mathf.Min(load + 1, maxLoad);

        // popping out on the surface dumps the load into a mound
        if (cell.y == soil.SurfaceRow && load > 0)
        {
            soil.AddMound(pos.x, (float)load / maxLoad);
            GopherAudio.Play(GopherAudio.Sfx.Dump);
            load = 0;
        }
        ShowLoad();

        // footstep sounds: a scrape on every other step while digging, a soft footfall walking
        int stepNow = (int)(Time.time * stepRate);
        if (moving && stepNow != lastStep)
        {
            if (digging) { if (stepNow % 2 == 0) GopherAudio.Play(GopherAudio.Sfx.Dig, 1f, Random.Range(0.92f, 1.08f)); }
            else GopherAudio.Play(GopherAudio.Sfx.Step, 1f, Random.Range(0.9f, 1.1f));
        }
        lastStep = stepNow;

        // walking bob: up one pixel on every other step (sideways when in a vertical tunnel)
        Vector2 bob = Vector2.zero;
        if (moving && !digging && Mathf.Repeat(Time.time * stepRate, 2f) >= 1f)   // up on odd steps
            bob = facing.x != 0 ? Vector2.up : Vector2.right * -facing.y;
        transform.position = soil.PixelToWorld(pos + bob + GroundFix());
        UpdateLook();
    }

    // The sand meter is in the score strip, made by GopherGame.
    void ShowLoad()
    {
        if (GopherGame.instance != null) GopherGame.instance.ShowLoad(load, maxLoad);
    }

    void Kick()
    {
        kickTimer = kickTime;
        GopherSnake target = soil.FindKickTarget(pos, facing, kickReach);
        if (target == null) { GopherAudio.Play(GopherAudio.Sfx.Kick, 0.6f); return; }   // kicking at nothing
        // each kick on the same enemy is a step higher (4 kicks to bury)
        GopherAudio.Play(GopherAudio.Sfx.Kick, 1f, Mathf.Pow(1.12f, target.BuryStage));
        if (target.Kick())
        {
            soil.SnakeKicked(target);
            GopherAudio.Play(GopherAudio.Sfx.Bury);
        }
    }

    // The newest key pressed wins, so holding Right and tapping Up turns up.
    Vector2Int ReadInput()
    {
        foreach (Vector2Int d in dirs)
            if (Pressed(d)) lastPressed = d;
        if (lastPressed != Vector2Int.zero && Held(lastPressed)) return lastPressed;
        foreach (Vector2Int d in dirs)
            if (Held(d)) return d;
        return Vector2Int.zero;
    }

    void Move(Vector2Int want, float step)
    {
        bool horizontal = want.x != 0;

        // To go left/right you must be on a row line; to go up/down, on a column line.
        float cross = horizontal ? pos.y : pos.x;
        float line = soil.NearestCenterLine(cross);

        if (Mathf.Abs(cross - line) <= turnTolerance)
        {
            // close enough: line up and go
            if (horizontal) pos.y = line; else pos.x = line;
            facing = want;
            pos += (Vector2)want * step;
        }
        else
        {
            // not at a corner yet: keep heading the old way until we get there
            pos += (Vector2)facing * step;
        }

        // stay on the board
        float half = soil.cellPx / 2f;
        pos.x = Mathf.Clamp(pos.x, half, soil.WidthPx - half);
        pos.y = Mathf.Clamp(pos.y, half, soil.HeightPx - half);
    }

    // ---------- push pile: the sand he's shoving along, in front of his chest ----------
    [Header("Push pile")]
    [Tooltip("Pile size with one tile of sand (art px).")]
    public Vector2Int smallPile = new Vector2Int(3, 2);
    [Tooltip("Pile size at a full load (art px); it grows with each tile of sand. 12 tall nearly fills a tunnel.")]
    public Vector2Int bigPile = new Vector2Int(18, 12);
    [Tooltip("How far in front of his center the pile starts (art px).")]
    public float pileOffset = 10f;
    SpriteRenderer pile;
    Sprite[] pileSprites;
    int pileShown = -1;

    void UpdatePushPile()
    {
        if (pile == null)
        {
            pile = new GameObject("PushPile").AddComponent<SpriteRenderer>();
            pile.transform.SetParent(transform, false);
            pile.sortingOrder = sr.sortingOrder + 1;
            pileSprites = new Sprite[maxLoad + 1];
        }
        pile.enabled = load > 0 && kickTimer <= 0f;
        if (load > 0 && load != pileShown)
        {
            if (pileSprites[load] == null)
            {
                float k = maxLoad > 1 ? (load - 1f) / (maxLoad - 1f) : 1f;     // 0 at one tile, 1 when full
                pileSprites[load] = soil.MakeMound(Mathf.RoundToInt(Mathf.Lerp(smallPile.x, bigPile.x, k)),
                                                   Mathf.RoundToInt(Mathf.Lerp(smallPile.y, bigPile.y, k)));
            }
            pile.sprite = pileSprites[load];
            pileShown = load;
        }
        // in front of him, sitting on the tunnel floor; follows his flip and rotation
        bool left = facing == Vector2Int.left;
        float w = pile.sprite != null ? pile.sprite.rect.width : 0f;
        float x = (pileOffset + Mathf.Floor(w / 2f)) * (left ? -1f : 1f);
        pile.transform.localPosition = new Vector3(x, -soil.tunnelPx / 2f, 0f) / soil.pixelsPerUnit;
        pile.flipX = left;
    }

    // Faces left/right by flipping, up/down by rotating.

    // On the surface his feet go down through the green grass line to the bare dirt. This only caps how
    // high he is drawn (where he really is doesn't change), so he doesn't hop when he climbs out of a hole.
    Vector2 GroundFix()
    {
        float top = soil.CellCenter(new Vector2Int(0, soil.SurfaceRow)).y - surfaceDrop;
        return Vector2.down * Mathf.Max(0f, pos.y - top);
    }

    void UpdateLook()
    {
        // pose: kicking, digging fresh soil, or walking (real art if it's set on GopherSoil)
        Sprite pose = soil.gopherWalk;
        var cycle = soil.gopherWalkCycle;
        if (moving && cycle != null && cycle.Length > 0)
            pose = cycle[(int)(Time.time * stepRate) % cycle.Length];
        if (kickTimer > 0f && soil.gopherKick != null) pose = soil.gopherKick;
        else if (digging && moving && soil.gopherDig != null) pose = soil.gopherDig;
        sr.sprite = pose != null ? pose : placeholder;

        sr.flipX = facing == Vector2Int.left;
        UpdatePushPile();
        float angle = facing == Vector2Int.up ? 90f : facing == Vector2Int.down ? -90f : 0f;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    static bool Held(Vector2Int d) => GameKeys.Held(KeysFor(d));
    static bool Pressed(Vector2Int d) => GameKeys.Pressed(KeysFor(d));

    static KeyCode[] KeysFor(Vector2Int d)
    {
        if (d == Vector2Int.up) return GameKeys.Up;
        if (d == Vector2Int.down) return GameKeys.Down;
        return d == Vector2Int.left ? GameKeys.Left : GameKeys.Right;
    }

    // 14 x 14 placeholder facing right: round brown body, pale belly, eye, orange teeth.
    Sprite MakeSprite()
    {
        const int n = 14;
        Texture2D tex = new Texture2D(n, n);
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x - 6.5f) / 6.8f, dy = (y - 6f) / 5.5f;
                bool inBody = dx * dx + dy * dy <= 1f;
                Color c = Color.clear;
                if (inBody) c = y < 4 ? bellyColor : furColor;
                tex.SetPixel(x, y, c);
            }
        tex.SetPixel(10, 8, eyeColor);                       // eye
        tex.SetPixel(13, 4, toothColor);                     // teeth stick out the front
        tex.SetPixel(13, 3, toothColor);
        tex.SetPixel(12, 3, toothColor);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), soil.pixelsPerUnit);
    }

    // 8 x 8 cloud of sand specks for the kick.
    Sprite MakeSpray()
    {
        const int n = 8;
        Texture2D tex = new Texture2D(n, n);
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                tex.SetPixel(x, y, Random.value < 0.35f ? kickSandColor : Color.clear);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), soil.pixelsPerUnit);
    }
}
