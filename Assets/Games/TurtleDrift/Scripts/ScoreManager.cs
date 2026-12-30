using System.Collections;
using UnityEngine;
using TMPro;

// Turtle Drift's score and game over. One life: a crash ends the run.
// The strip at the top (ScoreStrip) and the game over card (GameOverCard) are shared by all games
// and build themselves, so nothing for them is in the scene.
public class ScoreManager : MonoBehaviour
{
    const string Game = "TurtleDrift";       // name used for saved scores

    public static ScoreManager instance;
    public TextMeshProUGUI debugText;
    public TMP_FontAsset font;               // for the strip and the +100 toasts
    public KelpSpawner spawner;

    [Header("Points for each kelp gap")]
    public int slowPoints = 100;
    public int fastPoints = 200;             // scroll speed over 5
    public int fastestPoints = 300;          // scroll speed over 7

    [Header("Game Over")]
    public float cardDelay = 1f;             // watch the turtle sink before the card shows

    private int score;
    private bool isGameOver = false;
    public bool IsGameOver => isGameOver;

    private ScoreStrip strip;
    private Transform turtle;

    void Awake()
    {
        instance = this;
        strip = ScoreStrip.Create(Game, font);
        // Turtle Drift: no dark bar across the river picture, just the text (with a shadow so it reads over the trees)
        var bar = strip.Bar.GetComponent<UnityEngine.UI.Image>();
        if (bar != null) bar.enabled = false;
        var player = FindFirstObjectByType<TurtleController>();
        if (player != null) turtle = player.transform;
    }

    public void AddScore()
    {
        if (isGameOver) return;

        int points = slowPoints;
        if (spawner.scrollSpeed > 5f) points = fastPoints;
        if (spawner.scrollSpeed > 7f) points = fastestPoints;
        score += points;
        strip.SetScore(score);
        if (turtle != null) ScoreToast.Points(points, turtle.position + Vector3.up * 0.5f);   // clear of the shell
    }

    public void ShowGameOver()
    {
        if (isGameOver) return;
        isGameOver = true;
        StartCoroutine(ShowCard());
    }

    IEnumerator ShowCard()
    {
        yield return new WaitForSeconds(cardDelay);
        GameOverCard.Show(Game, "GAME OVER", score);
    }

    private bool textShadowed;

    void Update()
    {
        if (!textShadowed && strip != null)
        {
            // first frame: every strip text exists now (score, lives, level), give each a hard dark drop shadow
            foreach (TMP_Text t in strip.Bar.GetComponentsInChildren<TMP_Text>(true))
            {
                Material m = t.fontMaterial;   // this text's own copy of the font material
                m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color32(30, 22, 16, 230));
                m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
                m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
                m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
            }
            textShadowed = true;
        }
        if (debugText != null) debugText.text = "Speed: " + spawner.scrollSpeed.ToString("F2");
    }
}
