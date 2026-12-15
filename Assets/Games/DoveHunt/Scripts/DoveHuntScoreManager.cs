using System.Collections;
using UnityEngine;

public class DoveHuntScoreManager : MonoBehaviour
{
    public static DoveHuntScoreManager Instance;

    [Header("Score Values")]
    public int killValue = 1000;
    public int shellPickupValue = 25;
    public int doubleShotBonus = 250;
    public int quickKillBonus = 500;
    public float quickKillWindow = 2f;    // seconds between kills to trigger bonus

    [Header("High Score")]
    public string highScoreKey = "HighScore_DoveHunt";

    // Runtime tracking
    private int rawScore = 0;
    private float lastKillTime = -99f;
    private int lastVolleyId = -1;
    private int currentVolleyId = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    // -- Called by GunController each time Fire() runs ---
    public void NewVolley()
    {
        currentVolleyId++;
    }

    // -- Called by DoveController when dove dies ---------
    public void RegisterKill()
    {
        // Base kill value
        rawScore += killValue;

        // Double shot bonus — two birds hit by same shot
        if (currentVolleyId == lastVolleyId)
        {
            rawScore += doubleShotBonus;
            Debug.Log("DOUBLE SHOT BONUS! +" + doubleShotBonus);
        }

        // Quick kill bonus — two kills within quickKillWindow seconds
        if (Time.time - lastKillTime <= quickKillWindow && lastKillTime > 0)
        {
            rawScore += quickKillBonus;
            Debug.Log("QUICK KILL BONUS! +" + quickKillBonus);
        }

        lastKillTime = Time.time;
        lastVolleyId = currentVolleyId;

        HUDManager.Instance?.RefreshScore();

        Debug.Log("Kill registered. Raw score: " + rawScore);
    }

    // -- Called by shell pickup ---------------------------
    public void RegisterShellPickup()
    {
        rawScore += shellPickupValue;
        HUDManager.Instance?.RefreshScore();
        Debug.Log("Shell picked up. Raw score: " + rawScore);
    }

    // -- Called at game over to get final score -----------
    public int CalculateFinalScore()
    {
        int shots = HUDManager.Instance.GetShotsFired();
        int kills = HUDManager.Instance.GetKills();

        float hitPercent = shots > 0 ? (float)kills / shots : 0f;
        int finalScore = Mathf.RoundToInt(rawScore * hitPercent);

        // Save high score
        int best = PlayerPrefs.GetInt(highScoreKey, 0);
        if (finalScore > best)
        {
            PlayerPrefs.SetInt(highScoreKey, finalScore);
            PlayerPrefs.Save();
        }

        return finalScore;
    }

    public int GetRawScore() => rawScore;
    public int GetHighScore() => PlayerPrefs.GetInt(highScoreKey, 0);
}