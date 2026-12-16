using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Press any key" overlay on the main menu.
// Browsers block sound until the first click or key press, so this gives
// the player a reason to click before the music should be heard.
// Shows once per session: coming back from a game skips it.
public class PressToStart : MonoBehaviour
{
    public string message = "CLICK OR PRESS ANY KEY";
    public TMP_FontAsset font;               // empty = use the first TMP font found on this Canvas
    public int fontSize = 48;
    public Color overlayColor = new Color(0.06f, 0.13f, 0.09f, 0.75f);
    public Color textColor = new Color32(243, 212, 122, 255);
    public float textY = -200f;              // below the title sign
    public float blinkSpeed = 1.5f;          // blinks per second

    static bool started;                     // static = remembered across scene loads
    GameObject overlay;
    TMP_Text label;

    void Start()
    {
        if (started) return;
        Build();
    }

    void Build()
    {
        if (font == null)
        {
            var any = GetComponentInChildren<TMP_Text>(true);
            if (any != null) font = any.font;
        }

        // Full-screen panel on top of everything. Its Image blocks clicks on the signs.
        overlay = new GameObject("PressToStartOverlay", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(transform, false);
        overlay.transform.SetAsLastSibling();
        var rt = (RectTransform)overlay.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        overlay.GetComponent<Image>().color = overlayColor;

        var textGO = new GameObject("Message", typeof(RectTransform));
        textGO.transform.SetParent(overlay.transform, false);
        var trt = (RectTransform)textGO.transform;
        trt.anchoredPosition = new Vector2(0f, textY);
        trt.sizeDelta = new Vector2(1600f, 120f);
        label = textGO.AddComponent<TextMeshProUGUI>();
        label.text = message;
        label.font = font;
        label.fontSize = fontSize;
        label.color = textColor;
        label.alignment = TextAlignmentOptions.Center;
    }

    void Update()
    {
        if (started || overlay == null) return;

        // Blink: fully on for half of each cycle.
        label.enabled = Mathf.Repeat(Time.unscaledTime * blinkSpeed, 1f) < 0.6f;

        if (Input.anyKeyDown)   // anyKeyDown includes mouse buttons
        {
            started = true;
            Destroy(overlay);
        }
    }
}
