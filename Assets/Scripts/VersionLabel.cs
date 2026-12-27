using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// Small "v0.1.1" text in the bottom-right corner of the Canvas it sits on,
// with the author credit just above it (click it to open the website).
// The number comes from Edit > Project Settings > Player > Version,
// so bump it there before each published build.
public class VersionLabel : MonoBehaviour
{
    public int fontSize = 20;
    public Color color = new Color(1f, 1f, 1f, 0.5f);
    public Vector2 margin = new Vector2(24f, 18f);
    [Header("Credit")]
    public string credit = "BY JBCANNON - LANDSCAPEECOLOGY.ORG";
    public string creditUrl = "https://landscapeecology.org";

    void Start()
    {
        MakeCredit();

        var go = new GameObject("VersionLabel", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);   // bottom-right
        rt.anchoredPosition = new Vector2(-margin.x, margin.y);
        rt.sizeDelta = new Vector2(400f, 40f);

        var t = go.AddComponent<TextMeshProUGUI>();
        var any = GetComponentInChildren<TMP_Text>(true);
        if (any != null) t.font = any.font;
        t.text = "v" + Application.version;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = TextAlignmentOptions.BottomRight;
        t.raycastTarget = false;
    }

    void MakeCredit()
    {
        if (string.IsNullOrEmpty(credit)) return;
        var go = new GameObject("Credit", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);   // bottom-right, just above the version
        rt.anchoredPosition = new Vector2(-margin.x, margin.y + fontSize + 14f);
        rt.sizeDelta = new Vector2(900f, 40f);

        var t = go.AddComponent<TextMeshProUGUI>();
        var any = GetComponentInChildren<TMP_Text>(true);
        if (any != null) t.font = any.font;
        t.text = credit;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = TextAlignmentOptions.BottomRight;
        go.AddComponent<CreditLink>().Setup(t, creditUrl, color);
    }
}

// Click opens the website; hover brightens the text.
public class CreditLink : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    TMP_Text text;
    string url;
    Color normal;

    public void Setup(TMP_Text t, string u, Color c) { text = t; url = u; normal = c; }
    public void OnPointerClick(PointerEventData e) { if (!string.IsNullOrEmpty(url)) Application.OpenURL(url); }
    public void OnPointerEnter(PointerEventData e) { text.color = new Color(normal.r, normal.g, normal.b, 1f); }
    public void OnPointerExit(PointerEventData e) { text.color = normal; }
}
