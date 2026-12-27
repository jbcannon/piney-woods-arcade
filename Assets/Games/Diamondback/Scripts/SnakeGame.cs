using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Diamondback: classic grid Snake with placeholder squares.
//  - The snake moves one cell per step. Arrow keys or WASD turn it.
//  - Hitting the edge of the board or your own body ends the game.
//  - Wiregrass is drawn over the snake. It hides you from quail.
//  - Gopher tortoise burrows: slide in, rest, come out the far side.
//  - Prey: there is always one main meal (cotton rat, sometimes a rabbit).
//    Now and then a bonus appears: a fox squirrel that runs off after a few
//    seconds, or a quail that flushes if you come at it out in the open.
// Everything is built in code when the scene starts, so the scene only needs
// the camera and one object with this script.
public class SnakeGame : MonoBehaviour
{
    [System.Serializable]
    public class SpriteSet
    {
        [Tooltip("Frame 0 resting, then its little moves (nibble, ear twitch, graze...).")]
        public Sprite[] frames;
    }

    [System.Serializable]
    public class PreyKind
    {
        public string name;
        public int points;
        [Tooltip("How many segments the snake grows from this meal.")]
        public int grow;
        public Color color;
        [Tooltip("Looks it can come in (male / female, color morphs...). One is picked at random. Empty = colored square.")]
        public SpriteSet[] variants;
    }

    [Header("Board")]
    public int cols = 32;
    public int rows = 14;
    [Tooltip("Size of one cell in art pixels (the screen is 320 x 180 art pixels).")]
    public int cellPx = 10;
    public int pixelsPerUnit = 18;
    [Tooltip("Moves the board in art pixels. Negative Y leaves room for the score at the top.")]
    public Vector2Int boardOffsetPx = new Vector2Int(0, -20);

    [Header("Speed")]
    [Tooltip("Seconds per step at the start. Smaller = faster.")]
    public float startStepTime = 0.16f;
    public float minStepTime = 0.10f;
    [Tooltip("Each meal takes this much off the step time.")]
    public float speedUpPerFood = 0.0015f;
    public int startLength = 4;

    [Header("Prey")]
    public PreyKind cottonRat = new PreyKind { name = "COTTON RAT", points = 10, grow = 1, color = new Color32(150, 140, 130, 255) };
    public PreyKind rabbit = new PreyKind { name = "RABBIT", points = 25, grow = 1, color = new Color32(214, 186, 140, 255) };
    public PreyKind gopherFrog = new PreyKind { name = "GOPHER FROG", points = 15, grow = 1, color = new Color32(160, 150, 112, 255) };
    public PreyKind foxSquirrel = new PreyKind { name = "FOX SQUIRREL", points = 75, grow = 1, color = new Color32(232, 124, 44, 255) };
    public PreyKind quail = new PreyKind { name = "QUAIL", points = 150, grow = 1, color = new Color32(244, 240, 228, 255) };
    [Range(0, 1)] public float rabbitChance = 0.25f;
    [Tooltip("Chance the main meal is a gopher frog instead of a cotton rat.")]
    [Range(0, 1)] public float frogChance = 0.2f;
    [Tooltip("Seconds between frog hops, picked at random in this range. Frogs hop a little but are easy to catch.")]
    public Vector2 frogHopEvery = new Vector2(1.6f, 3.2f);
    [Tooltip("Chance a frog hop goes 2 cells instead of 1.")]
    [Range(0, 1)] public float frogLongHopChance = 0.25f;
    [Tooltip("Chance a frog move is a slow walk (1 cell) instead of a plop.")]
    [Range(0, 1)] public float frogWalkChance = 0.5f;
    public Sprite frogLeapSprite;     // shown mid-plop
    public Sprite frogWalkSprite;     // swapped with its resting frame while it walks
    [Tooltip("Seconds between bonus prey (squirrel or quail), picked at random in this range.")]
    public Vector2 bonusEvery = new Vector2(10, 20);
    [Tooltip("Seconds a fox squirrel stays before running off.")]
    public float squirrelStays = 6f;
    [Tooltip("Seconds between rabbit hops (one cell), picked at random in this range.")]
    public Vector2 rabbitHopEvery = new Vector2(1f, 2.2f);
    [Tooltip("Seconds between squirrel hops: a bit more often than the rabbit, so it's harder to catch.")]
    public Vector2 squirrelHopEvery = new Vector2(0.6f, 1.3f);
    [Tooltip("Chance a rabbit or squirrel hop goes 2 cells instead of 1.")]
    [Range(0, 1)] public float longHopChance = 0.4f;
    [Tooltip("Chance the squirrel dodges out of the way just as you strike (0.27 = 27%).")]
    [Range(0, 1)] public float squirrelDodge = 0.27f;
    [Tooltip("Chance a quail flushes just as you strike, even if you sneaked up through the grass.")]
    [Range(0, 1)] public float quailLastSecondFlush = 0.27f;
    [Tooltip("Seconds between quail steps (one cell, only onto grass).")]
    public Vector2 quailHopEvery = new Vector2(1.5f, 3f);
    [Tooltip("Seconds between a cotton rat's little shuffles (it stays in its cell).")]
    public Vector2 ratShuffleEvery = new Vector2(1f, 3f);
    [Tooltip("Quail flushes if your head gets this close (in cells) while out in the open.")]
    public int flushDistance = 2;

    [Header("Hawk (hide in a burrow, or maybe in the grass)")]
    [Tooltip("Seconds before the first hawk of a game.")]
    public float hawkFirst = 20f;
    [Tooltip("Seconds between hawks, picked at random in this range.")]
    public Vector2 hawkEvery = new Vector2(30, 50);
    [Tooltip("Seconds the shadow circles before it dives.")]
    public float hawkWarning = 4f;
    [Tooltip("Seconds between the hawk's cry and its shadow appearing (a heads-up).")]
    public float hawkHeadsUp = 1.5f;
    public float hawkDiveTime = 0.4f;
    [Tooltip("Chance the hawk still spots you when your head is in grass. Burrow = always safe, open = always caught.")]
    [Range(0, 1)] public float grassCatchChance = 0.3f;
    [Tooltip("How big the hawk and its shadow are drawn (whole numbers keep the pixels crisp).")]
    public float hawkScale = 2f;
    [Tooltip("Seconds a hawk that missed sits on the empty spot before it flies off.")]
    public float hawkLandedTime = 0.8f;
    [Tooltip("How many cells (min, max) from your head, or from the burrow's hole if you're inside, a hawk that didn't see you lands.")]
    public Vector2Int hawkMissDistance = new Vector2Int(4, 6);
    [Tooltip("Caught: lose this share of your body...")]
    [Range(0, 1)] public float hawkTakesShare = 0.33f;
    [Tooltip("...and this many points for every segment lost...")]
    public int hawkPointsPerSegment = 30;
    [Tooltip("...but never less than this.")]
    public int hawkPenaltyPoints = 50;
    [Tooltip("Tick to make any catch end the game, no matter how many lives are left.")]
    public bool hawkEndsGame = false;

    [Header("Lives (rattle segments)")]
    public int startLives = 2;

    [Header("Placeholder colors")]
    public Color outsideColor = new Color32(30, 18, 12, 255);
    public Color boardColor = new Color32(74, 92, 46, 255);
    public Color headColor = new Color32(243, 212, 122, 255);
    public Color bodyColor = new Color32(164, 108, 72, 255);
    public Color deadColor = new Color32(138, 132, 144, 255);

    [Header("Wiregrass (drawn over the snake, not a wall)")]
    public int grassPatches = 14;
    [Tooltip("The green patch on the ground under the grass (alpha = how strong).")]
    public Color grassPatchColor = new Color32(110, 128, 60, 110);
    [Tooltip("How much short grass texture is on the green patch (0 = plain).")]
    public float shortGrassDensity = 3f;
    public int patchMinCells = 10;
    public int patchMaxCells = 22;
    [Tooltip("How many art pixels a tuft sticks up into the cell above it.")]
    public int grassOverhangPx = 3;
    public Color grassColor = new Color32(104, 132, 52, 255);
    public Color grassTipColor = new Color32(176, 168, 88, 255);

    [Header("Gopher tortoise burrows (slide in, rest, come out the far side)")]
    [Tooltip("Steps the snake rests inside once its whole body is in.")]
    public int restSteps = 6;
    [Tooltip("Burrows stay at least this many cells away from the walls.")]
    public int burrowEdgeGap = 2;
    public Color sandColor = new Color32(214, 190, 140, 255);
    public Color holeColor = new Color32(30, 18, 12, 255);

    [Header("Snake art (from Tools/art/draw_diamondback.py). Empty = placeholder squares.")]
    public Sprite straightSprite;
    public Sprite cornerSprite;
    public Sprite bulgeStraightSprite;
    public Sprite bulgeCornerSprite;
    [Tooltip("0 tongue in, 1 tip out, 2 forked.")]
    public Sprite[] headSprites;
    [Tooltip("0 still, 1 rattle shaken.")]
    public Sprite[] tailSprites;
    [Header("Ground art (from Tools/art/draw_diamondback_ground.py). Empty = placeholders.")]
    public Sprite groundSprite;
    [Tooltip("Darker litter under each grass cell, so you can see where the cover is.")]
    public Sprite grassFloorSprite;
    public Sprite[] grassSprites;
    public Sprite burrowSprite;

    [Header("Ground and wiregrass (from Tools/art/export_db_art.py). Empty = the art above.")]
    [Tooltip("Sand tile. Each round it's laid from a random spot, maybe mirrored.")]
    public Sprite sandSprite;
    [Tooltip("Sky and pines above the board (Tools/art/draw_db_sky.py). Drawn behind the grass; the rough top edge is cut out of it. Texture must be Read/Write.")]
    public Sprite skySprite;
    [Tooltip("Needle bundles and cones (the small ones are cones), scattered in drifts each round.")]
    public Sprite[] decorSprites;
    public Vector2Int needleDrifts = new Vector2Int(6, 9);
    public Vector2Int looseNeedles = new Vector2Int(18, 28);
    [Range(0, 1)] public float coneShare = 0.12f;
    [Tooltip("Wiregrass tufts, 3 wind frames each in a row: tuft 0 frames 0-2, then tuft 1 frames 0-2, ...")]
    public Sprite[] wiregrassFrames;
    [Tooltip("Share of grass cells that get a tuft (the tufts are about 2 cells wide).")]
    [Range(0, 1)] public float tuftShare = 0.5f;
    [Tooltip("Seconds between gusts of wind, picked at random in this range.")]
    public Vector2 gustEvery = new Vector2(5, 10);
    [Tooltip("How fast a gust rolls across the grass, in cells per second.")]
    public float gustSpeed = 11f;
    [Tooltip("The top edge of the board is rough by up to this many pixels.")]
    public int edgeRise = 2;

    [Header("Animals appearing")]
    [Tooltip("Little sand puff when an animal pops in (3 frames).")]
    public Sprite[] puffSprites;
    [Tooltip("Cells per second for the squirrel running in and the quail flying in.")]
    public float arriveSpeed = 14f;

    [Header("Animal art (from Tools/art/draw_diamondback_animals.py)")]
    [Tooltip("Quail flushing: wings up, wings down.")]
    public Sprite[] quailFlySprites;
    [Tooltip("Hawk shadow while it circles (2 wingbeat frames). Tinted dark by the code.")]
    public Sprite[] hawkShadowSprites;
    [Tooltip("The hawk itself, for the carry-away (2 wingbeat frames).")]
    public Sprite[] hawkSprites;

    [Header("Baby snake art (used until the snake is Adult Length long)")]
    public int adultLength = 10;
    public Sprite youngStraightSprite;
    public Sprite youngCornerSprite;
    public Sprite[] youngHeadSprites;
    public Sprite[] youngTailSprites;

    [Header("Half in a burrow: the body piece on the burrow's cell, folding down into the hole")]
    [Tooltip("db_hole_adult_right, _up, _left, _down (the side of the burrow the body is on).")]
    public Sprite lifeSprite;                // HUD life icon, a life you still have; empty = plain bars
    public Sprite lifeEmptySprite;           // HUD life icon, a life you've lost (grey)
    public float lifeBlinkTime = 1.2f;
    [Tooltip("Step time multiplier while the key for the current direction is held (0.5 = twice as fast).")]
    public float holdStepFactor = 0.5f;       // a lost life blinks this long before it goes grey
    public Sprite[] holeAdultSprites;
    [Tooltip("db_hole_young_right, _up, _left, _down.")]
    public Sprite[] holeYoungSprites;
    [Tooltip("Seconds between tongue flicks, picked at random in this range.")]
    public Vector2 tongueEvery = new Vector2(1.5f, 4f);

    [Header("Sounds (from Tools/audio/make_diamondback_sfx.py)")]
    public AudioClip rattleSound;     // loops while a hawk circles
    public AudioClip hawkSound;       // used only if Hawk Cries is empty
    [Tooltip("Real red-tailed hawk cries. One is picked at random each time.")]
    public AudioClip[] hawkCries;
    public AudioClip diveSound;
    public AudioClip strikeSound;
    public AudioClip wingsSound;
    public AudioClip gulpSound;
    public AudioClip bonusSound;
    public AudioClip blipSound;       // small coin blip for an ordinary meal (rat, rabbit, frog)
    public AudioClip frogSound;       // squeaky chirp when you eat a frog (with the blip)
    public AudioClip flushSound;
    public AudioClip callSound;       // bobwhite whistle when a quail shows up
    public AudioClip scamperSound;
    public AudioClip popSound;        // an animal popping into view
    public AudioClip squirrelSound;   // synthesized chatter, used only if Squirrel Calls is empty
    [Tooltip("Real fox squirrel chirps. One is picked at random when a squirrel arrives.")]
    public AudioClip[] squirrelCalls;
    public AudioClip burrowSound;
    public AudioClip gameOverSound;
    [Tooltip("Jingle when the hawk takes a life (the music dips under it).")]
    public AudioClip lifeLostSound;
    [Tooltip("Harsh hit when the hawk gets you (plays with a loud hawk scream).")]
    public AudioClip caughtSound;

    [Header("Music (music_diamondback.wav, played by MusicManager)")]
    [Tooltip("Music volume while a hawk circles (1 = normal).")]
    [Range(0f, 1f)] public float musicHawkDip = 0.6f;
    [Tooltip("Music volume under the caught buzzer and the life-lost jingle (1 = normal).")]
    [Range(0f, 1f)] public float musicStingDip = 0.6f;
    [Tooltip("Music speed once the snake is at top speed (1 = normal). It speeds up a little with every meal.")]
    public float musicTopSpeed = 1.06f;
    [Range(0, 1)] public float effectsVolume = 0.8f;
    [Range(0, 1)] public float rattleVolume = 0.5f;

    [Header("Text")]
    public TMP_FontAsset font;

    enum State { Ready, Playing, Carried, Dead }
    State state;

    // One animal on the board.
    class Prey
    {
        public PreyKind kind;
        public Vector2Int cell;
        public SpriteRenderer sr;
        public float timeLeft;     // squirrel only: seconds until it runs off
        public float animTimer;    // time until it switches animation frame
        public Sprite[] frames;    // the variant this one got
        public bool arriving;      // still running or flying in: can't be caught yet
        public bool hopping;       // rabbit mid-hop
        public float hopTimer;
        public SpriteRenderer shadow;
    }

    readonly List<Vector2Int> body = new List<Vector2Int>();      // body[0] is the head
    readonly List<SpriteRenderer> segs = new List<SpriteRenderer>();
    SpriteRenderer holePiece;     // the body folding into the hole, while half in
    readonly Queue<Vector2Int> turns = new Queue<Vector2Int>();    // up to 2 key presses waiting for the next step
    Vector2Int dir;
    int growPending;
    int score;
    float stepTime;
    float stepTimer;
    float deadTime;

    Prey meal;       // always one: cotton rat or rabbit
    Prey bonus;      // sometimes one: fox squirrel or quail
    float bonusTimer;

    Sprite headSprite, segSprite;
    Sprite[] tuftSprites;
    readonly HashSet<Vector2Int> grass = new HashSet<Vector2Int>();
    readonly List<GameObject> tufts = new List<GameObject>();
    Texture2D grassFloorTex;
    readonly List<GameObject> groundBits = new List<GameObject>();
    // Wiregrass that sways: which tuft art it uses and its column, for the gust.
    class WindTuft { public SpriteRenderer sr; public int art; public int col; }
    readonly List<WindTuft> windTufts = new List<WindTuft>();
    float gustTimer, gustFront;
    bool gusting;
    int gustFrom;      // 1 = rolls left to right, -1 = right to left
    readonly Dictionary<int, Sprite> shadowSprites = new Dictionary<int, Sprite>();
    Vector2Int burrowA, burrowB;
    SpriteRenderer burrowARenderer, burrowBRenderer;
    SpriteRenderer hawkShadow;
    Coroutine hawkRoutine;
    float hawkTimer;
    int lives;
    readonly List<GameObject> rattleIcons = new List<GameObject>();

    // Underground the body is stored as "inside" cells far off the board (y = -1000).
    // They are never drawn and never hit anything, so normal snake movement
    // makes the body slide into the hole and later slide back out of it.
    Vector2Int burrowCell, enterDir, exitDir;
    int insideCounter, restLeft;
    Vector2Int NewInsideCell() => new Vector2Int(-1000 - insideCounter++, -1000);
    static bool IsInside(Vector2Int c) => c.y == -1000;

    // Meal bulges: body index of each lump. It slides one segment back every 2 steps.
    readonly List<int> bulges = new List<int>();
    int bulgeTick;

    // Tongue flick: a short run of head frames now and then.
    static readonly int[] TongueSeq = { 1, 2, 1, 2, 0 };
    int tongueStep = -1;
    float tongueTimer;

    TextMeshProUGUI scoreText, bestText, messageText, eventText;
    Image messageBorder, messagePanel;

    // HUD tally: how many of each animal you've caught this round.
    class Tally { public PreyKind kind; public int count; public TextMeshProUGUI text; }
    readonly List<Tally> tally = new List<Tally>();
    [Tooltip("Show the animal tally (icons and counts) at the top. Off: the board's rough top edge shows.")]
    public bool showTally = false;
    RectTransform hudRect;
    float tallyHalfWidth;      // half the tally panel's width, in world units (it's centered on screen)
    float eventTimer;

    const string HighScoreKey = "HighScore_Diamondback";

    AudioSource[] fx;       // a few sources so sounds can overlap
    int nextFx;
    AudioSource rattleSource;

    void BuildAudio()
    {
        fx = new AudioSource[5];
        for (int i = 0; i < fx.Length; i++) { fx[i] = gameObject.AddComponent<AudioSource>(); fx[i].playOnAwake = false; }
        rattleSource = gameObject.AddComponent<AudioSource>();
        rattleSource.playOnAwake = false;
        rattleSource.loop = true;
        rattleSource.clip = rattleSound;
    }

    void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null || fx == null) return;
        AudioSource s = fx[nextFx];
        nextFx = (nextFx + 1) % fx.Length;
        s.pitch = pitch;
        s.PlayOneShot(clip, volume * effectsVolume * AudioPrefs.Sfx);
    }

    void Rattle(bool on)
    {
        if (rattleSource == null || rattleSound == null) return;
        if (on && !rattleSource.isPlaying) { rattleSource.volume = rattleVolume * effectsVolume * AudioPrefs.Sfx; rattleSource.Play(); }
        else if (!on && rattleSource.isPlaying) rattleSource.Stop();
    }

    FieldNoteCard card;                 // shared ready / pause card (optional)

    void Start()
    {
        card = FindFirstObjectByType<FieldNoteCard>();
        Camera.main.backgroundColor = outsideColor;
        BuildAudio();
        headSprite = MakeSquare(0);
        segSprite = MakeSquare(1);
        BuildBoard();
        BuildHud();

        tuftSprites = grassSprites != null && grassSprites.Length > 0 ? grassSprites : new Sprite[] { MakeTuft(), MakeTuft(), MakeTuft() };
        Sprite burrow = burrowSprite != null ? burrowSprite : MakeBurrow();
        burrowARenderer = NewRenderer("BurrowA", burrow, Color.white, 1);   // over the sand and needles
        burrowBRenderer = NewRenderer("BurrowB", burrow, Color.white, 1);
        holePiece = NewRenderer("HolePiece", null, Color.white, 2);         // with the body, over the burrow
        holePiece.gameObject.SetActive(false);
        hawkShadow = NewRenderer("HawkShadow", MakeShadow(), new Color(0, 0, 0, 0.4f), 600);   // over everything
        hawkShadow.gameObject.SetActive(false);
        ResetGame();
    }

    // ---------- setup ----------

    // A white square one cell big. inset = transparent pixels around the edge,
    // so body segments look like separate blocks.
    Sprite MakeSquare(int inset)
    {
        Texture2D tex = new Texture2D(cellPx, cellPx);
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < cellPx; y++)
            for (int x = 0; x < cellPx; x++)
            {
                bool edge = x < inset || y < inset || x >= cellPx - inset || y >= cellPx - inset;
                tex.SetPixel(x, y, edge ? Color.clear : Color.white);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, cellPx, cellPx), new Vector2(0.5f, 0.5f), pixelsPerUnit);
    }

    void BuildBoard()
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        Sprite pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);

        Vector3 center = new Vector3(boardOffsetPx.x, boardOffsetPx.y, 0) / pixelsPerUnit;
        if (groundSprite != null)
        {
            NewRenderer("Ground", groundSprite, Color.white, 0).transform.position = center;
        }
        else
        {
            SpriteRenderer board = NewRenderer("Board", pixel, boardColor, -3);
            board.transform.position = center;
            board.transform.localScale = new Vector3(cols * cellPx, rows * cellPx, 1) / pixelsPerUnit;
        }

        // Dark frame around the board, drawn over the ground layers (grass patches spill
        // a little past their cells) but under the grass tufts.
        int w = 320, h = 180;
        Texture2D frame = new Texture2D(w, h);
        frame.filterMode = FilterMode.Point;
        int x0 = w / 2 - cols * cellPx / 2 + boardOffsetPx.x, y0 = h / 2 - rows * cellPx / 2 + boardOffsetPx.y;
        Color[] px = new Color[w * h];
        // the top edge is a little rough: it rises 0 to edgeRise pixels, changing every few pixels
        int[] rise = new int[w];
        int r = 1, run = 0;
        for (int x = 0; x < w; x++)
        {
            if (--run <= 0) { r = Mathf.Clamp(r + (Random.value < 0.5f ? -1 : 1), 0, edgeRise); run = Random.Range(3, 10); }
            rise[x] = sandSprite != null ? r : 0;
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                bool inside = x >= x0 && x < x0 + cols * cellPx && y >= y0 && y < y0 + rows * cellPx + rise[x];
                px[y * w + x] = inside ? Color.clear : outsideColor;
            }
        frame.SetPixels(px);
        frame.Apply();
        NewRenderer("Frame", Sprite.Create(frame, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), pixelsPerUnit), Color.white, 4);

        // Sky and pines, bottom edge on the board's top edge, with this round's rough edge cut
        // out of its bottom so the sand shows there. Over the dark frame, under the grass tufts
        // (the top row pokes up into the trees) and everything else.
        if (skySprite != null)
        {
            Rect sr = skySprite.rect;
            int sw = (int)sr.width, sh = (int)sr.height, left = (w - sw) / 2;
            Color[] sp = skySprite.texture.GetPixels((int)sr.x, (int)sr.y, sw, sh);
            for (int x = 0; x < sw; x++)
                for (int y = 0; y < rise[Mathf.Clamp(x + left, 0, w - 1)] && y < sh; y++)
                    sp[y * sw + x] = Color.clear;
            Texture2D skyTex = new Texture2D(sw, sh) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            skyTex.SetPixels(sp);
            skyTex.Apply();
            SpriteRenderer sky = NewRenderer("Sky", Sprite.Create(skyTex, new Rect(0, 0, sw, sh), new Vector2(0.5f, 0f), pixelsPerUnit), Color.white, 5);
            sky.transform.position = new Vector3(0, (y0 + rows * cellPx - h / 2f) / pixelsPerUnit, 0);
        }
    }

    // One wiregrass tuft: thin blades with gaps between them so the snake shows through.
    // Taller than a cell so it pokes up into the cell above. Pivot at the bottom edge.
    Sprite MakeTuft()
    {
        int h = cellPx + grassOverhangPx;
        Texture2D tex = new Texture2D(cellPx, h);
        tex.filterMode = FilterMode.Point;
        tex.SetPixels(new Color[cellPx * h]);                       // start fully clear
        for (int x = 0; x < cellPx; x++)
        {
            if (Random.value < 0.45f) continue;                     // gap: the snake shows here
            int bladeH = Random.Range(cellPx / 2, h + 1);
            for (int y = 0; y < bladeH; y++)
                tex.SetPixel(x, y, y >= bladeH - 2 ? grassTipColor : grassColor);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, cellPx, h), new Vector2(0.5f, 0f), pixelsPerUnit);
    }

    // Placeholder burrow: a sand apron with a dark half-round hole at the top.
    Sprite MakeBurrow()
    {
        Texture2D tex = new Texture2D(cellPx, cellPx);
        tex.filterMode = FilterMode.Point;
        float c = (cellPx - 1) / 2f;
        for (int y = 0; y < cellPx; y++)
            for (int x = 0; x < cellPx; x++)
            {
                float dx = (x - c) / (cellPx * 0.5f), dy = (y - c) / (cellPx * 0.5f);
                Color col = dx * dx + dy * dy <= 1.05f ? sandColor : Color.clear;   // round apron
                float hx = (x - c) / (cellPx * 0.36f), hy = (y - cellPx * 0.4f) / (cellPx * 0.4f);
                if (y >= cellPx * 0.4f && hx * hx + hy * hy <= 1f) col = holeColor;  // half-round hole
                tex.SetPixel(x, y, col);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, cellPx, cellPx), new Vector2(0.5f, 0.5f), pixelsPerUnit);
    }

    // One burrow in the left half, one in the right half, away from the walls
    // and off the snake's starting row so the first move never drops into one.
    void PlaceBurrows()
    {
        int g = burrowEdgeGap;
        burrowA = RandomBurrowCell(g, cols / 2 - 2);
        burrowB = RandomBurrowCell(cols / 2 + 1, cols - 1 - g);
        burrowARenderer.transform.position = CellToWorld(burrowA);
        burrowBRenderer.transform.position = CellToWorld(burrowB);
    }

    Vector2Int RandomBurrowCell(int minX, int maxX)
    {
        int y;
        Vector2Int c;
        do
        {
            do { y = Random.Range(burrowEdgeGap, rows - burrowEdgeGap); } while (y == rows / 2);
            c = new Vector2Int(Random.Range(minX, maxX + 1), y);
        } while (body.Contains(c));     // not under the starting snake
        return c;
    }

    bool IsBurrow(Vector2Int c) => c == burrowA || c == burrowB;

    // World position of a pixel on the board, counted from its bottom-left corner.
    Vector3 BoardPx(float x, float y) =>
        CellToWorld(Vector2Int.zero) + new Vector3(x - cellPx / 2f, y - cellPx / 2f, 0) / pixelsPerUnit;

    // A new ground every round: the sand tile laid from a random spot (maybe mirrored),
    // with needles piled in drifts and a few loose ones between. The frame hides what spills over.
    void BuildGround()
    {
        foreach (GameObject g in groundBits) Destroy(g);
        groundBits.Clear();
        if (sandSprite == null) return;
        int bw = cols * cellPx, bh = rows * cellPx;
        int tw = (int)sandSprite.rect.width, th = (int)sandSprite.rect.height;
        bool fx = Random.value < 0.5f, fy = Random.value < 0.5f;
        int ox = Random.Range(0, tw), oy = Random.Range(0, th);
        for (int y = -oy; y < bh + edgeRise; y += th)
            for (int x = -ox; x < bw; x += tw)
                groundBits.Add(PlaceFlat("Sand", sandSprite, x, y, fx, fy, -2));

        if (decorSprites == null || decorSprites.Length == 0) return;
        List<Sprite> cones = new List<Sprite>(), needles = new List<Sprite>();
        foreach (Sprite d in decorSprites) (d.rect.width <= 8 && d.rect.height <= 8 ? cones : needles).Add(d);
        if (needles.Count == 0) needles = cones;
        if (cones.Count == 0) cones = needles;
        int drifts = Random.Range(needleDrifts.x, needleDrifts.y + 1);
        for (int k = 0; k < drifts; k++)
        {
            Vector2 c = new Vector2(Random.Range(0f, bw), Random.Range(0f, bh));
            float rad = Random.Range(10f, 30f);
            int n = Random.Range(10, 23);
            for (int i = 0; i < n; i++)
            {
                Vector2 at = c + new Vector2(Gauss() * rad / 2, Gauss() * rad / 3);
                PlaceDecor(Random.value < coneShare ? cones : needles, at);
            }
        }
        int loose = Random.Range(looseNeedles.x, looseNeedles.y + 1);
        for (int i = 0; i < loose; i++) PlaceDecor(needles, new Vector2(Random.Range(0f, bw), Random.Range(0f, bh)));
    }

    void PlaceDecor(List<Sprite> from, Vector2 center)
    {
        Sprite d = from[Random.Range(0, from.Count)];
        int x = Mathf.RoundToInt(center.x - d.rect.width / 2), y = Mathf.RoundToInt(center.y - d.rect.height / 2);
        groundBits.Add(PlaceFlat("Needles", d, x, y, Random.value < 0.5f, Random.value < 0.5f, -1));
    }

    // A sprite with its pivot at the bottom-left corner, put down with its corner on board pixel (x, y).
    // Flipping mirrors around the pivot, so a flipped sprite is shifted back by its size.
    GameObject PlaceFlat(string name, Sprite s, int x, int y, bool fx, bool fy, int order)
    {
        SpriteRenderer sr = NewRenderer(name, s, Color.white, order);
        sr.flipX = fx;
        sr.flipY = fy;
        sr.transform.position = BoardPx(x + (fx ? s.rect.width : 0), y + (fy ? s.rect.height : 0));
        return sr.gameObject;
    }

    static float Gauss()
    {
        float u = 1f - Random.value, v = Random.value;
        return Mathf.Sqrt(-2f * Mathf.Log(u)) * Mathf.Cos(2f * Mathf.PI * v);
    }

    // A few clumps of grass, each grown cell by cell from a random start.
    void BuildGrass()
    {
        foreach (GameObject g in tufts) Destroy(g);
        tufts.Clear();
        windTufts.Clear();
        grass.Clear();
        Vector2Int[] steps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        for (int p = 0; p < grassPatches; p++)
        {
            Vector2Int c = new Vector2Int(Random.Range(0, cols), Random.Range(0, rows));
            int size = Random.Range(patchMinCells, patchMaxCells + 1);
            for (int i = 0; i < size * 3 && size > 0; i++)
            {
                if (!IsBurrow(c) && grass.Add(c)) size--;
                c += steps[Random.Range(0, 4)];
                c.x = Mathf.Clamp(c.x, 0, cols - 1);
                c.y = Mathf.Clamp(c.y, 0, rows - 1);
            }
        }
        bool wiregrass = wiregrassFrames != null && wiregrassFrames.Length >= 3;
        foreach (Vector2Int c in grass)
        {
            if (wiregrass)
            {
                // A tuft about 2 cells wide on most of the grass cells, swaying in the wind.
                if (Random.value > tuftShare) continue;
                int kinds = wiregrassFrames.Length / 3;
                int art = Random.Range(0, kinds);
                SpriteRenderer t = NewRenderer("Wiregrass", wiregrassFrames[art * 3], Color.white, 10 + rows - c.y);
                t.transform.position = CellToWorld(c) + new Vector3(Random.Range(-1, 2), -cellPx / 2f, 0) / pixelsPerUnit;
                t.flipX = Random.value < 0.5f;
                // under the tally the grass must stay below the board's top edge: try the other tufts for a short one
                for (int k = 1; k <= kinds && ReachesTally(t.bounds); k++)
                {
                    art = (art + 1) % kinds;
                    t.sprite = wiregrassFrames[art * 3];
                }
                if (ReachesTally(t.bounds) || t.bounds.Intersects(burrowARenderer.bounds) || t.bounds.Intersects(burrowBRenderer.bounds))
                {
                    Destroy(t.gameObject);      // never hide a burrow or the tally
                    continue;
                }
                tufts.Add(t.gameObject);
                windTufts.Add(new WindTuft { sr = t, art = art, col = c.x });
                continue;
            }
            // Lower rows draw in front, so a tuft's overhang sits behind the tuft below it.
            SpriteRenderer sr = NewRenderer("Tuft", tuftSprites[Random.Range(0, tuftSprites.Length)], Color.white, 10 + rows - c.y);
            sr.transform.position = CellToWorld(c) - new Vector3(0, cellPx / 2f, 0) / pixelsPerUnit;
            sr.flipX = Random.value < 0.5f;
            tufts.Add(sr.gameObject);
            if (grassFloorSprite != null)
            {
                SpriteRenderer floor = NewRenderer("GrassFloor", grassFloorSprite, Color.white, 1);
                floor.transform.position = CellToWorld(c);
                tufts.Add(floor.gameObject);
            }
        }
        if (wiregrass) BuildGrassFloor();
    }

    static readonly Color32[] ShortGreens = { new Color32(92, 112, 46, 255), new Color32(78, 96, 40, 255), new Color32(120, 138, 62, 255), new Color32(150, 160, 84, 255) };
    static readonly Color32[] ShortDry = { new Color32(176, 158, 98, 255), new Color32(150, 128, 76, 255) };
    static readonly Color32[] ShortLitter = { new Color32(70, 64, 40, 255), new Color32(84, 78, 50, 255) };
    static readonly Color32[] ShortFlowers = { new Color32(236, 224, 120, 255), new Color32(240, 236, 220, 255), new Color32(190, 140, 200, 255) };

    // Short grass over the green patch: little blades (some leaning), small fans of blades,
    // straw-colored dead blades, bits of litter and the odd tiny wildflower. Only inside the patch.
    void AddShortGrass(Color32[] px, int w, int h)
    {
        bool[] lit = new bool[px.Length];
        for (int i = 0; i < px.Length; i++) lit[i] = px[i].a > 0;
        float d = shortGrassDensity;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!lit[y * w + x]) continue;
                float r = Random.value / d;
                if (r < 0.035f) Blade(px, lit, w, h, x, y, ShortGreens[Random.Range(0, 4)], 2, 4);
                else if (r < 0.042f)                    // a little fan of 3 to 5 blades
                {
                    Color32 c = ShortGreens[Random.Range(0, 3)];
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int n = Random.Range(2, 5) - Mathf.Abs(dx);
                        for (int k = 0; k < n; k++) Dot(px, lit, w, h, x + (k > 0 ? dx : 0), y + k, c);
                    }
                    Dot(px, lit, w, h, x, y + 4, ShortGreens[3]);
                }
                else if (r < 0.050f) Blade(px, lit, w, h, x, y, ShortDry[Random.Range(0, 2)], 2, 3);
                else if (r < 0.056f)
                {
                    Dot(px, lit, w, h, x, y, ShortLitter[Random.Range(0, 2)]);
                    Dot(px, lit, w, h, x + 1, y, ShortLitter[Random.Range(0, 2)]);
                }
                else if (r < 0.0575f)                   // a tiny flower on a stem
                {
                    Dot(px, lit, w, h, x, y, ShortGreens[1]);
                    Dot(px, lit, w, h, x, y + 1, ShortFlowers[Random.Range(0, 3)]);
                }
            }
    }

    // One blade, min to max pixels tall, the tip sometimes leaning left or right.
    static void Blade(Color32[] px, bool[] lit, int w, int h, int x, int y, Color32 c, int min, int max)
    {
        int lean = Random.Range(0, 4) < 2 ? 0 : Random.value < 0.5f ? -1 : 1;
        int n = Random.Range(min, max + 1);
        for (int k = 0; k < n; k++) Dot(px, lit, w, h, x + (k > 0 && k == n - 1 ? lean : 0), y + k, c);
    }

    static void Dot(Color32[] px, bool[] lit, int w, int h, int x, int y, Color32 c)
    {
        if (x < 0 || y < 0 || x >= w || y >= h || !lit[y * w + x]) return;
        px[y * w + x] = c;
    }

    // A soft green patch on the ground under all the grass cells (tuft or not), so you can see
    // where the grass is. Edges are wavy and speckled, not square.
    void BuildGrassFloor()
    {
        if (grassFloorTex != null) Destroy(grassFloorTex);
        int w = cols * cellPx, h = rows * cellPx;
        grassFloorTex = new Texture2D(w, h) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        Color32[] px = new Color32[w * h];
        float seed = Random.Range(0f, 1000f);
        Color32 light = grassPatchColor, dark = grassPatchColor * 0.8f;
        light.a = dark.a = (byte)(grassPatchColor.a * 255);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // look up the grass a few pixels off, so cell edges come out wavy and ragged
                int jx = x + Mathf.RoundToInt((Mathf.PerlinNoise(seed + x * 0.2f, y * 0.2f) - 0.5f) * 6f) + Random.Range(-1, 2);
                int jy = y + Mathf.RoundToInt((Mathf.PerlinNoise(x * 0.2f, seed + y * 0.2f) - 0.5f) * 6f) + Random.Range(-1, 2);
                Vector2Int c = new Vector2Int(Mathf.Clamp(jx, 0, w - 1) / cellPx, Mathf.Clamp(jy, 0, h - 1) / cellPx);
                if (!grass.Contains(c)) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                Color32 col = Mathf.PerlinNoise(seed + x * 0.35f, seed + y * 0.35f) > 0.55f ? dark : light;
                // bigger lighter and darker areas across the patch
                float big = Mathf.PerlinNoise(seed + 50 + x / 12f, seed + 50 + y / 12f);
                float k = big < 0.4f ? 0.78f : big > 0.6f ? 1.12f : 1f;
                px[y * w + x] = new Color32((byte)Mathf.Min(255, col.r * k), (byte)Mathf.Min(255, col.g * k), (byte)Mathf.Min(255, col.b * k), col.a);
            }
        AddShortGrass(px, w, h);
        grassFloorTex.SetPixels32(px);
        grassFloorTex.Apply();
        SpriteRenderer sr = NewRenderer("GrassPatch", Sprite.Create(grassFloorTex, new Rect(0, 0, w, h), Vector2.zero, pixelsPerUnit), Color.white, 0);
        sr.transform.position = CellToWorld(Vector2Int.zero) - new Vector3(cellPx, cellPx, 0) / 2f / pixelsPerUnit;
        tufts.Add(sr.gameObject);       // cleared with the tufts each round
    }

    bool InGrass(Vector2Int c) => grass.Contains(c);

    // Would this tuft poke up past the board's top edge right under the tally?
    bool ReachesTally(Bounds b)
    {
        if (tally.Count == 0) return false;
        float top = CellToWorld(new Vector2Int(0, rows - 1)).y + cellPx / 2f / pixelsPerUnit;
        return b.max.y > top + 0.5f / pixelsPerUnit && b.max.x > -tallyHalfWidth && b.min.x < tallyHalfWidth;
    }

    // Now and then a gust rolls across the board: each tuft leans as it passes, then settles.
    void UpdateWind()
    {
        if (windTufts.Count == 0) return;
        if (!gusting)
        {
            gustTimer -= Time.deltaTime;
            if (gustTimer > 0) return;
            gusting = true;
            gustFront = -4;
            gustFrom = Random.value < 0.5f ? 1 : -1;
        }
        gustFront += gustSpeed * Time.deltaTime;
        foreach (WindTuft w in windTufts)
        {
            float d = gustFront - (gustFrom > 0 ? w.col : cols - 1 - w.col);   // cells since the gust got here
            int f = d >= 0 && d < 3 ? 2 : d >= -1 && d < 6 ? 1 : 0;
            w.sr.sprite = wiregrassFrames[w.art * 3 + f];
        }
        if (gustFront > cols + 8)
        {
            gusting = false;
            gustTimer = Random.Range(gustEvery.x, gustEvery.y);
        }
    }

    SpriteRenderer NewRenderer(string name, Sprite sprite, Color color, int order)
    {
        SpriteRenderer sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform, false);
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    // Overlay canvas like the other games: 1920 x 1080 reference, so 6 canvas units = 1 art pixel.
    void BuildHud()
    {
        GameObject cv = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
        hudRect = (RectTransform)cv.transform;
        cv.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = cv.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;

        scoreText = MakeText(cv.transform, new Vector2(0, 1), new Vector2(60, -30), 48, TextAlignmentOptions.TopLeft);
        bestText = MakeText(cv.transform, new Vector2(1, 1), new Vector2(-60, -30), 48, TextAlignmentOptions.TopRight);
        eventText = MakeText(cv.transform, new Vector2(0.5f, 1), new Vector2(0, -56), 32, TextAlignmentOptions.Top);
        foreach (TextMeshProUGUI t in new[] { scoreText, bestText, eventText })
        {
            t.outlineWidth = 0.25f;              // dark edge so it reads over the sky
            t.outlineColor = outsideColor;
        }

        // Lives: placeholder rattle segments in a row under the score, biggest first like a real rattle.
        for (int i = 0; i < startLives; i++)
        {
            GameObject seg = new GameObject("Rattle", typeof(RectTransform), typeof(Image));
            seg.transform.SetParent(cv.transform, false);
            RectTransform rt = (RectTransform)seg.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            if (lifeSprite != null)
            {
                const float k = 3f;              // canvas units per icon pixel
                Vector2 size = lifeSprite.rect.size * k;
                rt.anchoredPosition = new Vector2(56 + i * (size.x + 12), -88);   // under the score, above the board's edge
                rt.sizeDelta = size;
                seg.GetComponent<Image>().sprite = lifeSprite;
            }
            else
            {
                rt.anchoredPosition = new Vector2(60 + i * 42, -120);
                rt.sizeDelta = new Vector2(36, 30 - i * 2);
                seg.GetComponent<Image>().color = headColor;
            }
            seg.GetComponent<Image>().raycastTarget = false;
            rattleIcons.Add(seg);
        }
        if (showTally) BuildTally(cv.transform);
        // dark card behind the big center message (game over), same look as the field note card
        messageBorder = new GameObject("MessageBorder", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        messageBorder.transform.SetParent(cv.transform, false);
        messageBorder.color = new Color32(196, 164, 112, 255);
        messageBorder.raycastTarget = false;
        messagePanel = new GameObject("MessagePanel", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        messagePanel.transform.SetParent(messageBorder.transform, false);
        messagePanel.color = new Color32(30, 22, 16, 245);
        messagePanel.raycastTarget = false;
        messageText = MakeText(cv.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -60), 48, TextAlignmentOptions.Center);
        messageText.lineSpacing = 40;
    }

    // A row across the top: each animal's picture (half size) and how many you've caught.
    void BuildTally(Transform cv)
    {
        const float scale = 3f;               // canvas units per art pixel (the game itself is 6)
        const float bottom = -142f;           // just above the board
        PreyKind[] kinds = { cottonRat, gopherFrog, rabbit, foxSquirrel, quail };
        float[] widths = new float[kinds.Length];
        float total = 0;
        for (int i = 0; i < kinds.Length; i++)
        {
            Sprite s = TallySprite(kinds[i]);
            widths[i] = (s != null ? s.rect.width * scale : 30) + 8 + (ShortName(kinds[i]).Length + 3) * 24;
            total += widths[i] + (i > 0 ? 28 : 0);
        }
        float x = -total / 2;
        // a dark panel behind the row: the tall grass in the top row pokes up behind it
        GameObject panel = new GameObject("TallyPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(cv, false);
        RectTransform pr = (RectTransform)panel.transform;
        pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 1);
        pr.pivot = new Vector2(0.5f, 0);
        pr.anchoredPosition = new Vector2(0, bottom - 12);
        pr.sizeDelta = new Vector2(total + 48, 72);
        tallyHalfWidth = (total + 48) / 2f / 6f / pixelsPerUnit;     // 6 canvas units per art pixel
        Image pi = panel.GetComponent<Image>();
        pi.color = new Color(outsideColor.r, outsideColor.g, outsideColor.b, 0.85f);
        pi.raycastTarget = false;
        for (int i = 0; i < kinds.Length; i++)
        {
            Sprite s = TallySprite(kinds[i]);
            float iconW = s != null ? s.rect.width * scale : 30;
            GameObject icon = new GameObject("TallyIcon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(cv, false);
            RectTransform rt = (RectTransform)icon.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1);
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, bottom);
            rt.sizeDelta = s != null ? new Vector2(s.rect.width, s.rect.height) * scale : new Vector2(30, 30);
            Image img = icon.GetComponent<Image>();
            img.raycastTarget = false;
            if (s != null) img.sprite = s; else img.color = kinds[i].color;

            TextMeshProUGUI t = MakeText(cv, new Vector2(0.5f, 1), Vector2.zero, 24, TextAlignmentOptions.BottomLeft);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform tr = (RectTransform)t.transform;
            tr.pivot = Vector2.zero;
            tr.sizeDelta = new Vector2(400, 40);
            tr.anchoredPosition = new Vector2(x + iconW + 8, bottom);
            t.text = ShortName(kinds[i]) + " x0";
            tally.Add(new Tally { kind = kinds[i], text = t });
            x += widths[i] + 28;
        }
    }

    // "COTTON RAT" -> "RAT", "FOX SQUIRREL" -> "SQUIRREL"
    static string ShortName(PreyKind k)
    {
        string[] words = k.name.Split(' ');
        return words[words.Length - 1];
    }

    Sprite TallySprite(PreyKind k) =>
        k.variants != null && k.variants.Length > 0 && k.variants[0].frames != null && k.variants[0].frames.Length > 0
            ? k.variants[0].frames[0] : null;

    // "+10" that pops up where you caught it and drifts up, like Dove Hunt (uses DoveHuntPopup).
    void FloatingPoints(string text, Vector3 worldPos)
    {
        if (hudRect == null || Camera.main == null) return;
        TextMeshProUGUI t = MakeText(hudRect, new Vector2(0.5f, 0.5f), Vector2.zero, 32, TextAlignmentOptions.Center);
        t.text = text;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.outlineWidth = 0.25f;                                   // dark edge so it reads on sand and grass
        t.outlineColor = outsideColor;
        t.rectTransform.sizeDelta = new Vector2(300, 60);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(hudRect, Camera.main.WorldToScreenPoint(worldPos), null, out Vector2 local);
        t.gameObject.AddComponent<DoveHuntPopup>().Begin(local + new Vector2(0, 40));
    }

    void UpdateTally()
    {
        foreach (Tally t in tally) t.text.text = ShortName(t.kind) + " x" + t.count;
    }

    TextMeshProUGUI MakeText(Transform parent, Vector2 anchor, Vector2 pos, float size, TextAlignmentOptions align)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(1600, 600);
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.color = headColor;
        t.raycastTarget = false;
        return t;
    }

    // ---------- game flow ----------

    void ResetGame()
    {
        body.Clear();
        turns.Clear();
        Vector2Int start = new Vector2Int(cols / 4, rows / 2);
        // start with a bend in the body so it reads as a snake right away
        for (int i = 0; i < startLength; i++)
            body.Add(start + (i < 2 ? new Vector2Int(-i, 0) : new Vector2Int(1 - i, -1)));
        dir = Vector2Int.right;
        growPending = 0;
        insideCounter = 0;
        bulges.Clear();
        BuildGround();
        PlaceBurrows();
        BuildGrass();
        gusting = false;
        gustTimer = Random.Range(1f, gustEvery.y);
        score = 0;
        foreach (Tally t in tally) t.count = 0;
        UpdateTally();
        lives = startLives;
        UpdateLives();
        stepTime = startStepTime;
        stepTimer = 0;
        UpdateMusicSpeed();

        RemovePrey(ref meal);
        RemovePrey(ref bonus);
        SpawnMeal();
        bonusTimer = Random.Range(bonusEvery.x, bonusEvery.y);
        StopHawk();
        hawkTimer = hawkFirst;

        Draw();
        UpdateScore();
        ShowEvent("");
        if (card != null)
        {
            messageText.text = "";
            card.ShowReady();               // how to play + a field note; Space starts
        }
        else messageText.text = "DIAMONDBACK\n\nARROW KEYS OR WASD TO START";
        state = State.Ready;
    }

    bool paused;

    // Esc or P (see GameKeys) freezes everything: time, sounds and coroutines.
    void SetPaused(bool on)
    {
        paused = on;
        Time.timeScale = on ? 0f : 1f;
        AudioListener.pause = on;
        messageText.text = on ? "PAUSED\n\nESC OR P TO KEEP PLAYING\nQ FOR THE MAIN MENU\n\nM MUSIC ON/OFF   N SOUND ON/OFF" : "";
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;            // never leave the next scene frozen
        AudioListener.pause = false;
    }

    void Update()
    {
        // the rattle loop follows the shared sound volume / N mute while it plays
        if (rattleSource != null && rattleSource.isPlaying) rattleSource.volume = rattleVolume * effectsVolume * AudioPrefs.Sfx;

        if (card != null)
        {
            // the card handles Esc / P, the field notes and Q while it is open
            card.pauseAllowed = state == State.Playing || state == State.Carried;
            if (FieldNoteCard.IsOpen) return;
        }
        else if (GameKeys.Pressed(GameKeys.Pause) && (paused || state == State.Playing || state == State.Carried))
        {
            SetPaused(!paused);
            return;
        }
        if (paused)
        {
            if (GameKeys.Pressed(GameKeys.Quit)) { SetPaused(false); SceneManager.LoadScene("MainMenu"); }
            return;
        }

        Vector2Int key = ReadDirectionKey();

        if (eventTimer > 0)
        {
            eventTimer -= Time.deltaTime;
            if (eventTimer <= 0) eventText.text = "";
        }

        UpdateWind();
        if (state == State.Carried) return;   // the hawk is flying off with you
        if (state != State.Dead) AnimateSnake();

        if (state == State.Ready)
        {
            if (card != null)
            {
                state = State.Playing;          // the card is closed, so Space was pressed: go
                return;
            }
            if (key != Vector2Int.zero)
            {
                if (key != -dir) dir = key;     // can't start by reversing into yourself
                messageText.text = "";
                state = State.Playing;
            }
            return;
        }

        if (state == State.Dead)
        {
            if (Time.time - deadTime < 0.5f) return;   // short pause so a held key doesn't skip the screen
            if (GameKeys.Pressed(GameKeys.PlayAgain)) ResetGame();
            else if (GameKeys.Pressed(GameKeys.Quit)) SceneManager.LoadScene("MainMenu");
            return;
        }

        // Playing: remember the turn. Compare with the last queued turn so two quick
        // presses (like up then left) both count, but you can't reverse straight back.
        if (key != Vector2Int.zero && IsInside(body[0]))
            exitDir = key;              // underground: the last arrow pressed is the way you come out
        else if (key != Vector2Int.zero && turns.Count < 2)
        {
            Vector2Int last = turns.Count > 0 ? LastTurn() : dir;
            if (key != last && key != -last) turns.Enqueue(key);
        }

        UpdateBonus();
        AnimatePrey(meal);
        AnimatePrey(bonus);
        MaybeHop(meal);
        MaybeHop(bonus);

        if (hawkRoutine == null)
        {
            hawkTimer -= Time.deltaTime;
            if (hawkTimer <= 0) hawkRoutine = StartCoroutine(HawkAttack());
        }

        // holding the key for the way you're already going speeds the snake up
        float step = HeldDirection(dir) ? stepTime * holdStepFactor : stepTime;
        stepTimer += Time.deltaTime;
        if (stepTimer >= step)
        {
            stepTimer = Mathf.Min(stepTimer - step, step);
            Step();
        }
    }

    bool HeldDirection(Vector2Int d)
    {
        if (d == Vector2Int.up) return GameKeys.Held(GameKeys.Up);
        if (d == Vector2Int.down) return GameKeys.Held(GameKeys.Down);
        if (d == Vector2Int.left) return GameKeys.Held(GameKeys.Left);
        if (d == Vector2Int.right) return GameKeys.Held(GameKeys.Right);
        return false;
    }

    Vector2Int LastTurn()
    {
        Vector2Int last = dir;
        foreach (Vector2Int t in turns) last = t;
        return last;
    }

    Vector2Int ReadDirectionKey()
    {
        if (GameKeys.Pressed(GameKeys.Up)) return Vector2Int.up;
        if (GameKeys.Pressed(GameKeys.Down)) return Vector2Int.down;
        if (GameKeys.Pressed(GameKeys.Left)) return Vector2Int.left;
        if (GameKeys.Pressed(GameKeys.Right)) return Vector2Int.right;
        return Vector2Int.zero;
    }

    void Step()
    {
        Vector2Int next;
        if (IsInside(body[0]))
        {
            // Underground. Keep sliding in until the whole body is inside,
            // rest a few steps, then come out the far side of the hole.
            bool allInside = body.TrueForAll(IsInside);
            if (!allInside) next = NewInsideCell();
            else if (restLeft > 0) { restLeft--; return; }
            else
            {
                dir = exitDir;
                next = burrowCell + dir;        // out of the hole, heading the last way you pressed
                Play(burrowSound, 0.5f, 1.15f);
                turns.Clear();
            }
        }
        else
        {
            if (turns.Count > 0) dir = turns.Dequeue();
            next = body[0] + dir;

            if (IsBurrow(next))                 // head goes down the hole
            {
                burrowCell = next;
                enterDir = dir;
                exitDir = dir;                  // no arrow pressed underground = keep going straight
                Play(burrowSound, 0.6f);
                turns.Clear();
                restLeft = restSteps;
                next = NewInsideCell();
            }
            // Hit the edge?
            else if (next.x < 0 || next.y < 0 || next.x >= cols || next.y >= rows) { Die(); return; }
        }

        // Hit yourself? The tail moves out of the way this step unless the snake is growing.
        int checkCount = growPending > 0 ? body.Count : body.Count - 1;
        for (int i = 0; i < checkCount; i++)
            if (body[i] == next) { Die(); return; }

        body.Insert(0, next);
        // A lump stays at the same spot in the body unless we move it: every 2nd step it
        // slides one segment toward the tail, and it's gone once it gets there.
        if (++bulgeTick % 2 == 0)
            for (int i = 0; i < bulges.Count; i++) bulges[i]++;
        bulges.RemoveAll(b => b >= body.Count - 1);
        if (growPending > 0) growPending--;
        else body.RemoveAt(body.Count - 1);

        // Eat?
        if (meal != null && !meal.arriving && next == meal.cell)
        {
            Eat(meal);
            RemovePrey(ref meal);
            SpawnMeal();
        }
        else if (bonus != null && !bonus.arriving && next == bonus.cell && !TryDodge(bonus, body[1]))
        {
            Eat(bonus);
            RemovePrey(ref bonus);
        }

        // Quail sees you coming if your head is close and out in the open.
        if (bonus != null && bonus.kind == quail && !bonus.arriving && !IsInside(next) && !InGrass(next))
        {
            Vector2Int d = next - bonus.cell;
            if (Mathf.Abs(d.x) + Mathf.Abs(d.y) <= flushDistance)
            {
                Flush();
            }
        }
        Draw();
    }

    void Eat(Prey p)
    {
        score += p.kind.points;
        foreach (Tally t in tally) if (t.kind == p.kind) t.count++;
        UpdateTally();
        growPending += p.kind.grow;
        bulges.Add(1);                          // the lump starts just behind the head
        // gulp: lower for a big meal, higher for a small bird; a chime for the bonus animals
        float pitch = p.kind == rabbit ? 0.85f : p.kind == quail ? 1.25f : p.kind == foxSquirrel ? 1.1f : 1f;
        Play(gulpSound, 0.6f, pitch);
        if (p.kind == quail || p.kind == foxSquirrel) Play(bonusSound, 0.6f);
        else Play(blipSound, 0.45f);
        if (p.kind == gopherFrog) Play(frogSound, 0.5f, Random.Range(0.95f, 1.08f));
        stepTime = Mathf.Max(minStepTime, stepTime - speedUpPerFood);
        UpdateMusicSpeed();
        UpdateScore();
        FloatingPoints("+" + p.kind.points, CellToWorld(p.cell));
    }

    Coroutine lifeBlink;

    // The center message gets a dark card behind it, sized to the text, so it reads over the board.
    void LateUpdate()
    {
        if (messageText == null || messageBorder == null) return;
        bool on = !string.IsNullOrEmpty(messageText.text);
        messageBorder.gameObject.SetActive(on);
        if (!on) return;
        Vector2 size = messageText.GetPreferredValues(messageText.text, 1600, 600) + new Vector2(120, 80);
        RectTransform b = messageBorder.rectTransform, t = (RectTransform)messageText.transform;
        b.anchorMin = b.anchorMax = new Vector2(0.5f, 0.5f);
        b.anchoredPosition = t.anchoredPosition;
        b.sizeDelta = size + new Vector2(24, 24);
        RectTransform p = messagePanel.rectTransform;
        p.anchorMin = p.anchorMax = new Vector2(0.5f, 0.5f);
        p.anchoredPosition = Vector2.zero;
        p.sizeDelta = size;
    }

    // Lives you have show the colored snake; lost ones show the grey one (or hide, with no art).
    void UpdateLives()
    {
        if (lifeBlink != null) { StopCoroutine(lifeBlink); lifeBlink = null; }
        for (int i = 0; i < rattleIcons.Count; i++) ShowLife(i, i < lives);
    }

    void ShowLife(int i, bool have)
    {
        Image img = rattleIcons[i].GetComponent<Image>();
        if (lifeSprite != null && lifeEmptySprite != null)
        {
            rattleIcons[i].SetActive(true);
            img.sprite = have ? lifeSprite : lifeEmptySprite;
        }
        else rattleIcons[i].SetActive(have);
    }

    // The life the hawk just took flashes between live and lost, then stays lost.
    IEnumerator BlinkLife(int i)
    {
        if (i < 0 || i >= rattleIcons.Count) yield break;
        float t = 0f;
        bool on = true;
        while (t < lifeBlinkTime)
        {
            ShowLife(i, on);
            on = !on;
            yield return new WaitForSeconds(0.12f);
            t += 0.12f;
        }
        ShowLife(i, false);
        lifeBlink = null;
    }

    // Bonus prey: count down to the next one, and let the squirrel run off when its time is up.
    void UpdateBonus()
    {
        if (bonus == null)
        {
            bonusTimer -= Time.deltaTime;
            if (bonusTimer <= 0)
            {
                bonusTimer = Random.Range(bonusEvery.x, bonusEvery.y);
                if (Random.value < 0.5f) SpawnSquirrel(); else SpawnQuail();
            }
        }
        else if (bonus.kind == foxSquirrel && !bonus.arriving)
        {
            bonus.timeLeft -= Time.deltaTime;
            if (bonus.timeLeft <= 0)
            {
                StartCoroutine(FlyAway(bonus.sr, bonus.cell.x < cols / 2 ? Vector2.left : Vector2.right, bonus.frames));
                bonus = null;                // it just runs off, no text or sound (keeps the game calm)
            }
        }
    }

    // ---------- prey ----------

    // A random empty cell. inGrass: null = anywhere, true = only grass, false = only open ground.
    bool TryFreeCell(bool? inGrass, out Vector2Int cell)
    {
        List<Vector2Int> free = new List<Vector2Int>();
        for (int x = 0; x < cols; x++)
            for (int y = 0; y < rows; y++)
            {
                Vector2Int c = new Vector2Int(x, y);
                if (body.Contains(c) || IsBurrow(c)) continue;
                if (meal != null && meal.cell == c) continue;
                if (bonus != null && bonus.cell == c) continue;
                if (inGrass.HasValue && InGrass(c) != inGrass.Value) continue;
                if (body.Count > 0 && !IsInside(body[0]))
                {
                    Vector2Int d = c - body[0];
                    if (Mathf.Abs(d.x) + Mathf.Abs(d.y) < 3) continue;   // not right under your nose
                }
                free.Add(c);
            }
        cell = free.Count > 0 ? free[Random.Range(0, free.Count)] : Vector2Int.zero;
        return free.Count > 0;
    }

    Prey NewPrey(PreyKind kind, Vector2Int cell)
    {
        Prey p = new Prey { kind = kind, cell = cell };
        if (kind.variants != null && kind.variants.Length > 0)
            p.frames = kind.variants[Random.Range(0, kind.variants.Length)].frames;
        bool art = p.frames != null && p.frames.Length > 0;
        p.sr = NewRenderer(kind.name, art ? p.frames[0] : segSprite, art ? Color.white : kind.color, 500);   // above the grass for now
        p.sr.transform.position = CellToWorld(cell);
        p.sr.flipX = Random.value < 0.5f;          // sprites face right; half of them face left
        p.animTimer = Random.Range(0.3f, 1.5f);
        // a soft shadow at its feet (the sprite's pivot is 5 px above its bottom edge)
        int w = Mathf.Max(4, (art ? (int)p.frames[0].rect.width : cellPx) - 4);
        p.shadow = NewRenderer("Shadow", ShadowSprite(w), new Color(0, 0, 0, 0.22f), 499);
        p.shadow.transform.SetParent(p.sr.transform, false);
        p.shadow.transform.localPosition = new Vector3(0, -4.5f, 0) / pixelsPerUnit;
        return p;
    }

    // A flat oval, w pixels wide and 3 tall, made once per width.
    Sprite ShadowSprite(int w)
    {
        if (shadowSprites.TryGetValue(w, out Sprite s)) return s;
        Texture2D tex = new Texture2D(w, 3);
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < 3; y++)
            for (int x = 0; x < w; x++)
            {
                bool corner = y != 1 && (x == 0 || x == w - 1);
                tex.SetPixel(x, y, corner ? Color.clear : Color.white);
            }
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, w, 3), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        shadowSprites[w] = s;
        return s;
    }

    // Appearing: a quick squash and bounce, a little puff of sand and a soft pop.
    IEnumerator PopIn(Prey p, bool sound = true)
    {
        if (sound) Play(popSound, 0.5f);
        StartCoroutine(Puff(CellToWorld(p.cell) - new Vector3(0, cellPx / 2f, 0) / pixelsPerUnit));
        Vector2[] keys = { new Vector2(1.35f, 0.5f), new Vector2(0.85f, 1.2f), new Vector2(1.06f, 0.95f), Vector2.one };
        float[] at = { 0.06f, 0.14f, 0.2f, 0.28f };
        Vector2 from = new Vector2(0.4f, 0.2f);
        float t0 = 0;
        for (int k = 0; k < keys.Length; k++)
        {
            for (float t = 0; t < at[k] - t0; t += Time.deltaTime)
            {
                if (p.sr == null) yield break;
                Vector2 sc = Vector2.Lerp(from, keys[k], t / (at[k] - t0));
                p.sr.transform.localScale = new Vector3(sc.x, sc.y, 1);
                yield return null;
            }
            from = keys[k];
            t0 = at[k];
        }
        if (p.sr != null) p.sr.transform.localScale = Vector3.one;
    }

    IEnumerator Puff(Vector3 pos)
    {
        if (puffSprites == null || puffSprites.Length == 0) yield break;
        SpriteRenderer sr = NewRenderer("Puff", puffSprites[0], Color.white, 498);
        sr.transform.position = pos;
        foreach (Sprite f in puffSprites)
        {
            sr.sprite = f;
            yield return new WaitForSeconds(0.07f);
        }
        Destroy(sr.gameObject);
    }

    // The squirrel runs in from the nearer side of the board and stops on its cell.
    IEnumerator RunIn(Prey p)
    {
        p.arriving = true;
        int fromX = p.cell.x < cols / 2 ? 0 : cols - 1;
        Vector3 a = CellToWorld(new Vector2Int(fromX, p.cell.y)), b = CellToWorld(p.cell);
        float time = Mathf.Max(0.15f, Mathf.Abs(p.cell.x - fromX) / arriveSpeed);
        p.sr.flipX = fromX > p.cell.x;                      // face the way it runs
        bool real = squirrelCalls != null && squirrelCalls.Length > 0;
        Play(real ? squirrelCalls[Random.Range(0, squirrelCalls.Length)] : squirrelSound, 0.35f);
        for (float t = 0; t < time; t += Time.deltaTime)
        {
            if (p.sr == null) yield break;
            p.sr.transform.position = Vector3.Lerp(a, b, t / time);
            if (p.frames != null && p.frames.Length > 1) p.sr.sprite = p.frames[(int)(t / 0.08f) % 2];
            p.sr.color = new Color(1, 1, 1, Mathf.Clamp01(t / 0.12f));
            yield return null;
        }
        if (p.sr == null) yield break;
        p.sr.transform.position = b;
        p.sr.color = Color.white;
        if (p.frames != null) p.sr.sprite = p.frames[0];
        p.arriving = false;
    }

    // The quail flies in from above and off to one side, lands, and settles into the grass.
    IEnumerator FlyIn(Prey p)
    {
        p.arriving = true;
        p.shadow.enabled = false;                           // no shadow until it's on the ground
        float side = Random.value < 0.5f ? -1 : 1;
        Vector3 b = CellToWorld(p.cell), a = b + new Vector3(side * 40, 45, 0) / pixelsPerUnit;
        float time = Mathf.Max(0.4f, 6f / arriveSpeed * 1.4f);
        p.sr.flipX = side > 0;                              // flying toward -side
        for (float t = 0; t < time; t += Time.deltaTime)
        {
            if (p.sr == null) yield break;
            float k = 1 - (1 - t / time) * (1 - t / time);  // slows down to land
            p.sr.transform.position = Vector3.Lerp(a, b, k);
            if (quailFlySprites != null && quailFlySprites.Length > 1) p.sr.sprite = quailFlySprites[(int)(t / 0.06f) % quailFlySprites.Length];
            yield return null;
        }
        if (p.sr == null) yield break;
        p.sr.transform.position = b;
        if (p.frames != null) p.sr.sprite = p.frames[0];
        p.shadow.enabled = true;
        p.arriving = false;
        StartCoroutine(PopIn(p, false));                    // a little landing bounce
    }

    void Flush()
    {
        StartCoroutine(FlyAway(bonus.sr, Vector2.up, quailFlySprites));
        bonus = null;
        Play(flushSound, 0.9f);
    }

    // Rabbits and squirrels hop to a neighboring cell now and then
    // (never into the snake, a burrow, the other animal or off the board).
    void MaybeHop(Prey p)
    {
        if (p == null || p.arriving || p.hopping) return;
        if (p.kind == cottonRat) { Shuffle(p); return; }
        if (p.kind != rabbit && p.kind != foxSquirrel && p.kind != quail && p.kind != gopherFrog) return;
        Vector2 every = p.kind == rabbit ? rabbitHopEvery : p.kind == quail ? quailHopEvery
                      : p.kind == gopherFrog ? frogHopEvery : squirrelHopEvery;
        if (p.hopTimer <= 0) p.hopTimer = Random.Range(every.x, every.y);
        p.hopTimer -= Time.deltaTime;
        if (p.hopTimer > 0) return;
        p.hopTimer = Random.Range(every.x, every.y);
        Prey other = p == meal ? bonus : meal;
        Vector2Int[] ways = { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
        for (int k = 0; k < 8; k++)
        {
            Vector2Int way = ways[Random.Range(0, 4)];
            float longChance = p.kind == gopherFrog ? frogLongHopChance : longHopChance;
            int reach = p.kind != quail && Random.value < longChance ? 2 : 1;
            Vector2Int to = p.cell + way * reach;
            if (to.x < 0 || to.y < 0 || to.x >= cols || to.y >= rows) continue;
            if (body.Contains(to) || IsBurrow(to) || (other != null && other.cell == to)) continue;
            if (reach == 2 && (body.Contains(p.cell + way) || IsBurrow(p.cell + way))) continue;   // can't hop over the snake
            if (p.kind == quail && !InGrass(to)) continue;          // quail stay in cover
            if (!IsInside(body[0]))
            {
                Vector2Int d = to - body[0];
                if (Mathf.Abs(d.x) + Mathf.Abs(d.y) < 2) continue;   // don't hop right in front of the snake
            }
            if (p.kind == gopherFrog)
            {
                Sprite rest = p.frames != null && p.frames.Length > 0 ? p.frames[0] : null;
                if (reach == 1 && Random.value < frogWalkChance)
                    StartCoroutine(Hop(p, to, 0.6f, 0.5f, frogWalkSprite, rest));   // slow crawl, step step
                else
                    StartCoroutine(Hop(p, to, 0.3f, 5f, frogLeapSprite));           // plop
            }
            else StartCoroutine(Hop(p, to));
            return;
        }
    }

    // A cotton rat shuffles a pixel or two and sometimes turns around, but never leaves its cell.
    void Shuffle(Prey p)
    {
        if (p.hopTimer <= 0) p.hopTimer = Random.Range(ratShuffleEvery.x, ratShuffleEvery.y);
        p.hopTimer -= Time.deltaTime;
        if (p.hopTimer > 0) return;
        p.hopTimer = Random.Range(ratShuffleEvery.x, ratShuffleEvery.y);
        p.sr.transform.position = CellToWorld(p.cell) + new Vector3(Random.Range(-2, 3), 0, 0) / pixelsPerUnit;
        if (Random.value < 0.3f) p.sr.flipX = !p.sr.flipX;
    }

    // The squirrel sometimes jumps aside just as the snake strikes. Returns true if it got away.
    bool TryDodge(Prey p, Vector2Int strikeFrom)
    {
        if (p != null && p.kind == quail && !p.arriving && Random.value < quailLastSecondFlush)
        {
            Flush();                // it heard you at the last second
            return true;
        }
        if (p == null || p.kind != foxSquirrel || p.arriving || p.hopping || Random.value >= squirrelDodge) return false;
        Vector2Int[] ways = { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
        int start = Random.Range(0, 4);
        for (int k = 0; k < 4; k++)
        {
            Vector2Int to = p.cell + ways[(start + k) % 4];
            if (to == strikeFrom || to.x < 0 || to.y < 0 || to.x >= cols || to.y >= rows) continue;
            if (body.Contains(to) || IsBurrow(to) || (meal != null && meal.cell == to)) continue;
            StartCoroutine(Hop(p, to));
            return true;
        }
        return false;     // boxed in: caught
    }

    // Moves an animal to a cell in a little arc. dur = seconds, arcPx = arc height in art pixels.
    // moving / moving2: frames to show on the way (two = they alternate, like steps); null = keep the sprite.
    IEnumerator Hop(Prey p, Vector2Int to, float dur = 0.22f, float arcPx = 4f, Sprite moving = null, Sprite moving2 = null)
    {
        p.hopping = true;
        Vector3 a = CellToWorld(p.cell), b = CellToWorld(to);
        if (to.x != p.cell.x) p.sr.flipX = to.x < p.cell.x;
        p.cell = to;                                          // it counts as being there right away
        for (float t = 0; t < dur; t += Time.deltaTime)
        {
            if (p.sr == null || (p != meal && p != bonus)) yield break;     // eaten, flushed or gone
            float k = t / dur;
            if (moving != null) p.sr.sprite = moving2 != null && (int)(t / 0.15f) % 2 == 1 ? moving2 : moving;
            p.sr.transform.position = Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(Mathf.PI * k) * arcPx / pixelsPerUnit;
            if (p.shadow != null) p.shadow.transform.position = Vector3.Lerp(a, b, k) + new Vector3(0, -4.5f, 0) / pixelsPerUnit;
            yield return null;
        }
        if (p.sr == null) yield break;
        if (moving != null && p.frames != null && p.frames.Length > 0) p.sr.sprite = p.frames[0];
        p.sr.transform.position = b;
        if (p.shadow != null) p.shadow.transform.localPosition = new Vector3(0, -4.5f, 0) / pixelsPerUnit;
        p.hopping = false;
    }

    // Prey sit still most of the time, then do their little move for a moment.
    void AnimatePrey(Prey p)
    {
        if (p == null || p.arriving || p.hopping || p.frames == null || p.frames.Length < 2) return;
        p.animTimer -= Time.deltaTime;
        if (p.animTimer > 0) return;
        bool resting = p.sr.sprite == p.frames[0];
        // from rest, do one of its moves (picked at random if it has several); then rest again
        p.sr.sprite = resting ? p.frames[Random.Range(1, p.frames.Length)] : p.frames[0];
        p.animTimer = resting ? Random.Range(0.25f, 0.6f) : Random.Range(0.6f, 2.2f);
    }

    void SpawnMeal()
    {
        if (!TryFreeCell(null, out Vector2Int c)) return;   // board full: you win (very rare)
        float roll = Random.value;
        meal = NewPrey(roll < rabbitChance ? rabbit : roll < rabbitChance + frogChance ? gopherFrog : cottonRat, c);
        StartCoroutine(PopIn(meal, false));     // silent: a new meal comes right after every gulp
    }

    void SpawnSquirrel()
    {
        if (!TryFreeCell(false, out Vector2Int c)) return;
        bonus = NewPrey(foxSquirrel, c);
        bonus.timeLeft = squirrelStays;     // counts down once it has arrived
        StartCoroutine(RunIn(bonus));
    }

    // Quail sit in the grass, so you can sneak up through it.
    void SpawnQuail()
    {
        if (!TryFreeCell(true, out Vector2Int c)) return;
        bonus = NewPrey(quail, c);
        Play(callSound, 0.3f);
        StartCoroutine(FlyIn(bonus));
    }

    void RemovePrey(ref Prey p)
    {
        if (p != null) Destroy(p.sr.gameObject);
        p = null;
    }

    // Placeholder "leaving" animation: slide off quickly while fading out.
    // An animal leaving: flaps or runs (switching frames fast) while it slides off and fades.
    IEnumerator FlyAway(SpriteRenderer sr, Vector2 way, Sprite[] frames = null)
    {
        foreach (Transform child in sr.transform) Destroy(child.gameObject);   // its shadow
        sr.transform.localScale = Vector3.one;
        Vector3 start = sr.transform.position;
        Color c = sr.color;
        if (way.x != 0) sr.flipX = way.x < 0;
        for (float t = 0; t < 0.6f; t += Time.deltaTime)
        {
            if (frames != null && frames.Length > 1) sr.sprite = frames[(int)(t / 0.08f) % frames.Length];
            sr.transform.position = start + (Vector3)(way * t * 8f);
            sr.color = new Color(c.r, c.g, c.b, 1 - t / 0.6f);
            yield return null;
        }
        Destroy(sr.gameObject);
    }

    // ---------- hawk ----------

    // Placeholder shadow: a dark oval about two cells wide.
    Sprite MakeShadow()
    {
        int s = cellPx * 2;
        Texture2D tex = new Texture2D(s, s);
        tex.filterMode = FilterMode.Point;
        float c = (s - 1) / 2f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = (x - c) / (s * 0.5f), dy = (y - c) / (s * 0.3f);   // wider than tall, like wings
                tex.SetPixel(x, y, dx * dx + dy * dy <= 1f ? Color.white : Color.clear);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), pixelsPerUnit);
    }

    // The shadow circles for a few seconds (your warning), then dives at your head.
    // Where your head is when it lands decides what happens.
    IEnumerator HawkAttack()
    {
        // First you only hear it: a cry from somewhere overhead. Then the shadow shows up.
        bool cries = hawkCries != null && hawkCries.Length > 0;
        Play(cries ? hawkCries[Random.Range(0, hawkCries.Length)] : hawkSound, 0.8f);
        yield return new WaitForSeconds(hawkHeadsUp);

        ShowEvent("HAWK! HIDE!");
        if (MusicManager.instance != null) MusicManager.instance.Dip(musicHawkDip);
        Rattle(true);                                 // the snake buzzes its warning
        hawkShadow.gameObject.SetActive(true);
        bool art = hawkShadowSprites != null && hawkShadowSprites.Length > 1;
        float size = art ? 1f : 1.5f;                 // the drawn shadow stays at 1x (whole pixels)
        hawkShadow.color = new Color(0, 0, 0, 0.4f);
        Vector3 center = CellToWorld(new Vector2Int(Random.Range(cols / 4, cols * 3 / 4), Random.Range(rows / 4, rows * 3 / 4)));
        float radius = cellPx * 4f / pixelsPerUnit;
        float angle = Random.Range(0f, 360f);

        for (float t = 0; t < hawkWarning; t += Time.deltaTime)
        {
            angle += 120f * Time.deltaTime;
            hawkShadow.transform.position = center + Quaternion.Euler(0, 0, angle) * Vector3.right * radius;
            hawkShadow.transform.localScale = Vector3.one * size * hawkScale;
            if (art)
            {
                hawkShadow.sprite = hawkShadowSprites[(int)(t * 3f) % 2];          // slow wingbeats
                hawkShadow.transform.rotation = Quaternion.Euler(0, 0, Snap45(angle));   // faces the way it circles
            }
            yield return null;
        }

        // Did it see you? Never in a burrow, not often in grass. If not, it dives at a spot away from you.
        Vector2Int seenAt = body[0];
        bool spotted = !IsInside(seenAt) && (!InGrass(seenAt) || Random.value < grassCatchChance);
        Vector3 missSpot = CellToWorld(MissCell(IsInside(seenAt) ? burrowCell : seenAt));
        Play(diveSound, 0.8f);
        Vector3 from = hawkShadow.transform.position;
        for (float t = 0; t < hawkDiveTime; t += Time.deltaTime)
        {
            float k = t / hawkDiveTime;
            Vector3 target = spotted ? HeadWorld() : missSpot;
            hawkShadow.transform.position = Vector3.Lerp(from, target, k);
            hawkShadow.transform.localScale = Vector3.one * Mathf.Lerp(size, 1f, k) * hawkScale;
            if (art)
            {
                hawkShadow.sprite = hawkShadowSprites[1];                          // wings tucked for the dive
                Vector3 d = target - hawkShadow.transform.position;
                if (d.sqrMagnitude > 0.001f)
                    hawkShadow.transform.rotation = Quaternion.Euler(0, 0, Snap45(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90));
            }
            yield return null;
        }

        // It saw you: you're caught unless you made it into a burrow (or into grass, with luck) during the dive.
        Vector2Int head = body[0];
        bool caught;
        if (!spotted) caught = false;
        else if (IsInside(head)) caught = false;
        else if (InGrass(head) && !InGrass(seenAt)) caught = Random.value < grassCatchChance;
        else caught = true;
        if (!caught) ShowEvent(IsInside(head) ? "SAFE IN THE BURROW" : "HAWK MISSES!");

        Rattle(false);
        bool lands = !caught && hawkSprites != null && hawkSprites.Length > 1;
        if (!lands) hawkShadow.gameObject.SetActive(false);
        hawkRoutine = null;
        hawkTimer = Random.Range(hawkEvery.x, hawkEvery.y);
        if (MusicManager.instance != null) MusicManager.instance.Dip(1f);
        if (caught) HawkCatch();
        else if (lands) StartCoroutine(HawkLandsEmpty());
    }

    // Caught: the "wrong!" buzzer right away, over the music (which dips under it),
    // then a fierce scream as the hawk takes off with you.
    IEnumerator CaughtSounds()
    {
        if (caughtSound == null) Debug.LogWarning("SnakeGame: Caught Sound is empty in the Inspector.");
        else if (MusicManager.instance != null) MusicManager.instance.PlaySting(caughtSound, 1f, musicStingDip);
        else Play(caughtSound, 1f);
        yield return new WaitForSeconds(0.5f);
        if (hawkCries != null && hawkCries.Length > 0) Play(hawkCries[Random.Range(0, Mathf.Min(3, hawkCries.Length))], 0.7f, 0.9f);
    }

    // The life-lost jingle, once the buzzer and scream are done so they don't pile up.
    IEnumerator LifeLostJingle()
    {
        yield return new WaitForSeconds(1.3f);
        if (MusicManager.instance != null) MusicManager.instance.PlaySting(lifeLostSound, 0.7f, musicStingDip);
    }

    // Where a hawk that never saw you comes down: well away from you, like it guessed wrong.
    Vector2Int MissCell(Vector2Int from)
    {
        Vector2Int best = new Vector2Int(cols / 2, rows / 2);
        int bestD = -1;
        for (int k = 0; k < 40; k++)
        {
            Vector2Int c = new Vector2Int(Random.Range(0, cols), Random.Range(0, rows));
            if (body.Contains(c)) continue;
            int d = Mathf.Abs(c.x - from.x) + Mathf.Abs(c.y - from.y);
            if (d >= hawkMissDistance.x && d <= hawkMissDistance.y) return c;
            if (d > bestD) { best = c; bestD = d; }      // no luck: the farthest one tried
        }
        return best;
    }

    // Missed: the hawk lands on the empty spot, looks around for a moment, then flaps off.
    IEnumerator HawkLandsEmpty()
    {
        hawkShadow.color = Color.white;
        hawkShadow.transform.rotation = Quaternion.identity;
        hawkShadow.transform.localScale = Vector3.one * hawkScale;
        for (float t = 0; t < hawkLandedTime; t += Time.deltaTime)
        {
            if (hawkRoutine != null || state != State.Playing) yield break;   // a new hawk or game over took over
            hawkShadow.sprite = hawkSprites[(int)(t / 0.35f) % 2];          // slow wing shuffles, looking around
            yield return null;
        }
        StartCoroutine(HawkLeaves(true));
    }

    // Where the head is on screen (the burrow, if you're underground).
    Vector3 HeadWorld() => CellToWorld(IsInside(body[0]) ? burrowCell : body[0]);

    void HawkCatch()
    {
        Play(strikeSound, 1f);
        // a loud, fierce scream (the long screams are the first three cries) and the "bad news" hit
        StartCoroutine(CaughtSounds());
        lives--;
        UpdateLives();
        lifeBlink = StartCoroutine(BlinkLife(lives));
        int lose = Mathf.Min(Mathf.RoundToInt(body.Count * hawkTakesShare), body.Count - 2);   // always keep 2
        int penalty = Mathf.Max(hawkPenaltyPoints, Mathf.Max(lose, 0) * hawkPointsPerSegment);
        score = Mathf.Max(0, score - penalty);
        UpdateScore();

        if (lives <= 0 || hawkEndsGame)
        {
            StartCoroutine(CarryAway());
            return;
        }
        StartCoroutine(LifeLostJingle());
        StartCoroutine(GrabAndDrop(lose, penalty));
    }

    // Caught with lives left: the hawk grabs the snake, lifts it, loses its grip and drops it,
    // then flaps off. The snake lands minus the lost part and play picks up again.
    IEnumerator GrabAndDrop(int lose, int penalty)
    {
        state = State.Carried;                       // pauses movement and input
        ShowEvent("HAWK STRIKE!  -" + penalty);
        List<Transform> vis = new List<Transform>();
        foreach (SpriteRenderer sr in segs) if (sr.gameObject.activeSelf) vis.Add(sr.transform);
        List<Vector3> home = new List<Vector3>();
        foreach (Transform tr in vis) home.Add(tr.position);

        bool art = hawkSprites != null && hawkSprites.Length > 1;
        hawkShadow.gameObject.SetActive(true);
        hawkShadow.color = art ? Color.white : new Color(0, 0, 0, 0.4f);
        if (art) hawkShadow.transform.rotation = Quaternion.identity;   // facing up
        hawkShadow.transform.localScale = Vector3.one * hawkScale;
        float px = 1f / pixelsPerUnit;
        float lift = 14f * px;

        // lift: the head goes up the most, the rest of the body dangles and sways below it
        for (float t = 0; t < 0.6f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0, 1, t / 0.6f);
            Lift(vis, home, lift * k, t);
            hawkShadow.transform.position = (vis.Count > 0 ? vis[0].position : HeadWorld()) + Vector3.up * 3 * px;
            if (art) hawkShadow.sprite = hawkSprites[(int)(t / 0.1f) % 2];
            yield return null;
        }
        // lost its grip: the snake drops back down
        Vector3 hawkFrom = hawkShadow.transform.position;
        for (float t = 0; t < 0.15f; t += Time.deltaTime)
        {
            Lift(vis, home, lift * (1 - t / 0.15f), 0.6f);
            hawkShadow.transform.position = hawkFrom + Vector3.up * t * 4f;
            if (art) hawkShadow.sprite = hawkSprites[(int)(t / 0.1f) % 2];
            yield return null;
        }
        for (int i = 0; i < vis.Count; i++) vis[i].position = home[i];

        if (lose > 0) body.RemoveRange(body.Count - lose, lose);
        bulges.RemoveAll(b => b >= body.Count - 1);
        Draw();
        stepTimer = 0;
        state = State.Playing;                       // first, or HawkLeaves thinks the game is over and stops
        StartCoroutine(HawkLeaves(art));
    }

    // Each segment rises less the further it is from the head, with a little side-to-side swing.
    void Lift(List<Transform> vis, List<Vector3> home, float height, float t)
    {
        int n = Mathf.Max(1, vis.Count);
        for (int i = 0; i < vis.Count; i++)
        {
            float share = 1f - (float)i / n;
            float sway = Mathf.Sin(t * 14f + i * 0.6f) * height * 0.15f * (1 - share);
            vis[i].position = home[i] + new Vector3(sway, height * share, 0);
        }
    }

    // The hawk flaps off the top of the screen after dropping you.
    IEnumerator HawkLeaves(bool art)
    {
        Play(wingsSound, 0.8f);
        Vector3 from = hawkShadow.transform.position;
        float side = from.x < 0 ? -1f : 1f;
        for (float t = 0; t < 1f; t += Time.deltaTime)
        {
            if (hawkRoutine != null || state != State.Playing) yield break;   // a new hawk or game over took over
            hawkShadow.transform.position = from + new Vector3(side * t * 3f, t * t * 6f + t * 2f, 0);
            if (art)
            {
                hawkShadow.sprite = hawkSprites[(int)(t / 0.1f) % 2];
                hawkShadow.transform.rotation = Quaternion.Euler(0, 0, side > 0 ? -45 : 45);
            }
            yield return null;
        }
        if (hawkRoutine == null) hawkShadow.gameObject.SetActive(false);
    }

    // Last life: the hawk climbs away with the limp snake dangling under it,
    // then the game-over screen. Each segment hangs from the one above it.
    IEnumerator CarryAway()
    {
        state = State.Carried;
        ShowEvent("");
        List<Transform> chain = new List<Transform>();
        foreach (SpriteRenderer sr in segs)
            if (sr.gameObject.activeSelf) { chain.Add(sr.transform); sr.color = deadColor; sr.sortingOrder = 599; }
        if (straightSprite != null)
        {
            // hang straight down: head up toward the hawk, body vertical, rattle at the bottom
            for (int i = 0; i < chain.Count; i++)
            {
                SpriteRenderer sr = chain[i].GetComponent<SpriteRenderer>();
                bool tailEnd = i == chain.Count - 1 && i > 0;
                if (i > 0 && !tailEnd) sr.sprite = IsBaby() ? youngStraightSprite : straightSprite;
                chain[i].rotation = Quaternion.Euler(0, 0, i == 0 ? 90 : tailEnd ? 270 : 90);
            }
        }

        hawkShadow.gameObject.SetActive(true);
        Play(wingsSound, 0.9f);
        Vector3 start = chain.Count > 0 ? chain[0].position : HeadWorld();
        float side = start.x < 0 ? 1f : -1f;                  // fly off toward the far side
        float link = cellPx * 0.8f / pixelsPerUnit;           // gap between hanging segments
        yield return new WaitForSeconds(0.3f);                // a beat on the ground first

        for (float t = 0; t < 2.2f; t += Time.deltaTime)
        {
            Vector3 hawkPos = start + new Vector3(side * t * 2f + Mathf.Sin(t * 5f) * 0.15f, t * t * 3f, 0);
            hawkShadow.transform.position = hawkPos;
            if (hawkSprites != null && hawkSprites.Length > 1)
            {
                // the hawk itself now, flapping hard as it climbs away
                hawkShadow.sprite = hawkSprites[(int)(t / 0.12f) % 2];
                hawkShadow.color = Color.white;
                hawkShadow.transform.localScale = Vector3.one * hawkScale;
                Vector2 v = new Vector2(side * 2f, 6f * t + 0.5f);
                hawkShadow.transform.rotation = Quaternion.Euler(0, 0, Snap45(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - 90));
            }
            else hawkShadow.transform.localScale = Vector3.one * (1f + t * 0.4f) * hawkScale;   // bigger as it climbs
            if (chain.Count > 0) chain[0].position = hawkPos;
            for (int i = 1; i < chain.Count; i++)
            {
                Vector3 p = chain[i].position + Vector3.down * 3f * Time.deltaTime;   // limp: gravity pulls it down
                Vector3 d = p - chain[i - 1].position;
                if (d.magnitude > link) p = chain[i - 1].position + d.normalized * link;
                chain[i].position = p;
            }
            yield return null;
        }
        Die("A HAWK GOT YOU");
    }

    static float Snap45(float a) => Mathf.Round(a / 45f) * 45f;

    void StopHawk()
    {
        if (hawkRoutine != null) StopCoroutine(hawkRoutine);
        hawkRoutine = null;
        if (hawkShadow != null) hawkShadow.gameObject.SetActive(false);
        Rattle(false);
        if (MusicManager.instance != null) MusicManager.instance.Dip(1f);
    }

    // The music speeds up a little as the snake does.
    void UpdateMusicSpeed()
    {
        if (MusicManager.instance == null) return;
        float k = Mathf.InverseLerp(startStepTime, minStepTime, stepTime);
        MusicManager.instance.SetSpeed(Mathf.Lerp(1f, musicTopSpeed, k));
    }

    // ---------- game over ----------

    void Die(string reason = "GAME OVER")
    {
        StopHawk();
        Play(gameOverSound, 0.55f);
        state = State.Dead;
        deadTime = Time.time;
        foreach (SpriteRenderer sr in segs) if (sr.gameObject.activeSelf) sr.color = deadColor;
        if (holePiece.gameObject.activeSelf) holePiece.color = deadColor;

        int best = PlayerPrefs.GetInt(HighScoreKey, 0);
        bool newBest = score > best;
        if (newBest) { best = score; PlayerPrefs.SetInt(HighScoreKey, best); PlayerPrefs.Save(); }
        UpdateScore();
        ShowEvent("");
        messageText.text = (newBest ? "NEW BEST!" : reason) +
            "\n\nSCORE " + score + "\n\nSPACE PLAY AGAIN   Q MAIN MENU";
    }

    // ---------- drawing ----------

    Vector3 CellToWorld(Vector2Int c)
    {
        float x = (c.x - cols / 2f) * cellPx + cellPx / 2f + boardOffsetPx.x;
        float y = (c.y - rows / 2f) * cellPx + cellPx / 2f + boardOffsetPx.y;
        return new Vector3(x, y, 0) / pixelsPerUnit;
    }

    void Draw()
    {
        while (segs.Count < body.Count) segs.Add(NewRenderer("Segment", segSprite, bodyColor, 2));
        bool art = straightSprite != null;
        bool baby = body.Count < adultLength && youngStraightSprite != null;
        Sprite straightS = baby ? youngStraightSprite : straightSprite;
        Sprite cornerS = baby ? youngCornerSprite : cornerSprite;
        Sprite bulgeS = baby ? straightSprite : bulgeStraightSprite;     // a baby's lump = adult width
        Sprite bulgeC = baby ? cornerSprite : bulgeCornerSprite;
        for (int i = 0; i < segs.Count; i++)
        {
            bool used = i < body.Count && !IsInside(body[i]);   // underground segments are hidden
            segs[i].gameObject.SetActive(used);
            if (!used) continue;
            SpriteRenderer sr = segs[i];
            sr.transform.position = CellToWorld(body[i]);
            sr.sortingOrder = i == 0 ? 3 : 2;

            if (!art)
            {
                sr.sprite = i == 0 ? headSprite : segSprite;
                sr.color = i == 0 ? headColor : bodyColor;
                sr.transform.rotation = Quaternion.identity;
                continue;
            }

            sr.color = Color.white;
            Vector2Int c = body[i];
            float angle;
            if (i == 0)
            {
                Vector2Int f = body.Count > 1 ? c - Neighbor(1) : dir;
                sr.sprite = HeadSprites()[tongueStep < 0 ? 0 : TongueSeq[tongueStep]];
                angle = DirAngle(f);
            }
            else if (i == body.Count - 1)
            {
                sr.sprite = TailSprites()[RattleFrame()];
                angle = DirAngle(c - Neighbor(i - 1));          // rattle points away from the body
            }
            else
            {
                Vector2Int a = Neighbor(i - 1) - c, b = Neighbor(i + 1) - c;
                bool fat = bulges.Contains(i);
                if (a == -b || a == b)
                {
                    sr.sprite = fat ? bulgeS : straightS;
                    angle = a.y == 0 ? 0 : 90;
                }
                else
                {
                    sr.sprite = fat ? bulgeC : cornerS;
                    angle = CornerAngle(a, b);
                }
            }
            sr.transform.rotation = Quaternion.Euler(0, 0, angle);
        }
        if (art) DrawHolePiece(baby);
        else holePiece.gameObject.SetActive(false);
    }

    // While the snake is half in a burrow, show the piece on the burrow's cell that folds
    // down into the hole, picked by which side of the burrow the body is on.
    void DrawHolePiece(bool baby)
    {
        holePiece.gameObject.SetActive(false);
        if (holeAdultSprites == null || holeAdultSprites.Length < 4) return;
        for (int i = 0; i + 1 < body.Count; i++)
        {
            if (IsInside(body[i]) == IsInside(body[i + 1])) continue;
            Vector2Int side = (IsInside(body[i]) ? body[i + 1] : body[i]) - burrowCell;
            int k = side == Vector2Int.right ? 0 : side == Vector2Int.up ? 1 : side == Vector2Int.left ? 2 : 3;
            Sprite[] set = baby && holeYoungSprites != null && holeYoungSprites.Length >= 4 ? holeYoungSprites : holeAdultSprites;
            holePiece.sprite = set[k];
            holePiece.color = Color.white;
            holePiece.transform.position = CellToWorld(burrowCell);
            holePiece.gameObject.SetActive(true);
            return;
        }
    }

    // A neighbor's cell. Underground segments count as being at the burrow,
    // so the pieces next to the hole bend toward it.
    Vector2Int Neighbor(int i) => IsInside(body[i]) ? burrowCell : body[i];

    // Z rotation (counter-clockwise) for a sprite drawn facing right.
    static float DirAngle(Vector2Int f)
    {
        if (f == Vector2Int.up) return 90;
        if (f == Vector2Int.left) return 180;
        if (f == Vector2Int.down) return 270;
        return 0;
    }

    // The corner sprite joins the left and bottom edges; turn it to join a and b.
    static float CornerAngle(Vector2Int a, Vector2Int b)
    {
        bool L = a == Vector2Int.left || b == Vector2Int.left;
        bool R = a == Vector2Int.right || b == Vector2Int.right;
        bool U = a == Vector2Int.up || b == Vector2Int.up;
        bool D = a == Vector2Int.down || b == Vector2Int.down;
        if (L && D) return 0;
        if (D && R) return 90;
        if (R && U) return 180;
        return 270;   // up and left
    }

    bool IsBaby() => body.Count < adultLength && youngStraightSprite != null;
    Sprite[] HeadSprites() => IsBaby() ? youngHeadSprites : headSprites;
    Sprite[] TailSprites() => IsBaby() ? youngTailSprites : tailSprites;

    int RattleFrame() => hawkRoutine != null && tailSprites.Length > 1 && (int)(Time.time * 20) % 2 == 1 ? 1 : 0;

    // Tongue flicks now and then; the rattle buzzes while a hawk is up.
    void AnimateSnake()
    {
        if (straightSprite == null || body.Count == 0) return;
        if (tongueStep < 0)
        {
            tongueTimer -= Time.deltaTime;
            if (tongueTimer <= 0) { tongueStep = 0; tongueTimer = 0.07f; }
        }
        else
        {
            tongueTimer -= Time.deltaTime;
            if (tongueTimer <= 0)
            {
                tongueStep++;
                tongueTimer = 0.07f;
                if (tongueStep >= TongueSeq.Length) { tongueStep = -1; tongueTimer = Random.Range(tongueEvery.x, tongueEvery.y); }
            }
        }
        if (!IsInside(body[0])) segs[0].sprite = HeadSprites()[tongueStep < 0 ? 0 : TongueSeq[tongueStep]];
        int last = body.Count - 1;
        if (last > 0 && !IsInside(body[last])) segs[last].sprite = TailSprites()[RattleFrame()];
    }

    void UpdateScore()
    {
        scoreText.text = "SCORE " + score;
        bestText.text = "BEST " + Mathf.Max(score, PlayerPrefs.GetInt(HighScoreKey, 0));
        PlaceLives();
    }

    // Life icons sit on the score line, just right of the score, so the board's top edge stays clear.
    void PlaceLives()
    {
        if (lifeSprite == null || scoreText == null) return;
        float x = 60 + scoreText.GetPreferredValues(scoreText.text).x + 36;
        Vector2 size = lifeSprite.rect.size * 3f;
        for (int i = 0; i < rattleIcons.Count; i++)
            ((RectTransform)rattleIcons[i].transform).anchoredPosition = new Vector2(x + i * (size.x + 12), -27);
    }

    void ShowEvent(string text)
    {
        eventText.text = text;
        eventTimer = 2f;
    }
}
