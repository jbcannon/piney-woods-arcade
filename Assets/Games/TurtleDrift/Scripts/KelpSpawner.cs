using UnityEngine;

// Spawns kelp pairs:
//  - a bottom kelp anchored to the sea floor (random height = where the gap is)
//  - a tall kelp hanging down from the top, above the gap
// Each kelp is a random variant and sways (KelpSway).
// The pair is built in code, so no prefab is needed.
public class KelpSpawner : MonoBehaviour
{
    // One kelp sheet, sliced into 30 sprites (_0 to _29):
    // rows are heights (shortest first), columns are sway frames.
    [System.Serializable]
    public class KelpVariant
    {
        public Sprite[] sprites;
    }

    [Header("River Art")]
    [Tooltip("On: the spring river look (RiverArt.cs). Off: the old kelp sea.")]
    public bool riverArt = true;
    private RiverArt river;

    [Header("Kelp Art")]
    [Tooltip("Drag the 6 sliced kelp sheet files here. The frames below fill in automatically.")]
    public Texture2D[] kelpSheets;
    public KelpVariant[] variants;                  // filled from kelpSheets (one per sheet)
    public int framesPerRow = 6;
    public int[] rowHeightsPx = { 25, 50, 75, 100, 125 };
    public float pixelsPerUnit = 18f;
    public float swayFps = 6f;

    [Header("Layout")]
    public float gapSize = 4.3f;                    // space between bottom and top kelp (units)
    public int lowestRow = 0;                       // shortest bottom kelp allowed (0 = 25px)
    public int highestRow = 3;                      // tallest bottom kelp allowed (3 = 100px)
    public float colliderWidth = 0.9f;              // hit box width (units); art is about 3.6 wide
    public float tipForgiveness = 0.6f;             // hit box stops this far short of the leafy tip at the gap (units)
    public float spawnX = 11f;                      // just off the right edge
    public float kelpZ = -3f;

    [Header("Speed")]
    public float scrollSpeed = 3f;
    public float speedIncreaseRate = 0.1f;
    public float maxSpeed = 8f;
    public float spawnInterval;

    private float timer;
    private Camera cam;
    private System.Collections.Generic.List<KelpVariant> usable = new System.Collections.Generic.List<KelpVariant>();

    void Awake()
    {
        cam = Camera.main;
        if (riverArt) river = gameObject.AddComponent<RiverArt>();

        // Keep only variants that have all their frames, sorted _0, _1, _2 ...
        int needed = rowHeightsPx.Length * framesPerRow;
        for (int i = 0; i < variants.Length; i++)
        {
            KelpVariant v = variants[i];
            int count = v.sprites == null ? 0 : v.sprites.Length;
            if (count < needed)
            {
                Debug.LogWarning("KelpSpawner: Variants element " + i + " has " + count + " sprites, needs " + needed + ". Skipping it.");
                continue;
            }
            System.Array.Sort(v.sprites, (a, b) => SliceIndex(a).CompareTo(SliceIndex(b)));
            usable.Add(v);
        }
        if (usable.Count == 0 && !riverArt)
            Debug.LogError("KelpSpawner: no usable kelp. Drag the sliced kelp sheets into Kelp Sheets.");
    }

#if UNITY_EDITOR
    // Editor only: when kelp sheets are dragged in, fill Variants with their sliced sprites.
    void OnValidate()
    {
        if (kelpSheets == null) return;
        variants = new KelpVariant[kelpSheets.Length];
        for (int i = 0; i < kelpSheets.Length; i++)
        {
            variants[i] = new KelpVariant();
            if (kelpSheets[i] == null) continue;
            string path = UnityEditor.AssetDatabase.GetAssetPath(kelpSheets[i]);
            var list = new System.Collections.Generic.List<Sprite>();
            foreach (Object o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is Sprite sp) list.Add(sp);
            list.Sort((a, b) => SliceIndex(a).CompareTo(SliceIndex(b)));
            variants[i].sprites = list.ToArray();
        }
    }
#endif

    void Update()
    {
        scrollSpeed = Mathf.Min(scrollSpeed + speedIncreaseRate * Time.deltaTime, maxSpeed);
        spawnInterval = Mathf.Max(3.5f / (scrollSpeed / 3f), 1f);

        timer += Time.deltaTime;
        if (timer >= spawnInterval)
        {
            SpawnKelp();
            timer = 0f;
        }
    }

    void SpawnKelp()
    {
        if (river != null) { river.SpawnObstacles(spawnX, kelpZ); return; }
        if (usable.Count == 0) return;

        float floorY = cam.transform.position.y - cam.orthographicSize;
        float topY = cam.transform.position.y + cam.orthographicSize;

        // Pick how tall the bottom kelp is; that decides where the gap is
        int row = Random.Range(lowestRow, highestRow + 1);
        float bottomHeight = rowHeightsPx[row] / pixelsPerUnit;
        float gapTop = floorY + bottomHeight + gapSize;

        GameObject pair = new GameObject("KelpPair");
        pair.transform.position = new Vector3(spawnX, 0f, kelpZ);

        // Bottom kelp: base on the sea floor
        MakeKelp(pair.transform, "Kelp_Bottom", row, floorY, false);

        // Top kelp: tallest height, hanging down so its tip is at the top of the gap
        if (gapTop < topY)
        {
            int topRow = rowHeightsPx.Length - 1;
            float topHeight = rowHeightsPx[topRow] / pixelsPerUnit;
            MakeKelp(pair.transform, "Kelp_Top", topRow, gapTop + topHeight, true);
        }

        pair.AddComponent<KelpMover>();
    }

    void MakeKelp(Transform parent, string name, int row, float baseY, bool hanging)
    {
        KelpVariant v = usable[Random.Range(0, usable.Count)];

        GameObject kelp = new GameObject(name);
        kelp.transform.SetParent(parent, false);
        kelp.transform.localPosition = new Vector3(0f, baseY, 0f);
        // flipping upside down makes the kelp hang from its base
        kelp.transform.localScale = hanging ? new Vector3(1f, -1f, 1f) : Vector3.one;

        kelp.AddComponent<SpriteRenderer>();

        // this height's sway frames
        Sprite[] frames = new Sprite[framesPerRow];
        System.Array.Copy(v.sprites, row * framesPerRow, frames, 0, framesPerRow);
        kelp.AddComponent<KelpSway>().Setup(frames, swayFps);

        // hit box: starts at the base, stops a bit short of the tip (the end facing the gap),
        // so the turtle can brush through the wiggly leaves
        float height = rowHeightsPx[row] / pixelsPerUnit;
        float boxHeight = Mathf.Max(0.3f, height - tipForgiveness);
        BoxCollider2D box = kelp.AddComponent<BoxCollider2D>();
        box.size = new Vector2(colliderWidth, boxHeight);
        box.offset = new Vector2(0f, boxHeight / 2f);
    }

    // "kelp_v1_seateal_sheet_12" -> 12
    static int SliceIndex(Sprite s)
    {
        int i = s.name.LastIndexOf('_');
        int n;
        return (i >= 0 && int.TryParse(s.name.Substring(i + 1), out n)) ? n : 0;
    }
}
