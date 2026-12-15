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
    public TextMeshProUGUI killsText;
    public TextMeshProUGUI scoreTallyText;
    public TextMeshProUGUI highScoreText;

    [Header("Tally Settings")]
    public float tallyDuration = 3f;    // how long the score counts down

    private bool gameOver = false;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void TriggerGameOver()
    {
        if (gameOver) return;
        gameOver = true;

        // Stop spawning doves
        DoveSpawner spawner = FindFirstObjectByType<DoveSpawner>();
        if (spawner != null) spawner.StopSpawning();

        // Show panel and start tally
        gameOverPanel.SetActive(true);
        StartCoroutine(TallyScore());
    }

    private IEnumerator TallyScore()
    {
        int kills = HUDManager.Instance.GetKills();
        int shotsFired = HUDManager.Instance.GetShotsFired();
        int finalScore = DoveHuntScoreManager.Instance.CalculateFinalScore();
        int highScore = DoveHuntScoreManager.Instance.GetHighScore();

        // Show kills immediately
        killsText.text = "DOVES: " + kills;

        // Tally score down dramatically
        float elapsed = 0f;
        int displayScore = finalScore * 3;  // start high and count down to real score

        while (elapsed < tallyDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / tallyDuration;
            displayScore = Mathf.RoundToInt(Mathf.Lerp(finalScore * 3, finalScore, t));
            scoreTallyText.text = "SCORE: " + displayScore;
            yield return null;
        }

        // Land on final score
        scoreTallyText.text = "SCORE: " + finalScore;

        // Show high score
        highScoreText.text = "BEST: " + highScore;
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