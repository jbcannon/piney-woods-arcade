using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameOverManager : MonoBehaviour
{
    public static GameOverManager Instance;

    [Header("Panel")]
    public GameObject gameOverPanel;

    [Header("Text Elements")]
    public TextMeshProUGUI killsText;       // DOVES: 9 / 12
    public TextMeshProUGUI scoreTallyText;  // SCORE: counts up
    public TextMeshProUGUI highScoreText;   // shows each bonus while it counts, then BEST

    [Header("Tally Settings")]
    public float bonusDuration = 1.5f;      // max seconds each bonus takes to count
    public float pause = 0.6f;              // pause between steps

    private bool gameOver = false;
    public bool IsOver => gameOver;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void TriggerGameOver()
    {
        if (gameOver) return;
        gameOver = true;

        DoveHuntScoreManager.Instance?.StopClock();
        bool bagFull = HUDManager.Instance != null && HUDManager.Instance.GetKills() >= HUDManager.Instance.bagLimit;
        DoveHuntAudio.Instance?.RoundOver(bagFull);

        // Stop spawning doves
        DoveSpawner spawner = FindFirstObjectByType<DoveSpawner>();
        if (spawner != null) spawner.StopSpawning();

        // Show panel and start tally
        gameOverPanel.SetActive(true);
        StartCoroutine(TallyScore());
    }

    private IEnumerator TallyScore()
    {
        // Wait a frame so the last dove's points land (the bag limit ends the game
        // before the score manager hears about that kill)
        yield return null;

        DoveHuntScoreManager sm = DoveHuntScoreManager.Instance;
        int kills = HUDManager.Instance.GetKills();
        int oldBest = sm.GetHighScore();
        int score = sm.GetRawScore();
        int seconds = Mathf.CeilToInt(sm.GetTimeLeft());
        int shells = sm.GetShellsLeft();
        int gunBonus = sm.GetGunBonus();
        int finalScore = sm.CalculateFinalScore();   // also saves the high score

        killsText.text = "DOVES: " + kills + " / " + HUDManager.Instance.bagLimit;
        scoreTallyText.text = "SCORE: " + score;
        highScoreText.text = "";
        yield return new WaitForSeconds(pause);

        // Bag bonus: filled the limit
        int bagBonus = sm.GetBagBonus();
        if (bagBonus > 0)
        {
            highScoreText.text = "LIMIT BAGGED!  +" + bagBonus;
            int from = score;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                scoreTallyText.text = "SCORE: " + Mathf.RoundToInt(Mathf.Lerp(from, from + bagBonus, t / 0.8f));
                yield return null;
            }
            score = from + bagBonus;
            scoreTallyText.text = "SCORE: " + score;
            yield return new WaitForSeconds(pause * 1.5f);
        }

        // Time bonus: leftover clock runs down into the score
        if (seconds > 0)
        {
            float step = Mathf.Min(0.05f, bonusDuration / seconds);
            for (int s = seconds; s >= 0; s--)
            {
                highScoreText.text = "TIME LEFT  " + DoveHuntScoreManager.FormatTime(s);
                scoreTallyText.text = "SCORE: " + score;
                if (s > 0) score += sm.timeBonusPerSecond;
                yield return new WaitForSeconds(step);
            }
            yield return new WaitForSeconds(pause);
        }

        // Ammo bonus: each unused shell counts in
        if (shells > 0)
        {
            float step = Mathf.Min(0.08f, bonusDuration / shells);
            for (int n = shells; n >= 0; n--)
            {
                highScoreText.text = "SHELLS LEFT  " + n;
                scoreTallyText.text = "SCORE: " + score;
                if (n > 0) score += sm.ammoBonusPerShell;
                yield return new WaitForSeconds(step);
            }
            yield return new WaitForSeconds(pause);
        }

        // Gun bonus: power-up sound, the line pops, then the bonus counts in
        if (gunBonus > 0)
        {
            highScoreText.text = DoveHuntReadyCard.GunName + " BONUS  x" + DoveHuntReadyCard.GunBonus.ToString("0.##") + "  +" + gunBonus;
            DoveHuntAudio.Instance?.PowerUp();
            StartCoroutine(Pop(highScoreText.transform));
            int from = score;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                scoreTallyText.text = "SCORE: " + Mathf.RoundToInt(Mathf.Lerp(from, from + gunBonus, t / 0.8f));
                yield return null;
            }
            yield return new WaitForSeconds(pause * 1.5f);
        }

        scoreTallyText.text = "SCORE: " + finalScore;
        highScoreText.text = finalScore > oldBest ? "NEW BEST!" : "BEST: " + oldBest;
    }

    // Quick "pop": grows past full size, then settles back
    private IEnumerator Pop(Transform t)
    {
        Vector3 baseScale = t.localScale;
        for (float k = 0f; k < 0.35f; k += Time.deltaTime)
        {
            float s = 1f + 0.35f * Mathf.Sin(k / 0.35f * Mathf.PI) * (1f - k / 0.35f * 0.5f);
            t.localScale = baseScale * s;
            yield return null;
        }
        t.localScale = baseScale;
    }

    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
