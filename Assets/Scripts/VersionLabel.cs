using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// Small "v1.2.0" in the bottom-right corner of the title sign (or of the Canvas if there's no sign),
// and the author credit centered along the bottom of the screen (click it to open the website).
// The number comes from Edit > Project Settings > Player > Version,
// so bump it there before each published build.
public class VersionLabel : MonoBehaviour
{
    public int fontSize = 20;
    public Color color = new Color(1f, 1f, 1f, 0.5f);
    [Tooltip("Version color on the sign: the sign's gold, a little faded.")]
    public Color versionColor = new Color32(243, 212, 122, 200);
    [Tooltip("How far in from the sign's bottom-right corner, inside its border line.")]
    public Vector2 signMargin = new Vector2(48f, 40f);
    public float bottomMargin = 18f;
    [Header("Credit")]
    public string credit = "BY JBCANNON - LANDSCAPEECOLOGY.ORG";
    public string creditUrl = "https://landscapeecology.org";

    void Start()
    {
        TMP_FontAsset font = null;
        Transform sign = null;
        foreach (var t in GetComponentsInChildren<TMP_Text>(true))
        {
            if (font == null) font = t.font;
            if (t.text.Contains("PINEY")) { sign = t.transform.parent; font = t.font; }
        }
        MakeCredit(font);

        var go = new GameObject("VersionLabel", typeof(RectTransform));
        go.transform.SetParent(sign != null ? sign : transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);   // bottom-right
        rt.anchoredPosition = sign != null ? new Vector2(-signMargin.x, signMargin.y) : new Vector2(-24f, bottomMargin);
        rt.sizeDelta = new Vector2(300f, 30f);

        var v = go.AddComponent<TextMeshProUGUI>();
        if (font != null) v.font = font;
        v.text = "v" + Application.version;
        v.fontSize = fontSize;
        v.color = sign != null ? versionColor : color;
        v.alignment = TextAlignmentOptions.BottomRight;
        v.raycastTarget = false;
    }

    void MakeCredit(TMP_FontAsset font)
    {
        if (string.IsNullOrEmpty(credit)) return;
        var go = new GameObject("Credit", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);   // bottom middle of the screen
        rt.anchoredPosition = new Vector2(0f, bottomMargin);
        rt.sizeDelta = new Vector2(900f, 40f);

        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = credit;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = TextAlignmentOptions.Bottom;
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
