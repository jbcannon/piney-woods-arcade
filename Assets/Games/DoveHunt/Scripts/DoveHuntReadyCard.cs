using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Ready card shown at the start of every Dove Hunt round (same idea as Turtle Drift's):
//   one "Field Note" (a fact with a picture) + the goal + controls + PRESS SPACE OR CLICK TO START.
// The game is paused (Time.timeScale = 0) until then, so the clock, doves and music all wait.
// Field Notes take turns, so each round shows the next one. Arrows (or Left/Right keys) flip through them.
// The click or Space that starts the round does not also fire the gun (see StartedThisFrame).
public class DoveHuntReadyCard : MonoBehaviour
{
    [System.Serializable]
    public class FieldNote
    {
        public string title;
        [TextArea(2, 5)] public string text;
    }

    [Header("Look")]
    public Color cardColor = new Color32(42, 30, 22, 240);         // dark bark
    public Color borderColor = new Color32(223, 178, 78, 255);     // straw gold
    public TMP_FontAsset font;               // empty = use the first TMP font on this Canvas
    public Color dimColor = new Color(0.05f, 0.03f, 0.02f, 0.55f);
    public Color headingColor = new Color32(243, 212, 122, 255);   // cream gold
    public Color textColor = new Color32(255, 248, 230, 255);
    public Color noteColor = new Color32(168, 196, 140, 255);      // sage
    public Color stripColor = new Color32(24, 16, 10, 220);        // darker bar behind the controls
    public float borderWidth = 12f;

    [Header("How to play")]
    public string goal = "BAG {BAG} DOVES BEFORE THE CLOCK OR YOUR SHELLS RUN OUT";   // {BAG} = HUDManager bag limit
    public string controls = "A/D MOVE   SHIFT RUN   MOUSE AIM\nCLICK OR SPACE SHOOT   R RELOAD   E PICK UP SHELLS";

    [Header("Field Notes (one per round, in order)")]
    public Sprite[] pictures;                // matched to the notes by position; empty = no picture
    // Two on biology, three on hunting, one on land management (fire note parked, see TODO.md). The sources for each are named in
    // the comment above it (links in the chat log / TODO.md).
    public FieldNote[] notes =
    {
        // Audubon field guide (mourning dove); Columbidae = pigeons and doves
        new FieldNote { title = "DOVE OR PIGEON?",
            text = "Doves and pigeons belong to the same bird family. Male mourning doves have a blue-gray cap and a rosy chest. Females are browner." },
        // Audubon field guide; National Geographic; Montana FWP
        new FieldNote { title = "SIX FAMILIES PER YEAR",
            text = "In warm places a dove pair can raise up to six broods per year, more than any other native bird." },
        // USFWS Mourning Dove Population Status 2026; USFWS banding story; Wisconsin DNR
        new FieldNote { title = "HUNTERS HELP SCIENCE",
            text = "Biologists band tens of thousands of doves every summer. Bands that hunters report at reportband.gov show how many doves survive, which helps set safe hunting limits." },
        // 50 CFR 20.21(b) (Cornell LII); FDR Proclamation 2116 (1935, UCSB Presidency Project); USFWS 1935 news release
        new FieldNote { title = "THREE SHELLS",
            text = "When duck numbers crashed in 1935, the federal government limited bird hunters to three shells in the gun. Dove and duck hunters still follow that rule." },
        // Georgia DNR dove season news release; Georgia DNR + Georgia.gov hunter education pages
        new FieldNote { title = "DOVE SEASON",
            text = "Georgia's dove season opens in early September. Hunters may take 15 doves per day, and most must pass hunter education first." },
        // Missouri Extension; Missouri Dept. of Conservation; USDA NRCS
        new FieldNote { title = "LIFE ON THE EDGE",
            text = "Weedy field edges are full of seeds and bugs. Doves and quail feed there, and rabbits, songbirds and pollinators live there too." },
    };

    [Header("Gun choice (Up/Down or click the triangles)")]
    public Gun[] guns =
    {
        new Gun { name = "12 GAUGE", level = "EASY",   spread = 7f, pellets = 9, scoreBonus = 1f },   // bigger load, wider pattern
        new Gun { name = "20 GAUGE", level = "MEDIUM", spread = 5f, pellets = 7, scoreBonus = 1.3f },   // lighter, tighter
    };
    [System.Serializable]
    public class Gun { public string name, level; public float spread; public int pellets; public float scoreBonus = 1f; }

    // The gun picked for this round (the score manager and tally read these)
    public static string GunName { get; private set; } = "12 GAUGE";
    public static float GunBonus { get; private set; } = 1f;
    static int gunChoice = 0;                // remembered across restarts
    TMP_Text gunText;

    static int nextNote = -1;                // remembered across restarts
    static int startedFrame = -1;
    int current;
    GameObject root;
    TMP_Text titleText, bodyText;
    Image picImg;
    static readonly System.Collections.Generic.List<RectTransform> arrows = new System.Collections.Generic.List<RectTransform>();

    public static bool Showing { get; private set; }

    // True on the frame the card was closed, so that click/Space doesn't also fire the gun
    public static bool StartedThisFrame => Time.frameCount == startedFrame;

    void Start()
    {
        if (notes == null || notes.Length == 0) return;
        if (nextNote < 0) nextNote = Random.Range(0, notes.Length);
        current = nextNote % notes.Length;

        if (font == null)
        {
            var any = GetComponentInChildren<TMP_Text>(true);
            if (any != null) font = any.font;
        }

        Build();
        ShowNote(current);
        ShowGun(false);
        Showing = true;
        Time.timeScale = 0f;                 // freeze the round until Space or a click
    }

    void Update()
    {
        if (root == null) return;

        if (Input.GetKeyDown(KeyCode.LeftArrow)) Flip(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow)) Flip(1);
        if (Input.GetKeyDown(KeyCode.UpArrow)) ChangeGun(-1);
        if (Input.GetKeyDown(KeyCode.DownArrow)) ChangeGun(1);

        bool click = Input.GetMouseButtonDown(0) && !OverArrow(Input.mousePosition);
        if (Input.GetKeyDown(KeyCode.Space) || click)
        {
            nextNote = (current + 1) % notes.Length;   // next round starts on the following note
            startedFrame = Time.frameCount;
            Showing = false;
            Time.timeScale = 1f;
            Destroy(root);
            root = null;
        }
    }

    public static bool OverArrow(Vector2 screenPos)
    {
        foreach (var rt in arrows)
            if (rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null))
                return true;
        return false;
    }

    void Flip(int dir)
    {
        current = (current + dir + notes.Length) % notes.Length;
        ShowNote(current);
    }

    void ChangeGun(int dir)
    {
        if (guns == null || guns.Length == 0) return;
        gunChoice = (gunChoice + dir + guns.Length) % guns.Length;
        ShowGun(true);
    }

    // Shows the chosen gun and sets the shotgun's spread and pellet count. Pump sound on a change.
    void ShowGun(bool sound)
    {
        if (guns == null || guns.Length == 0) return;
        Gun g = guns[gunChoice % guns.Length];
        GunName = g.name;
        GunBonus = g.scoreBonus;
        if (gunText != null) gunText.text = g.name + "  (" + g.level + ")";   // the score bonus stays a surprise for the tally
        var gun = FindFirstObjectByType<GunController>();
        if (gun != null) { gun.spreadAngle = g.spread; gun.pelletCount = g.pellets; }
        if (sound) DoveHuntAudio.Instance?.Pump();
    }

    void ShowNote(int i)
    {
        titleText.text = notes[i].title;
        bodyText.text = notes[i].text;
        Sprite pic = pictures != null && pictures.Length > 0 ? pictures[i % pictures.Length] : null;
        picImg.sprite = pic;
        picImg.enabled = pic != null;
    }

    void OnDestroy()
    {
        Showing = false;
        Time.timeScale = 1f;                 // never leave the game frozen when the scene changes
    }

    // ---------- building the UI ----------
    // Layout (canvas units, 1920x1080 reference): FIELD NOTE + title on top, picture left,
    // fact right, dark strip at the bottom with the goal, controls and PRESS TO START.
    const float W = 1500f, H = 940f, PIC = 392f, PAD = 90f;   // PIC = 4 canvas units per art pixel (98 px pictures)

    void Build()
    {
        root = MakeRect("ReadyCard", transform, Vector2.zero, Vector2.zero);
        Stretch((RectTransform)root.transform);
        root.AddComponent<Image>().color = dimColor;
        root.transform.SetAsLastSibling();
        arrows.Clear();

        GameObject border = MakeRect("CardBorder", root.transform, Vector2.zero,
                                     new Vector2(W + 2 * borderWidth, H + 2 * borderWidth));
        border.AddComponent<Image>().color = borderColor;
        GameObject card = MakeRect("Card", border.transform, Vector2.zero, new Vector2(W, H));
        card.AddComponent<Image>().color = cardColor;

        float top = H / 2f;
        MakeText(card.transform, "FIELD NOTE", 24, noteColor, new Vector2(0, top - 70), new Vector2(W - 2 * PAD, 40));
        titleText = MakeText(card.transform, "", 40, headingColor, new Vector2(0, top - 130), new Vector2(W - 2 * PAD, 60));

        // picture (left), pixel art scaled up crisp
        float rowY = top - 180f - PIC / 2f;
        float picX = -W / 2f + PAD + PIC / 2f;
        GameObject pic = MakeRect("Picture", card.transform, new Vector2(picX, rowY), new Vector2(PIC, PIC));
        picImg = pic.AddComponent<Image>();
        picImg.preserveAspect = true;
        picImg.raycastTarget = false;

        // fact text (right)
        float textLeft = picX + PIC / 2f + 60f;
        float textWidth = W / 2f - PAD - textLeft;
        bodyText = MakeText(card.transform, "", 32, textColor,
                            new Vector2(textLeft + textWidth / 2f, rowY), new Vector2(textWidth, PIC + 20f));
        bodyText.alignment = TextAlignmentOptions.Left;
        bodyText.lineSpacing = 25f;

        // goal + controls strip (bottom)
        float stripH = 270f;
        float stripY = -H / 2f + 45f + stripH / 2f;
        GameObject strip = MakeRect("ControlsStrip", card.transform, new Vector2(0, stripY), new Vector2(W - 2 * 60f, stripH));
        var stripImg = strip.AddComponent<Image>();
        stripImg.color = stripColor;
        stripImg.raycastTarget = false;
        string bag = HUDManager.Instance != null ? HUDManager.Instance.bagLimit.ToString() : "15";
        // gun choice: up triangle, gun name, down triangle
        gunText = MakeText(strip.transform, "", 32, headingColor, new Vector2(0, 97), new Vector2(760f, 44));
        if (guns != null && guns.Length > 1)
        {
            MakeArrow(strip.transform, new Vector2(-420f, 99), -1, () => ChangeGun(-1), 3f, -90f);   // points up
            MakeArrow(strip.transform, new Vector2(420f, 95), 1, () => ChangeGun(1), 3f, -90f);      // points down
        }
        MakeText(strip.transform, goal.Replace("{BAG}", bag), 24, noteColor, new Vector2(0, 47), new Vector2(W - 160f, 40));
        MakeText(strip.transform, controls, 24, textColor, new Vector2(0, -8), new Vector2(W - 160f, 70));
        MakeText(strip.transform, "PRESS SPACE OR CLICK TO START", 32, headingColor, new Vector2(0, -95), new Vector2(W - 160f, 50));

        if (notes.Length > 1)
        {
            float arrowX = W / 2f + borderWidth + 70f;
            MakeArrow(root.transform, new Vector2(-arrowX, rowY), -1, () => Flip(-1), 6f, 0f);
            MakeArrow(root.transform, new Vector2(arrowX, rowY), 1, () => Flip(1), 6f, 0f);
        }
    }

    // A pixel triangle button. dir: +1 points right, -1 left; rotate -90 turns left->up and right->down.
    void MakeArrow(Transform parent, Vector2 pos, int dir, System.Action onClick, float pxSize, float rotate)
    {
        const int w = 8, h = 15;                       // art pixels
        var tex = new Texture2D(w, h) { filterMode = FilterMode.Point };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int fromTip = dir > 0 ? (w - 1 - x) : x;
                bool on = Mathf.Abs(y - h / 2) <= fromTip;
                tex.SetPixel(x, y, on ? Color.white : Color.clear);
            }
        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);

        var go = MakeRect(dir > 0 ? "NextArrow" : "PrevArrow", parent, pos, new Vector2(w * pxSize, h * pxSize));
        go.transform.localRotation = Quaternion.Euler(0f, 0f, rotate);
        arrows.Add((RectTransform)go.transform);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = borderColor;

        var btn = go.AddComponent<Button>();
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        var c = btn.colors;
        c.normalColor = new Color(0.75f, 0.75f, 0.75f);
        c.highlightedColor = Color.white;
        c.pressedColor = new Color(0.55f, 0.55f, 0.55f);
        c.selectedColor = c.normalColor;
        btn.colors = c;
        btn.onClick.AddListener(() =>
        {
            onClick();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        });
    }

    GameObject MakeRect(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return go;
    }

    void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    TextMeshProUGUI MakeText(Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box)
    {
        var go = MakeRect("Text", parent, pos, box);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }
}
