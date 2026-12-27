using UnityEngine;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager instance;
    public TextMeshProUGUI debugText;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI finalScoreText;
    public KelpSpawner spawner;
    public GameObject gameOverPanel;
    private int score;
    private bool isGameOver = false;
    private string highScoreKey = "HighScore_TurtleDrift";
    public TextMeshProUGUI highScoreText;
    [Tooltip("Optional. Empty = a copy of Score Text is made just below it.")]
    public TextMeshProUGUI livesText;

    void Awake()
    {
        instance = this;

        if (livesText == null && scoreText != null)
        {
            livesText = Instantiate(scoreText, scoreText.transform.parent);
            livesText.name = "LivesText";
            RectTransform rt = livesText.rectTransform;
            rt.anchoredPosition -= new Vector2(0f, scoreText.rectTransform.rect.height);
        }
    }

    public void SetLives(int lives)
    {
        if (livesText != null) livesText.text = "LIVES: " + Mathf.Max(lives, 0);
    }

    void Start()
    {
        scoreText.text = "SCORE: 0";
        gameOverPanel.SetActive(false);
    }

    public void AddScore()
    {
        if (isGameOver) return; 
        
        int points = 1;
        if (spawner.scrollSpeed > 5f) points = 2;
        if (spawner.scrollSpeed > 7f) points = 3;
        score += points;
        scoreText.text = "SCORE: " + score;
    }

    public void ShowGameOver()
    {
        isGameOver = true;
        SaveHighScore();
        finalScoreText.text = "SCORE: " + score;
        highScoreText.text = "BEST: " + GetHighScore(); 
        gameOverPanel.SetActive(true);
    }

    void Update()
    {
        debugText.text = "Speed: " + spawner.scrollSpeed.ToString("F2");
    }

    public int GetHighScore()
    {
        return PlayerPrefs.GetInt(highScoreKey, 0);
    }

    public void SaveHighScore()
    {
        if (score > GetHighScore())
        {
            PlayerPrefs.SetInt(highScoreKey, score);
            PlayerPrefs.Save();
        }
    }

}