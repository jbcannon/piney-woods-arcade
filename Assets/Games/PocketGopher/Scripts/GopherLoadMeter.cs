using UnityEngine;

// Pocket Gopher Dig: the sand load meter, top left of the screen.
// One pip per tile of sand the gopher is carrying. Blinks when full.
// Created by GopherPlayer; no setup needed in the scene.
public class GopherLoadMeter : MonoBehaviour
{
    public Color fullPipColor = new Color32(222, 200, 150, 255);    // pale sand
    public Color emptyPipColor = new Color32(60, 44, 34, 255);
    public Color blinkColor = new Color32(230, 90, 60, 255);
    public float blinkRate = 4f;                                      // blinks per second when full

    SpriteRenderer[] pips;
    int load, max;

    // Pips start at this point (art pixels from the screen center), going right.
    public void Build(int maxLoad, int pixelsPerUnit, Vector2 startPx)
    {
        max = maxLoad;
        const int w = 4, h = 7, gap = 2;
        Texture2D t = new Texture2D(w, h);
        t.filterMode = FilterMode.Point;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) t.SetPixel(x, y, Color.white);
        t.Apply();
        Sprite pip = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0f, 0.5f), pixelsPerUnit);

        pips = new SpriteRenderer[max];
        for (int i = 0; i < max; i++)
        {
            SpriteRenderer sr = new GameObject("Pip").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.sprite = pip;
            sr.sortingOrder = 50;
            sr.transform.position = new Vector3(startPx.x + i * (w + gap), startPx.y, 0) / pixelsPerUnit;
            pips[i] = sr;
        }
        Show(0);
    }

    public void Show(int newLoad)
    {
        load = newLoad;
    }

    void Update()
    {
        if (pips == null) return;
        bool full = load >= max;
        bool blinkOn = full && Mathf.Repeat(Time.time * blinkRate, 1f) < 0.5f;
        for (int i = 0; i < pips.Length; i++)
            pips[i].color = i < load ? (blinkOn ? blinkColor : fullPipColor) : emptyPipColor;
    }
}
