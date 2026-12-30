using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The "+200" that floats up where something happened. Shared by every game (see STYLE_GUIDE.md).
//     ScoreToast.Points(200, transform.position);               // white "+200" (a loss is red: "-500")
//     ScoreToast.Special("CRUSH!", transform.position);         // gold words, one row above the points
//     ScoreToast.Label("ROOT TUBER", transform.position);      // white name of what it was, one row above
// Pops in, drifts up and fades. Toasts move out of each other's way and stay under the score strip.
// Uses the font given to ScoreStrip.Create, so there is nothing to set up.
public class ScoreToast : MonoBehaviour
{
    static readonly Color Gold = new Color32(255, 217, 51, 255);
    static readonly Color Loss = new Color32(255, 89, 77, 255);
    static readonly Color Outline = new Color32(30, 25, 40, 255);

    const float Life = 1.2f;                 // seconds on screen
    const float Rise = 90f;                  // how far it drifts up (canvas units, 6 = 1 art pixel)
    const float Above = 40f, Row = 50f;      // start this far above the spot; one row is this tall
    const float UnderStrip = 150f;           // never closer to the top of the screen than this

    static RectTransform canvas;
    static TMP_FontAsset font;
    static readonly List<ScoreToast> live = new List<ScoreToast>();

    TextMeshProUGUI text;
    RectTransform rt;
    Vector2 start;
    float rise, width, age;

    // Called by ScoreStrip.Create, so the canvas is ready before the first toast.
    public static void Setup(TMP_FontAsset gameFont)
    {
        font = gameFont;
        live.Clear();
        var go = new GameObject("ScoreToasts", typeof(Canvas), typeof(CanvasScaler));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 5;                  // over the game, under the score strip and cards
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvas = (RectTransform)go.transform;
    }

    // row = how many lines higher, for several toasts about the same thing
    public static ScoreToast Points(int points, Vector3 worldPos, int row = 0)
    {
        string label = (points < 0 ? "-" : "+") + HighScores.Format(Mathf.Abs(points));
        return Make(label, worldPos, 32f, points < 0 ? Loss : Color.white, row);
    }

    // White words over the points, saying what it was (ROOT TUBER). Gold Special is for rare finds and skill.
    public static ScoreToast Label(string words, Vector3 worldPos, int row = 1)
    {
        return Make(words, worldPos, 32f, Color.white, row);
    }

    public static ScoreToast Special(string words, Vector3 worldPos, int row = 1)
    {
        return Make(words, worldPos, 40f, Gold, row);
    }

    // Take it away early (CRUSH! turning into DOUBLE CRUSH!).
    public void Remove()
    {
        live.Remove(this);
        Destroy(gameObject);
    }

    static ScoreToast Make(string label, Vector3 worldPos, float size, Color color, int row)
    {
        if (canvas == null || Camera.main == null) return null;

        var go = new GameObject("Toast", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(canvas, false);
        var toast = go.AddComponent<ScoreToast>();
        toast.rt = (RectTransform)go.transform;
        toast.width = label.Length * size;   // the font is as wide as it is tall
        toast.rt.sizeDelta = new Vector2(toast.width, 60f);
        var t = toast.text = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = label;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.outlineWidth = 0.25f;              // dark edge so it reads on anything
        t.outlineColor = Outline;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, Camera.main.WorldToScreenPoint(worldPos), null, out Vector2 p);
        float side = canvas.rect.width / 2f - toast.width / 2f - 24f;
        p.x = Mathf.Clamp(p.x, -side, side);
        float top = canvas.rect.height / 2f - UnderStrip;
        float room = top - (p.y + Above);    // near the top it drifts less, or not at all
        toast.rise = Mathf.Clamp(room - 2f * Row, 0f, Rise);
        p.y = Mathf.Min(p.y + Above + Row * row, top);
        toast.start = toast.FreeSpot(p, top);
        toast.rt.anchoredPosition = toast.start;
        live.Add(toast);
        return toast;
    }

    // Moves up a row at a time until it is clear of the other toasts, or down if there is no room above.
    Vector2 FreeSpot(Vector2 want, float top)
    {
        Vector2 p = want;
        while (Blocked(p) && p.y + Row <= top) p.y += Row;
        if (!Blocked(p)) return p;
        p = want;
        for (int i = 0; i < 8 && Blocked(p); i++) p.y -= Row;
        return p;
    }

    bool Blocked(Vector2 p)
    {
        foreach (ScoreToast o in live)
        {
            if (o == null || o.age > 0.8f) continue;                                  // nearly faded
            if (Mathf.Abs(p.x - o.start.x) >= (width + o.width) / 2f) continue;       // side by side is fine
            if (Mathf.Abs(p.y - o.start.y) < Row - 2f || Mathf.Abs(p.y - o.rt.anchoredPosition.y) < Row - 2f) return true;
        }
        return false;
    }

    void Update()
    {
        if (FieldNoteCard.IsOpen) return;                        // hold still while paused
        age += Mathf.Min(Time.unscaledDeltaTime, 0.05f);         // real time, so it finishes when a level ends and the world freezes
        if (age >= Life) { Remove(); return; }

        float t = age / Life;
        rt.anchoredPosition = start + Vector2.up * rise * (1f - (1f - t) * (1f - t));   // eases out
        rt.localScale = Vector3.one * (t < 0.12f ? Mathf.Lerp(1.4f, 1f, t / 0.12f) : 1f);   // little pop at the start
        Color c = text.color;
        c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
        text.color = c;
    }

    void OnDestroy() { live.Remove(this); }
}
