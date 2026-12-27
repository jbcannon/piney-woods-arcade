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
    public int maxLoad = 12;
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
    GopherLoadMeter meter;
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
    public bool Safe => safeTimer > 0f;

    static readonly Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    public void Init(GopherSoil s, Vector2 startPx)
    {
        soil = s;
        pos = startPos = startPx;
        sr = gameObject.AddComponent<SpriteRenderer>();
        placeholder = MakeSprite();
        sr.sprite = soil.gopherWalk != null ? soil.gopherWalk : placeholder;
        sr.sortingOrder = 10;
        transform.position = soil.PixelToWorld(pos);

        // load meter in the strip above the board, top left
        meter = new GameObject("LoadMeter").AddComponent<GopherLoadMeter>();
        meter.transform.SetParent(soil.transform, false);
        meter.Build(maxLoad, soil.pixelsPerUnit, new Vector2(-152f, 80f));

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
        safeTimer = safeTime;
        if (GopherGame.instance != null && !GopherGame.instance.LoseLife()) return;   // game over

        pos = startPos;
        facing = Vector2Int.right;
        soil.ResetSnakes();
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

        if (safeTimer > 0f)
        {
            safeTimer -= Time.deltaTime;
            sr.enabled = safeTimer <= 0f || Mathf.Repeat(safeTimer * 8f, 1f) < 0.5f;
        }

        // one kick at a time: mashing faster than the kick itself does nothing
        if (Input.GetKeyDown(KeyCode.Space) && kickTimer <= 0f && !justStarted) Kick();
        if (kickTimer > 0f) kickTimer -= Time.deltaTime;

        // sand spray in front while kicking
        kickSpray.enabled = kickTimer > 0f;
        kickSpray.transform.position = soil.PixelToWorld(pos + (Vector2)facing * 10f);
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
        meter.Show(load);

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
        transform.position = soil.PixelToWorld(pos + bob);
        UpdateLook();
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
    [Tooltip("Pile size at a full load (art px); it grows with each tile of sand.")]
    public Vector2Int fullPile = new Vector2Int(10, 7);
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
                float k = (float)load / maxLoad;
                pileSprites[load] = soil.MakeMound(Mathf.Max(3, Mathf.RoundToInt(3 + (fullPile.x - 3) * k)),
                                                   Mathf.Max(2, Mathf.RoundToInt(2 + (fullPile.y - 2) * k)));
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

    static bool Held(Vector2Int d)
    {
        if (d == Vector2Int.up) return Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
        if (d == Vector2Int.down) return Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S);
        if (d == Vector2Int.left) return Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
        return Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
    }

    static bool Pressed(Vector2Int d)
    {
        if (d == Vector2Int.up) return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
        if (d == Vector2Int.down) return Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
        if (d == Vector2Int.left) return Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
        return Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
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
