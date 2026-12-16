using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Ready card shown at the start of every Turtle Drift run:
//   how to play + one "Field Note" (a fun fact with a picture) + PRESS SPACE TO START.
// The game is paused (Time.timeScale = 0) until Space is pressed.
// That same Space press also gives the turtle its first swim.
// Field Notes take turns, so each run shows the next one.
// Triangle buttons on each side (or the Left/Right arrow keys) flip through the notes.
public class TurtleReadyCard : MonoBehaviour
{
    [System.Serializable]
    public class FieldNote
    {
        public string title;
        [TextArea(2, 4)] public string text;
        public Sprite image;                 // empty = grey placeholder box
    }

    [Header("Look")]
    public Color cardColor = new Color32(14, 34, 64, 240);         // deep river blue
    public Color borderColor = new Color32(120, 196, 200, 255);    // pale teal edge
    public float borderWidth = 12f;
    public TMP_FontAsset font;               // empty = use the first TMP font on this Canvas
    public Color dimColor = new Color(0f, 0.05f, 0.12f, 0.55f);
    public Color headingColor = new Color32(243, 212, 122, 255);   // cream gold
    public Color textColor = new Color32(255, 248, 230, 255);
    public Color noteColor = new Color32(168, 196, 140, 255);      // sage
    public Color stripColor = new Color32(6, 18, 36, 220);         // darker bar behind the controls

    [Header("Controls strip")]
    public string controls = "SPACE OR TAP: SWIM    DODGE KELP    STAY IN BOUNDS";

    [Header("Field Notes (one per run, in order)")]
    public FieldNote[] notes =
    {
        new FieldNote { title = "BARBOUR'S MAP TURTLE",
            text = "Females grow more than twice as long as males. Their huge heads and jaws crush snails and mussels, shells and all." },
        new FieldNote { title = "SHOAL BASS",
            text = "Found only in the Apalachicola, Chattahoochee and Flint rivers. It lives in fast, rocky shoals, and the Flint is its stronghold." },
        new FieldNote { title = "RARE MUSSELS",
            text = "Flint River mussels include the endangered Gulf moccasinshell, oval pigtoe and shinyrayed pocketbook, and the threatened purple bankclimber." },
        new FieldNote { title = "BLUE HOLES",
            text = "Blue holes are springs where cool, clear groundwater from the Floridan aquifer wells up into the river. On hot summer days, striped bass crowd into them to stay cool." },
        new FieldNote { title = "GONE FISHING",
            text = "A mother mussel waves a fleshy lure that looks like a minnow. When a bass bites, it gets a mouthful of baby mussels. They cling to its gills for a few weeks, then drop off somewhere new." },
    };

    static int nextNote = -1;                // remembered across restarts
    int current;
    GameObject root;
    TMP_Text titleText, bodyText, artText;
    Image picImg;
    static readonly System.Collections.Generic.List<RectTransform> arrows = new System.Collections.Generic.List<RectTransform>();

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
        Time.timeScale = 0f;                 // freeze the game until Space
    }

    void Update()
    {
        if (root == null) return;

        if (Input.GetKeyDown(KeyCode.LeftArrow)) Flip(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow)) Flip(1);

        // Space, a mouse click or a screen tap starts (but not a tap on a flip arrow)
        bool tap = Input.GetMouseButtonDown(0) && !OverArrow(Input.mousePosition);
        if (Input.GetKeyDown(KeyCode.Space) || tap)
        {
            nextNote = (current + 1) % notes.Length;   // next run starts on the following note
            Time.timeScale = 1f;
            Destroy(root);
            root = null;
        }
    }

    // true if the click/tap landed on one of the flip arrows
    // (static so the turtle can ignore arrow taps too)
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

    void ShowNote(int i)
    {
        FieldNote note = notes[i];
        titleText.text = note.title;
        bodyText.text = note.text;
        picImg.sprite = note.image;
        picImg.color = note.image != null ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.6f);
        artText.enabled = note.image == null;
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;                 // never leave the game frozen when the scene changes
    }

    // ---------- building the UI ----------

    // Layout (canvas units, 1920x1080 reference):
    //   FIELD NOTE label + title across the top
    //   big picture on the left, fact text on the right
    //   dark strip at the bottom: controls + PRESS SPACE TO START
    const float W = 1500f, H = 840f, PIC = 400f, PAD = 90f;

    void Build()
    {
        // dim layer over the whole screen
        root = MakeRect("ReadyCard", transform, Vector2.zero, Vector2.zero);
        Stretch((RectTransform)root.transform);
        root.AddComponent<Image>().color = dimColor;
        root.transform.SetAsLastSibling();
        arrows.Clear();

        // card: teal border panel with a deep blue panel inside
        GameObject border = MakeRect("CardBorder", root.transform, Vector2.zero,
                                     new Vector2(W + 2 * borderWidth, H + 2 * borderWidth));
        border.AddComponent<Image>().color = borderColor;
        GameObject card = MakeRect("Card", border.transform, Vector2.zero, new Vector2(W, H));
        card.AddComponent<Image>().color = cardColor;

        float top = H / 2f;

        // heading
        MakeText(card.transform, "FIELD NOTE", 26, noteColor, new Vector2(0, top - 70), new Vector2(W - 2 * PAD, 40));
        titleText = MakeText(card.transform, "", 44, headingColor, new Vector2(0, top - 130), new Vector2(W - 2 * PAD, 60));

        // picture (left)
        float rowY = top - 175f - PIC / 2f;
        float picX = -W / 2f + PAD + PIC / 2f;
        GameObject pic = MakeRect("Picture", card.transform, new Vector2(picX, rowY), new Vector2(PIC, PIC));
        picImg = pic.AddComponent<Image>();
        picImg.preserveAspect = true;
        artText = MakeText(pic.transform, "ART", 32, Color.white, Vector2.zero, new Vector2(PIC, PIC));

        // fact text (right)
        float textLeft = picX + PIC / 2f + 60f;
        float textWidth = W / 2f - PAD - textLeft;
        bodyText = MakeText(card.transform, "", 30, textColor,
                            new Vector2(textLeft + textWidth / 2f, rowY), new Vector2(textWidth, PIC));
        bodyText.alignment = TextAlignmentOptions.Left;
        bodyText.lineSpacing = 25f;

        // controls strip (bottom)
        float stripH = 150f;
        float stripY = -H / 2f + 45f + stripH / 2f;
        GameObject strip = MakeRect("ControlsStrip", card.transform, new Vector2(0, stripY), new Vector2(W - 2 * 60f, stripH));
        var stripImg = strip.AddComponent<Image>();
        stripImg.color = stripColor;
        stripImg.raycastTarget = false;
        MakeText(strip.transform, controls, 24, textColor, new Vector2(0, 32), new Vector2(W - 160f, 40));
        MakeText(strip.transform, "PRESS SPACE OR TAP TO START", 36, headingColor, new Vector2(0, -30), new Vector2(W - 160f, 50));

        // flip arrows just outside the card, level with the picture
        if (notes.Length > 1)
        {
            float arrowX = W / 2f + borderWidth + 70f;
            MakeArrow(root.transform, new Vector2(-arrowX, rowY), -1);
            MakeArrow(root.transform, new Vector2(arrowX, rowY), 1);
        }
    }

    // Pixel triangle button. dir = -1 points left, 1 points right.
    void MakeArrow(Transform parent, Vector2 pos, int dir)
    {
        const int w = 8, h = 15;                       // art pixels
        var tex = new Texture2D(w, h) { filterMode = FilterMode.Point };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int fromTip = dir > 0 ? (w - 1 - x) : x;   // 0 at the point
                bool on = Mathf.Abs(y - h / 2) <= fromTip;
                tex.SetPixel(x, y, on ? Color.white : Color.clear);
            }
        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);

        var go = MakeRect(dir > 0 ? "NextArrow" : "PrevArrow", parent, pos, new Vector2(w * 6f, h * 6f));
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
            Flip(dir);
            // drop focus so Space starts the game instead of "clicking" the arrow again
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
