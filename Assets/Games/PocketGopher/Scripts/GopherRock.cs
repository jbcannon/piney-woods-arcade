using UnityEngine;

// Pocket Gopher Dig, phase 5: a chunk of limestone (Dig Dug's falling rock).
//  - Sits in the soil. The gopher can't dig into it.
//  - When the space under it is dug out (and the gopher isn't right under it), it wobbles,
//    then falls straight down, breaking through thin sand, until it lands on solid soil.
//  - Falling, it crushes snakes and the gopher. Then it crumbles away.
// Created by GopherSoil; no setup needed in the scene.
public class GopherRock : MonoBehaviour
{
    public float wobbleTime = 0.8f;
    public float fallSpeed = 70f;           // art pixels per second
    public float crumbleTime = 0.5f;
    public float crushDistance = 11f;

    [Header("Placeholder colors")]
    public Color stoneColor = new Color32(206, 198, 176, 255);
    public Color edgeColor = new Color32(128, 118, 98, 255);
    public Color crackColor = new Color32(156, 146, 122, 255);
    public Color shellColor = new Color32(250, 246, 232, 255);

    enum State { Resting, Wobbling, Falling, Landed }
    State state;

    GopherSoil soil;
    GopherPlayer player;
    SpriteRenderer sr;
    Vector2 pos;
    float timer;
    int crushed;

    public Vector2 Pos => pos;
    // resting or wobbling: solid, the gopher bumps into it
    public bool IsSolid => state == State.Resting || state == State.Wobbling;

    public void Init(GopherSoil s, GopherPlayer p, Vector2Int cell)
    {
        soil = s;
        player = p;
        pos = soil.CellCenter(cell);
        sr = gameObject.AddComponent<SpriteRenderer>();
        var art = soil.rockSprites;
        sr.sprite = art != null && art.Length > 0 ? art[Random.Range(0, art.Length)] : MakeSprite();
        sr.sortingOrder = 8;
        Draw(0f);
    }

    void Update()
    {
        if (soil == null) return;
        if (GopherPlayer.Dying) return;      // hold still during the death moment
        float shake = 0f;

        switch (state)
        {
            case State.Resting:
                if (OpenBelow() && !PlayerRightBelow())
                {
                    state = State.Wobbling;
                    timer = wobbleTime;
                    GopherAudio.Play(GopherAudio.Sfx.RockWobble);
                }
                break;

            case State.Wobbling:
                timer -= Time.deltaTime;
                shake = Mathf.Repeat(timer * 12f, 1f) < 0.5f ? -1f : 1f;
                if (timer <= 0f)
                {
                    state = State.Falling;
                    GopherAudio.Play(GopherAudio.Sfx.RockFall, 0.7f);
                }
                break;

            case State.Falling:
                pos.y -= fallSpeed * Time.deltaTime;
                soil.Carve(pos);                         // breaks through thin sand as it goes
                crushed = soil.CrushUnder(pos, crushDistance, crushed);   // more snakes under one rock = more points
                if (OnSolidGround())
                {
                    state = State.Landed;
                    timer = crumbleTime;
                    GopherAudio.Play(GopherAudio.Sfx.RockCrash, crushed > 0 ? 1f : 0.7f, crushed > 0 ? 0.85f : 1f);
                }
                break;

            case State.Landed:
                timer -= Time.deltaTime;
                sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(timer / crumbleTime));
                if (timer <= 0f) soil.RemoveRock(this);
                break;
        }
        Draw(shake);
    }

    // The cell under it has been dug out (checks a few points across its width).
    bool OpenBelow()
    {
        float y = pos.y - soil.cellPx * 0.7f;
        return soil.IsOpenAt(new Vector2(pos.x - 4, y)) && soil.IsOpenAt(new Vector2(pos.x, y)) && soil.IsOpenAt(new Vector2(pos.x + 4, y));
    }

    // Like Dig Dug: it won't drop while the gopher is still in the space right under it.
    bool PlayerRightBelow()
    {
        Vector2 d = player.Pos - pos;
        return Mathf.Abs(d.x) < soil.cellPx - 2 && d.y < 0f && d.y > -soil.cellPx * 1.5f;
    }

    // Solid soil a few pixels under its bottom edge (a thin seam of sand doesn't stop it).
    bool OnSolidGround()
    {
        float bottom = pos.y - soil.cellPx / 2f;
        if (bottom <= 1f) { pos.y = soil.cellPx / 2f; return true; }
        return !soil.IsOpenAt(new Vector2(pos.x, bottom - 3f));
    }

    void Draw(float shakeX)
    {
        transform.position = soil.PixelToWorld(pos + new Vector2(shakeX, 0f));
    }

    // 16 x 14 chunk of shelly limestone, different every time: lumpy outline, lit from the
    // top left, blotchy, with pits, a crack and a few shell bits.
    Sprite MakeSprite()
    {
        const int w = 16, h = 14;
        Texture2D tex = new Texture2D(w, h);
        tex.filterMode = FilterMode.Point;
        float cx = (w - 1) / 2f, cy = (h - 1) / 2f;
        float p1 = Random.value * 6.3f, p2 = Random.value * 6.3f, seed = Random.value * 100f;

        bool Inside(int x, int y)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return false;
            float dx = (x - cx) / (w / 2f), dy = (y - cy) / (h / 2f);
            float ang = Mathf.Atan2(dy, dx);
            float lumpy = 0.86f + 0.09f * Mathf.Sin(ang * 3f + p1) + 0.06f * Mathf.Sin(ang * 5f + p2);
            return Mathf.Sqrt(dx * dx + dy * dy) <= lumpy;
        }

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = Color.clear;
                if (Inside(x, y))
                {
                    bool edge = !Inside(x - 1, y) || !Inside(x + 1, y) || !Inside(x, y - 1) || !Inside(x, y + 1);
                    // light from the top left, darker to the bottom right, plus blotches
                    float light = 1.08f - 0.22f * ((x / (float)w) + (1f - y / (float)h)) / 2f;
                    light *= 0.9f + 0.2f * Mathf.PerlinNoise(x * 0.35f + seed, y * 0.35f + seed);
                    c = edge ? edgeColor : Shade(stoneColor, light);
                    if (!edge && Random.value < 0.07f) c = crackColor;                 // pits
                }
                tex.SetPixel(x, y, c);
            }

        // a crack wandering across
        int kx = Random.Range(4, w - 6), ky = Random.Range(4, h - 4);
        for (int i = 0; i < 5; i++)
        {
            if (Inside(kx, ky) && Inside(kx + 1, ky) && Inside(kx - 1, ky)) tex.SetPixel(kx, ky, Shade(crackColor, 0.85f));
            kx++;
            ky += Random.Range(-1, 2);
        }

        // shell bits: a couple of short white flecks and sometimes a tiny fan
        for (int i = Random.Range(2, 5); i > 0; i--)
        {
            int x = Random.Range(3, w - 4), y = Random.Range(3, h - 3);
            if (!Inside(x - 1, y) || !Inside(x + 2, y)) continue;
            tex.SetPixel(x, y, shellColor);
            if (Random.value < 0.6f) tex.SetPixel(x + 1, y, shellColor);
            if (Random.value < 0.3f) { tex.SetPixel(x, y + 1, shellColor); tex.SetPixel(x + 1, y + 1, Shade(shellColor, 0.8f)); }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), soil.pixelsPerUnit);
    }

    static Color Shade(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, 1f);
}
