using TMPro;
using UnityEngine;

// Small "v0.1.1" text in the bottom-right corner of the Canvas it sits on.
// The number comes from Edit > Project Settings > Player > Version,
// so bump it there before each published build.
public class VersionLabel : MonoBehaviour
{
    public int fontSize = 20;
    public Color color = new Color(1f, 1f, 1f, 0.5f);
    public Vector2 margin = new Vector2(24f, 18f);

    void Start()
    {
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
}
