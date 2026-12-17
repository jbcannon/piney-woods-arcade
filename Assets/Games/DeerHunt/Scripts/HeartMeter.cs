using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Small heart + BPM number in the bottom-left corner, only while scoped.
// The heart pops on every beat and the number turns red with buck fever.
// Builds its own UI in code; just assign the scope and font.
public class HeartMeter : MonoBehaviour
{
    [Header("References")]
    public ScopeController scope;
    public TMP_FontAsset font;

    [Header("Look")]
    public Vector2 margin = new Vector2(40f, 40f);
    public Color calmColor = new Color32(0xc2, 0xbc, 0xb6, 0xff);    // light gray
    public Color feverColor = new Color32(0xef, 0x6a, 0x5a, 0xff);   // red
    public Color heartColor = new Color32(0xc8, 0x32, 0x2c, 0xff);
    public float feverBPM = 110f;          // number turns red above this

    RectTransform heart;
    TextMeshProUGUI bpmText;
    CanvasGroup group;
    float heartPop;

    void Start()
    {
        BuildUI();
        if (scope != null) scope.OnBeat += Beat;
    }

    void OnDestroy()
    {
        if (scope != null) scope.OnBeat -= Beat;
    }

    void Beat() => heartPop = 1f;

    void Update()
    {
        if (scope == null) return;
        group.alpha = scope.ScopeAlpha;    // fades in and out with the scope

        float bpm = scope.HeartRate;
        bpmText.text = Mathf.RoundToInt(bpm).ToString();
        bpmText.color = bpm > feverBPM ? feverColor : calmColor;

        heartPop = Mathf.MoveTowards(heartPop, 0f, Time.deltaTime * 5f);
        heart.localScale = Vector3.one * (1f + 0.3f * heartPop);
    }

    void BuildUI()
    {
        var canvasGO = new GameObject("HeartMeterCanvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;                          // above the scope vignette
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        group = canvasGO.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        // heart, bottom-left
        heart = NewRect("Heart", canvasGO.transform, new Vector2(45f, 40f));
        heart.anchorMin = heart.anchorMax = Vector2.zero;
        heart.anchoredPosition = margin + new Vector2(22f, 20f);
        var img = heart.gameObject.AddComponent<RawImage>();
        img.texture = MakeHeart();
        img.color = heartColor;

        // BPM number to the right of the heart
        var rt = NewRect("BPM", canvasGO.transform, new Vector2(200f, 40f));
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = margin + new Vector2(60f, 20f);
        bpmText = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) bpmText.font = font;
        bpmText.fontSize = 24f;
        bpmText.alignment = TextAlignmentOptions.Left;
    }

    RectTransform NewRect(string name, Transform parent, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        return rt;
    }

    // 9x8 pixel heart
    static Texture2D MakeHeart()
    {
        string[] rows =
        {
            ".XX...XX.",
            "XXXX.XXXX",
            "XXXXXXXXX",
            "XXXXXXXXX",
            ".XXXXXXX.",
            "..XXXXX..",
            "...XXX...",
            "....X....",
        };
        var tex = new Texture2D(9, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 9; x++)
                tex.SetPixel(x, 7 - y, rows[y][x] == 'X' ? Color.white : Color.clear);
        tex.Apply();
        return tex;
    }
}
