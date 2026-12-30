using UnityEngine;

// Pocket Gopher Dig, phase 8: things to pick up.
//  - Tuber: buried in the shallow top soil (2 per level). Pocket gophers eat roots and tubers.
//  - Fossils (sand dollar, scallop, shark tooth, sea urchin): hidden in the limestone
//    layer, bigger and brighter than the shell bits. Dig to one to pick it up.
// The gopher picks one up by touching it. Created by GopherSoil; no setup needed.
public class GopherPickup : MonoBehaviour
{
    public enum Kind { Tuber, SandDollar, Scallop, SharkTooth, SeaUrchin, Scorpion, Glowworm, Millipede }

    [Tooltip("How close (art pixels) the gopher has to get to pick it up.")]
    public float grabDistance = 8f;

    Kind kind;
    GopherSoil soil;
    GopherPlayer player;
    SpriteRenderer sr;
    Vector2 pos;

    public Kind Type => kind;
    public bool IsFossil => kind >= Kind.SandDollar && kind <= Kind.SeaUrchin;
    public bool IsGlow => kind >= Kind.Scorpion;          // glow bonus round only
    public string Name => kind switch
    {
        Kind.Tuber => "ROOT TUBER",
        Kind.SandDollar => "SAND DOLLAR",
        Kind.Scallop => "SCALLOP",
        Kind.SharkTooth => "SHARK TOOTH",
        Kind.SeaUrchin => "SEA URCHIN",
        Kind.Scorpion => "SCORPION",
        Kind.Glowworm => "GLOWWORM",
        _ => "MILLIPEDE",
    };

    // pos: art pixels on the board. Tubers sit on it (bottom edge); fossils are centered on it.
    public void Init(GopherSoil s, GopherPlayer p, Kind k, Vector2 posPx)
    {
        soil = s;
        player = p;
        kind = k;
        pos = posPx;
        sr = gameObject.AddComponent<SpriteRenderer>();
        Sprite art = kind switch
        {
            Kind.Tuber => soil.tuberSprite,
            Kind.SandDollar => soil.sandDollarSprite,
            Kind.Scallop => soil.scallopSprite,
            Kind.SharkTooth => soil.sharkToothSprite,
            Kind.SeaUrchin => soil.seaUrchinSprite,
            _ => null,                                        // glowing things: placeholder art for now
        };
        sr.sprite = art != null ? art : MakeSprite();
        sr.sortingOrder = IsGlow ? 31 : 2;                   // in the soil, over the light shafts; glowing things show over the UV tint
        glowPhase = Random.Range(0f, 6.28f);
        transform.position = soil.PixelToWorld(pos);
        if (IsFossil) MakeTwinkle();
    }

    // ---------- fossil twinkle: a small white star flashes on the fossil every few seconds ----------
    [Header("Fossil twinkle")]
    public float twinkleEvery = 2.5f;      // seconds between flashes (random up to 1.5x)
    public float twinkleTime = 0.25f;      // how long a flash shows
    SpriteRenderer twinkle;
    float twinkleTimer;
    float glowPhase;

    void MakeTwinkle()
    {
        string[] star = { ".w.", "www", ".w." };
        Texture2D tex = new Texture2D(3, 3) { filterMode = FilterMode.Point };
        for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
                tex.SetPixel(x, 2 - y, star[y][x] == 'w' ? Color.white : Color.clear);
        tex.Apply();
        var go = new GameObject("Twinkle");
        go.transform.SetParent(transform, false);
        // upper right of the fossil, on whole pixels
        Vector2 size = sr.sprite.rect.size;
        go.transform.localPosition = new Vector3(Mathf.Floor(size.x / 2f) - 1f, Mathf.Floor(size.y / 2f) - 1f) / soil.pixelsPerUnit;
        twinkle = go.AddComponent<SpriteRenderer>();
        twinkle.sprite = Sprite.Create(tex, new Rect(0, 0, 3, 3), new Vector2(0.5f, 0.5f), soil.pixelsPerUnit);
        twinkle.sortingOrder = sr.sortingOrder + 1;
        twinkle.enabled = false;
        twinkleTimer = Random.Range(0f, twinkleEvery);     // fossils don't all flash together
    }

    void UpdateTwinkle()
    {
        twinkleTimer -= Time.deltaTime;
        if (twinkleTimer <= 0f) twinkleTimer = Random.Range(twinkleEvery, twinkleEvery * 1.5f);
        twinkle.enabled = twinkleTimer < twinkleTime;
    }

    void Update()
    {
        if (soil == null) return;
        if (twinkle != null) UpdateTwinkle();
        if (IsGlow)                                          // soft pulse, each at its own pace
        {
            float b = 0.75f + 0.25f * Mathf.Sin(Time.time * 3f + glowPhase);
            sr.color = new Color(b, b, b, 1f);
        }

        // tubers sit on the surface, so measure from the middle of the sprite
        Vector2 center = kind == Kind.Tuber ? pos + new Vector2(0f, 4f) : pos;
        if (Vector2.Distance(player.Pos, center) < grabDistance)
        {
            if (GopherGame.instance != null) GopherGame.instance.PickedUp(this);
            Destroy(gameObject);
        }
    }

    // ---------- placeholder art ----------
    // Rows top to bottom. Letters are colors (see Col), '.' is see-through.

    static readonly string[] tuber =
    {
        "..g.g.....",
        "...gg.g...",
        "..bbbgb...",
        ".bLbbbbbb.",
        "bLbbbbbbbd",
        "bbbbbbbbdd",
        ".bbbbbbdd.",
        "...dd..r..",
    };
    static readonly string[] sandDollar =
    {
        "..www..",
        ".wwpww.",
        "wpwpwpw",
        "wwwcwww",
        "wpwpwpw",
        ".wwpww.",
        "..www..",
    };
    static readonly string[] scallop =
    {
        "wrwrwrw",
        "wrwrwrw",
        "wrwrwrw",
        ".wrwrw.",
        "..wrw..",
        ".ww.ww.",
    };
    static readonly string[] sharkTooth =
    {
        "..k..",
        "..k..",
        ".kkk.",
        ".kkK.",
        "kkkKK",
        "ttttt",
    };
    static readonly string[] seaUrchin =
    {
        "..www..",
        ".wpwpw.",
        "wpwwwpw",
        "wwpwpww",
        "wwwwwww",
    };

    // glow bonus round placeholders (bright UV colors)
    static readonly string[] scorpion =
    {
        "SS.......",
        "..S......",
        "..S..s.s.",
        "...SSSSSS",
        ".....s.s.",
        "........S",
    };
    static readonly string[] glowworm =      // firefly larva: segmented, glowing tail end
    {
        ".oooooo..",
        "ooooooOOO",
        ".o.o.o.O.",
    };
    static readonly string[] millipede =
    {
        ".MMMMMMM.",
        "MMMMMMMMM",
        "m.m.m.m.m",
    };

    static Color Col(char ch) => ch switch
    {
        'S' => new Color32(110, 255, 220, 255),  // scorpion under UV: blue-green
        's' => new Color32(50, 190, 160, 255),
        'O' => new Color32(230, 255, 90, 255),   // glowworm's light: yellow-green
        'o' => new Color32(150, 120, 200, 255),  // glowworm body under UV
        'M' => new Color32(130, 200, 255, 255),  // millipede under UV: blue
        'm' => new Color32(70, 130, 220, 255),
        'g' => new Color32(96, 140, 56, 255),    // leaves
        'b' => new Color32(176, 122, 74, 255),   // tuber skin
        'L' => new Color32(214, 166, 112, 255),  // tuber shine
        'd' => new Color32(122, 80, 48, 255),    // tuber shade
        'r' => new Color32(92, 66, 44, 255),     // rootlet
        'w' => new Color32(252, 250, 240, 255),  // shell white
        'p' => new Color32(200, 192, 170, 255),  // petal / rib shade
        'c' => new Color32(150, 140, 118, 255),  // center
        'k' => new Color32(86, 90, 100, 255),    // tooth (fossil teeth are dark gray)
        'K' => new Color32(60, 62, 70, 255),     // tooth shade
        't' => new Color32(140, 120, 96, 255),   // tooth root
        _ => Color.clear,
    };

    Sprite MakeSprite()
    {
        string[] shape = kind switch
        {
            Kind.Tuber => tuber,
            Kind.SandDollar => sandDollar,
            Kind.Scallop => scallop,
            Kind.SharkTooth => sharkTooth,
            Kind.SeaUrchin => seaUrchin,
            Kind.Scorpion => scorpion,
            Kind.Glowworm => glowworm,
            _ => millipede,
        };
        int w = shape[0].Length, h = shape.Length;
        Texture2D tex = new Texture2D(w, h);
        tex.filterMode = FilterMode.Point;
        for (int r = 0; r < h; r++)
            for (int c = 0; c < w; c++)
                tex.SetPixel(c, h - 1 - r, Col(shape[r][c]));
        tex.Apply();
        // pivot on a whole pixel so odd-sized sprites stay crisp
        float px = Mathf.Floor(w / 2f) / w;
        Vector2 pivot = kind == Kind.Tuber ? new Vector2(px, 0f) : new Vector2(px, Mathf.Floor(h / 2f) / h);
        return Sprite.Create(tex, new Rect(0, 0, w, h), pivot, soil.pixelsPerUnit);
    }
}
