using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The dark strip across the top of a game: lives (or a clock) on the left, score in the middle.
// The score flashes NEW BEST! once when it passes the old best.
// Builds its own canvas. Use it from a game script:
//     strip = ScoreStrip.Create("TurtleDrift", font);
//     strip.SetScore(1200);
//     strip.SetLives(2, 3, lifeSprite, lostLifeSprite);     // skip this in a game without lives
//     strip.SetRight("LEVEL 3/10");                         // optional
//     strip.SetLeft("2:14");                                // or any text there instead, like a clock
public class ScoreStrip : MonoBehaviour
{
    static readonly Color StripColor = new Color32(30, 22, 16, 215);
    public static readonly Color Gold = new Color32(243, 212, 122, 255);
    const float Height = 120f, Side = 48f, TextSize = 40f, PixelSize = 6f;   // 6 canvas units = 1 art pixel

    TMP_FontAsset font;
    TMP_Text scoreText, leftText, rightText;
    string scoreLine = "";
    int oldBest;                             // best before this run
    bool flashed, flashing;
    RectTransform strip;
    readonly List<Image> lifeIcons = new List<Image>();

    public static ScoreStrip Create(string game, TMP_FontAsset font)
    {
        var go = new GameObject("ScoreStrip", typeof(Canvas), typeof(CanvasScaler));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;            // over the game, under the cards
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var s = go.AddComponent<ScoreStrip>();
        s.oldBest = HighScores.Best(game);
        s.font = font;
        s.Build();
        s.SetScore(0);
        ScoreToast.Setup(font);              // the "+200" pop-ups use the same font
        return s;
    }

    public void SetScore(int score)
    {
        scoreLine = "SCORE " + HighScores.Format(score);
        if (!flashing) scoreText.text = scoreLine;
        if (oldBest > 0 && score > oldBest && !flashed) StartCoroutine(FlashNewBest());
    }

    // Once per run, the moment the score passes the old best.
    IEnumerator FlashNewBest()
    {
        flashed = flashing = true;
        for (int i = 0; i < 4; i++)
        {
            scoreText.text = "NEW BEST!";
            yield return new WaitForSecondsRealtime(0.35f);
            scoreText.text = "";
            yield return new WaitForSecondsRealtime(0.1f);
        }
        flashing = false;
        scoreText.text = scoreLine;
    }

    public void SetLeft(string text) { SetLeft(text, Gold); }

    public void SetLeft(string text, Color color)
    {
        if (leftText == null) leftText = MakeText(0f, Side, TextAlignmentOptions.Left);
        leftText.text = text;
        leftText.color = color;
    }

    // The right end of the strip, like "LEVEL 3/10". Empty unless a game uses it.
    public void SetRight(string text) { SetRight(text, Gold); }

    public void SetRight(string text, Color color)
    {
        if (rightText == null) rightText = MakeText(1f, -Side, TextAlignmentOptions.Right);
        rightText.text = text;
        rightText.color = color;
    }

    // For a game that adds its own piece to the strip (Pocket Gopher's sand meter).
    public RectTransform Bar => strip;

    // Lives left show the colored icon, lost ones the grey one.
    public void SetLives(int left, int total, Sprite have, Sprite lost)
    {
        while (lifeIcons.Count < total)
        {
            var go = new GameObject("Life", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(strip, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            Vector2 size = have.rect.size * PixelSize;
            rt.sizeDelta = size;
            rt.anchoredPosition = new Vector2(Side + lifeIcons.Count * (size.x + 18f), 0f);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            lifeIcons.Add(img);
        }
        for (int i = 0; i < lifeIcons.Count; i++) lifeIcons[i].sprite = i < left ? have : lost;
    }

    void Build()
    {
        var go = new GameObject("Strip", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        strip = (RectTransform)go.transform;
        strip.anchorMin = new Vector2(0f, 1f);
        strip.anchorMax = new Vector2(1f, 1f);
        strip.pivot = new Vector2(0.5f, 1f);
        strip.sizeDelta = new Vector2(0f, Height);
        var img = go.GetComponent<Image>();
        img.color = StripColor;
        img.raycastTarget = false;

        scoreText = MakeText(0.5f, 0f, TextAlignmentOptions.Center);
    }

    TMP_Text MakeText(float anchorX, float x, TextAlignmentOptions align)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(strip, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(anchorX, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(800f, Height);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = TextSize;
        t.color = Gold;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }
}
