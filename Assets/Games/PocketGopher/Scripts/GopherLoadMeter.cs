using UnityEngine;
using UnityEngine.UI;

// Pocket Gopher Dig: the sand load meter, in the score strip next to the lives.
// One pip per tile of sand the gopher is carrying, in two rows. Blinks when full.
// Created by GopherGame; no setup needed in the scene.
public class GopherLoadMeter : MonoBehaviour
{
    public Color fullPipColor = new Color32(222, 200, 150, 255);    // pale sand
    public Color emptyPipColor = new Color32(84, 64, 48, 255);
    public Color blinkColor = new Color32(230, 90, 60, 255);
    public float blinkRate = 4f;                                      // blinks per second when full

    Image[] pips;
    int load;

    // x = left edge, in canvas units from the left end of the strip (6 units = 1 art pixel)
    public static GopherLoadMeter Create(RectTransform strip, int maxLoad, float x)
    {
        const float w = 24f, h = 42f, gap = 12f, rowGap = 6f;
        int perRow = Mathf.CeilToInt(maxLoad / 2f);
        var meter = new GameObject("LoadMeter", typeof(RectTransform)).AddComponent<GopherLoadMeter>();
        meter.transform.SetParent(strip, false);
        meter.pips = new Image[maxLoad];
        for (int i = 0; i < maxLoad; i++)
        {
            Image img = new GameObject("Pip", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            RectTransform rt = img.rectTransform;
            rt.SetParent(strip, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            float y = (h + rowGap) / 2f * (i < perRow ? 1f : -1f);      // top row fills first
            rt.anchoredPosition = new Vector2(x + i % perRow * (w + gap), y);
            img.raycastTarget = false;
            meter.pips[i] = img;
        }
        return meter;
    }

    public void Show(int newLoad) { load = newLoad; }

    void Update()
    {
        if (pips == null) return;
        bool blinkOn = load >= pips.Length && Mathf.Repeat(Time.time * blinkRate, 1f) < 0.5f;
        for (int i = 0; i < pips.Length; i++)
            pips[i].color = i < load ? (blinkOn ? blinkColor : fullPipColor) : emptyPipColor;
    }
}
