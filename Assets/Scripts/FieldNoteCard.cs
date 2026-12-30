using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One card for every game, in two modes:
//   READY  (start of a run): how to play + one Field Note + PRESS SPACE TO START.
//   PAUSED (Esc or P any time): the same controls reminder, and Left/Right flips through
//          every Field Note. Esc or P keeps playing, Q goes to the main menu.
// It builds its own screen-space canvas, so it only needs to sit on any GameObject in the scene.
// While the card is open the game is frozen (Time.timeScale = 0). Game scripts should skip
// their input while FieldNoteCard.IsOpen is true.
public class FieldNoteCard : MonoBehaviour
{
    [System.Serializable]
    public class FieldNote
    {
        public string title;
        [TextArea(2, 4)] public string text;
        public Sprite image;                 // empty = grey placeholder box
    }

    [Header("This game")]
    public string gameTitle = "GAME";
    [TextArea(2, 4)] public string controls = "ARROWS OR WASD: MOVE";
    public bool showOnStart = true;          // false = the game calls ShowReady() itself
    public bool pauseAllowed = true;         // a game can turn this off (for example on its game over screen)

    public bool clickStarts = false;         // true = a click or screen tap also starts the run

    [Header("Choice on the ready card (optional, like Dove Hunt's gun)")]
    public string[] choices;                 // empty = no choice. Up/Down or the small triangles change it
    public int choice;
    public System.Action<int> onChoice;      // called with the new choice when the player changes it

    [Header("Field Notes")]
    public FieldNote[] notes;

    [Header("Look")]
    public TMP_FontAsset font;               // empty = the first TMP font found in the scene
    public Color cardColor = new Color32(30, 22, 16, 245);
    public Color borderColor = new Color32(196, 164, 112, 255);
    public Color dimColor = new Color(0f, 0f, 0f, 0.6f);
    public Color headingColor = new Color32(243, 212, 122, 255);
    public Color textColor = new Color32(255, 248, 230, 255);
    public Color noteColor = new Color32(168, 196, 140, 255);
    public Color stripColor = new Color32(12, 8, 6, 230);
    [Tooltip("Screen size of one picture pixel, in canvas units. Keep it the same in every game so all field note art matches.")]
    public int pixelScale = 4;

    // True while a card (ready or paused) is showing.
    public static bool IsOpen { get; private set; }
    // The frame the ready card closed, so the game can start on that press.
    public static int ClosedFrame { get; private set; } = -1;

    enum Mode { Closed, Ready, Paused }
    Mode mode = Mode.Closed;

    int openedFrame = -1;
    static int nextNote = -1;                // remembered across runs and restarts
    int current;
    Canvas canvas;
    GameObject root;
    TMP_Text headText, titleText, bodyText, artText, countText, promptText, controlsText, soundText, creditText;
    [Header("Credit (pause card only)")]
    public string credit = "BY JBCANNON - LANDSCAPEECOLOGY.ORG";
    public string creditUrl = "https://landscapeecology.org";
    Image picImg;
    RectTransform picRt;
    GameObject choiceRow;
    TMP_Text choiceText;
    readonly System.Collections.Generic.List<RectTransform> arrows = new System.Collections.Generic.List<RectTransform>();

    void Start()
    {
        if (font == null)
        {
            var any = FindFirstObjectByType<TextMeshProUGUI>(FindObjectsInactive.Include);
            if (any != null) font = any.font;
        }
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Build();
        root.SetActive(false);
        if (showOnStart) ShowReady();
    }

    // ---------- opening and closing ----------

    public void ShowReady()
    {
        if (root == null) return;            // not built yet: Start will open it
        if (HasNotes)
        {
            if (nextNote < 0) nextNote = Random.Range(0, notes.Length);
            current = nextNote % notes.Length;
        }
        Open(Mode.Ready);
    }

    // Ready card showing a chosen note (Pocket Gopher: a new note every 2 levels).
    // Safe to call before Start: the card opens on that note once it is built.
    public void ShowReady(int note)
    {
        nextNote = note;
        ShowReady();
    }

    public void ShowPause() { Open(Mode.Paused); }

    void Open(Mode m)
    {
        mode = m;
        openedFrame = Time.frameCount;
        IsOpen = true;
        Time.timeScale = 0f;
        // pausing freezes the game's sound effects, but the music (MusicManager) keeps playing
        if (MusicManager.instance != null)
            foreach (AudioSource src in MusicManager.instance.GetComponents<AudioSource>())
                src.ignoreListenerPause = true;
        AudioListener.pause = m == Mode.Paused;
        headText.text = m == Mode.Paused ? "PAUSED" : gameTitle;
        controlsText.text = controls;        // a game may change it between levels
        promptText.text = m == Mode.Paused
            ? "ESC OR P: PLAY   Q: MENU   M: MUSIC   N: SOUND"
            : clickStarts ? "PRESS SPACE OR CLICK TO START" : "PRESS SPACE TO START";
        if (choiceRow != null) choiceRow.SetActive(m == Mode.Ready);
        creditText.gameObject.SetActive(m == Mode.Paused && !string.IsNullOrEmpty(credit));
        root.SetActive(true);
        ShowNote(current);
        ShowSound();
    }

    void Close()
    {
        if (mode == Mode.Ready)
        {
            if (HasNotes) nextNote = (current + 1) % notes.Length;   // next run shows the following note
            ClosedFrame = Time.frameCount;
        }
        mode = Mode.Closed;
        IsOpen = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        root.SetActive(false);
    }

    void Update()
    {
        if (mode == Mode.Closed)
        {
            if (pauseAllowed && GameKeys.Pressed(GameKeys.Pause)) ShowPause();
            return;
        }
        if (Time.frameCount == openedFrame) return;   // the key that opened the card doesn't also close it

        ShowSound();                         // M / N are handled by MusicManager; show their state here
        if (GameKeys.Pressed(GameKeys.Left)) Flip(-1);
        if (GameKeys.Pressed(GameKeys.Right)) Flip(1);

        if (mode == Mode.Ready)
        {
            if (GameKeys.Pressed(GameKeys.Up)) ChangeChoice(-1);
            if (GameKeys.Pressed(GameKeys.Down)) ChangeChoice(1);
            bool click = clickStarts && Input.GetMouseButtonDown(0) && !OverArrow(Input.mousePosition);
            if (GameKeys.Pressed(GameKeys.PlayAgain) || click) Close();
        }
        else
        {
            if (GameKeys.Pressed(GameKeys.Pause)) Close();
            else if (GameKeys.Pressed(GameKeys.Quit)) { Close(); SceneManager.LoadScene("MainMenu"); }
        }
    }

    void OnDestroy()
    {
        // never leave the next scene frozen or silent
        IsOpen = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void ShowSound()
    {
        soundText.text = "M: MUSIC " + (AudioPrefs.MusicMuted ? "OFF" : "ON") +
                         "     N: SOUND " + (AudioPrefs.SfxMuted ? "OFF" : "ON");
    }

    bool HasNotes => notes != null && notes.Length > 0;

    void Flip(int dir)
    {
        if (!HasNotes) return;
        current = (current + dir + notes.Length) % notes.Length;
        ShowNote(current);
    }

    bool HasChoices => choices != null && choices.Length > 0;

    void ChangeChoice(int dir)
    {
        if (!HasChoices) return;
        choice = (choice + dir + choices.Length) % choices.Length;
        choiceText.text = choices[choice];
        onChoice?.Invoke(choice);
    }

    // True if a click landed on one of the triangles (so it doesn't also start the run).
    bool OverArrow(Vector2 screenPos)
    {
        foreach (RectTransform rt in arrows)
            if (rt.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null))
                return true;
        return false;
    }

    void ShowNote(int i)
    {
        if (!HasNotes) return;
        FieldNote note = notes[i];
        titleText.text = note.title;
        bodyText.text = note.text;
        countText.text = (i + 1) + "/" + notes.Length;
        picImg.sprite = note.image;
        picImg.color = note.image != null ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.6f);
        artText.enabled = note.image == null;

        // every picture pixel shows at the same size (pixelScale), shrinking only if it won't fit the box
        Vector2 size = new Vector2(PIC_W, PIC_H);
        if (note.image != null)
        {
            Rect r = note.image.rect;
            int fit = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(PIC_W / r.width, PIC_H / r.height)));
            int k = Mathf.Min(pixelScale, fit);
            size = new Vector2(r.width * k, r.height * k);
        }
        picRt.sizeDelta = size;
    }

    // ---------- building the UI ----------

    // Layout (canvas units, 1920x1080 reference):
    //   game title (or PAUSED), FIELD NOTE label and note title across the top
    //   picture on the left, fact text on the right, note count and arrows under them
    //   dark strip at the bottom: controls + PRESS SPACE TO START (or the pause keys)
    const float W = 1560f, H = 900f, PIC_W = 500f, PIC_H = 400f, PAD = 80f, BORDER = 12f;

    void Build()
    {
        var cgo = new GameObject("FieldNoteCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;           // above every game HUD
        var scaler = cgo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // dim layer over the whole screen
        root = MakeRect("FieldNoteCard", cgo.transform, Vector2.zero, Vector2.zero);
        var rrt = (RectTransform)root.transform;
        rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
        rrt.offsetMin = rrt.offsetMax = Vector2.zero;
        root.AddComponent<Image>().color = dimColor;

        GameObject border = MakeRect("CardBorder", root.transform, Vector2.zero, new Vector2(W + 2 * BORDER, H + 2 * BORDER));
        border.AddComponent<Image>().color = borderColor;
        GameObject card = MakeRect("Card", border.transform, Vector2.zero, new Vector2(W, H));
        card.AddComponent<Image>().color = cardColor;

        float top = H / 2f;
        headText = MakeText(card.transform, "", 52, headingColor, new Vector2(0, top - 70), new Vector2(W - 2 * PAD, 70));
        MakeText(card.transform, "FIELD NOTE", 24, noteColor, new Vector2(0, top - 140), new Vector2(W - 2 * PAD, 36));
        titleText = MakeText(card.transform, "", 36, textColor, new Vector2(0, top - 190), new Vector2(W - 2 * PAD, 50));

        // picture (left)
        float rowY = top - 240f - PIC_H / 2f;
        float picX = -W / 2f + PAD + PIC_W / 2f;
        GameObject pic = MakeRect("Picture", card.transform, new Vector2(picX, rowY), new Vector2(PIC_W, PIC_H));
        picRt = (RectTransform)pic.transform;
        picImg = pic.AddComponent<Image>();
        picImg.raycastTarget = false;
        artText = MakeText(pic.transform, "ART", 32, Color.white, Vector2.zero, new Vector2(PIC_W, PIC_H));

        // fact text (right)
        float textLeft = picX + PIC_W / 2f + 60f;
        float textWidth = W / 2f - PAD - textLeft;
        bodyText = MakeText(card.transform, "", 30, textColor,
                            new Vector2(textLeft + textWidth / 2f, rowY), new Vector2(textWidth, PIC_H));
        bodyText.alignment = TextAlignmentOptions.Left;
        bodyText.lineSpacing = 25f;

        // note count with flip arrows on each side, under the picture
        float countY = rowY - PIC_H / 2f - 24f;
        countText = MakeText(card.transform, "", 24, noteColor, new Vector2(picX, countY), new Vector2(200, 40));
        MakeArrow(card.transform, new Vector2(picX - 150f, countY), -1, () => Flip(-1));
        MakeArrow(card.transform, new Vector2(picX + 150f, countY), 1, () => Flip(1));

        // optional choice with up / down triangles, under the fact text
        if (HasChoices)
        {
            choice = Mathf.Clamp(choice, 0, choices.Length - 1);
            choiceRow = MakeRect("Choice", card.transform, new Vector2(textLeft + textWidth / 2f, countY), new Vector2(textWidth, 40));
            choiceText = MakeText(choiceRow.transform, choices[choice], 28, headingColor, Vector2.zero, new Vector2(textWidth - 160f, 40));
            MakeArrow(choiceRow.transform, new Vector2(-300f, 0), -1, () => ChangeChoice(-1), -90f);   // points up
            MakeArrow(choiceRow.transform, new Vector2(300f, 0), 1, () => ChangeChoice(1), -90f);      // points down
        }

        // controls strip (bottom)
        float stripH = 150f;
        float stripY = -H / 2f + 56f + stripH / 2f;
        GameObject strip = MakeRect("ControlsStrip", card.transform, new Vector2(0, stripY), new Vector2(W - 2 * 50f, stripH));
        var stripImg = strip.AddComponent<Image>();
        stripImg.color = stripColor;
        stripImg.raycastTarget = false;
        controlsText = MakeText(strip.transform, controls, 24, textColor, new Vector2(0, 30), new Vector2(W - 160f, 70));
        controlsText.lineSpacing = 20f;
        promptText = MakeText(strip.transform, "", 32, headingColor, new Vector2(0, -40), new Vector2(W - 160f, 50));

        // music / sound mute state on one line along the bottom edge (same in every game)
        soundText = MakeText(card.transform, "", 18, noteColor, new Vector2(0, -H / 2f + 28f), new Vector2(W - 160f, 30));
        soundText.textWrappingMode = TextWrappingModes.NoWrap;

        // author credit under the card, on the pause card only (click opens the website)
        var faded = new Color(1f, 1f, 1f, 0.5f);
        creditText = MakeText(root.transform, credit, 18, faded, new Vector2(0, -H / 2f - BORDER - 36f), new Vector2(W, 30));
        creditText.textWrappingMode = TextWrappingModes.NoWrap;
        creditText.raycastTarget = true;
        creditText.gameObject.AddComponent<CreditLink>().Setup(creditText, creditUrl, faded);
    }

    // Pixel triangle button. dir = -1 points left, 1 points right. Turned -90: left becomes up, right becomes down.
    void MakeArrow(Transform parent, Vector2 pos, int dir, System.Action onClick, float turn = 0f)
    {
        const int w = 8, h = 15;             // art pixels
        var tex = new Texture2D(w, h) { filterMode = FilterMode.Point };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int fromTip = dir > 0 ? (w - 1 - x) : x;   // 0 at the point
                tex.SetPixel(x, y, Mathf.Abs(y - h / 2) <= fromTip ? Color.white : Color.clear);
            }
        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);

        var go = MakeRect(dir > 0 ? "NextArrow" : "PrevArrow", parent, pos, new Vector2(w * 4f, h * 4f));
        go.transform.localRotation = Quaternion.Euler(0f, 0f, turn);
        arrows.Add((RectTransform)go.transform);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = borderColor;
        var btn = go.AddComponent<Button>();
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        btn.onClick.AddListener(() =>
        {
            onClick();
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

    TextMeshProUGUI MakeText(Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box)
    {
        var go = MakeRect("Text", parent, pos, box);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }
}
