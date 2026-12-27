using UnityEngine;

// Plays the turtle's sprite animations without an Animator:
//  - idle swim loop, with a random blink now and then
//  - flap (called by TurtleController when Space is pressed), then back to idle
//  - tuck (called on game over), holds the last frame
// Drag the 4 sliced turtle sheets into the slots; the frames fill in automatically.
public class TurtleAnimator : MonoBehaviour
{
    [Header("Sheets (drag the sliced sheet files here)")]
    public Texture2D idleSheet;
    public Texture2D flapSheet;
    public Texture2D tuckSheet;
    public Texture2D blinkSheet;

    [Header("Frames (filled automatically)")]
    public Sprite[] idle;
    public Sprite[] flap;
    public Sprite[] tuck;
    public Sprite[] blink;

    [Header("Speed")]
    public float idleFps = 7f;
    public float flapFps = 16f;
    public float tuckFps = 10f;

    [Header("Blink")]
    public float blinkMinWait = 2.5f;
    public float blinkMaxWait = 5f;
    public float blinkLength = 0.12f;

    private enum Mode { Idle, Flap, Tuck }
    private Mode mode = Mode.Idle;
    private float modeTime;
    private float blinkTimer;
    private SpriteRenderer sr;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        blinkTimer = Random.Range(blinkMinWait, blinkMaxWait);
    }

    public void PlayFlap()
    {
        if (mode == Mode.Tuck) return;
        mode = Mode.Flap;
        modeTime = 0f;
    }

    public void PlayTuck()
    {
        mode = Mode.Tuck;
        modeTime = 0f;
    }

    // back to the swim loop (used when the turtle respawns after losing a life)
    public void PlayIdle()
    {
        mode = Mode.Idle;
        modeTime = 0f;
    }

    void Update()
    {
        modeTime += Time.deltaTime;

        if (mode == Mode.Flap)
        {
            int f = (int)(modeTime * flapFps);
            if (f < flap.Length)
            {
                sr.sprite = flap[f];
                return;
            }
            mode = Mode.Idle;          // flap finished, back to swimming
            modeTime = 0f;
        }

        if (mode == Mode.Tuck)
        {
            sr.sprite = tuck[Mathf.Min((int)(modeTime * tuckFps), tuck.Length - 1)];
            return;
        }

        // Idle, with a blink every few seconds
        blinkTimer -= Time.deltaTime;
        if (blinkTimer < 0f && blink.Length > 0)
        {
            sr.sprite = blink[0];
            if (blinkTimer < -blinkLength)
                blinkTimer = Random.Range(blinkMinWait, blinkMaxWait);
            return;
        }
        if (idle.Length > 0)
            sr.sprite = idle[(int)(modeTime * idleFps) % idle.Length];
    }

#if UNITY_EDITOR
    // Editor only: fill the frame lists from the sheets, in _0, _1, _2 ... order
    void OnValidate()
    {
        idle = FramesFrom(idleSheet);
        flap = FramesFrom(flapSheet);
        tuck = FramesFrom(tuckSheet);
        blink = FramesFrom(blinkSheet);
    }

    static Sprite[] FramesFrom(Texture2D sheet)
    {
        if (sheet == null) return new Sprite[0];
        string path = UnityEditor.AssetDatabase.GetAssetPath(sheet);
        var list = new System.Collections.Generic.List<Sprite>();
        foreach (Object o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite sp) list.Add(sp);
        list.Sort((a, b) => SliceIndex(a).CompareTo(SliceIndex(b)));
        return list.ToArray();
    }

    static int SliceIndex(Sprite s)
    {
        int i = s.name.LastIndexOf('_');
        int n;
        return (i >= 0 && int.TryParse(s.name.Substring(i + 1), out n)) ? n : 0;
    }
#endif
}
