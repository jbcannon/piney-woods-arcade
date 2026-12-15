using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUDManager : MonoBehaviour
{
    public static HUDManager Instance;

    [Header("Score")]
    public TextMeshProUGUI scoreText; 
    
    [Header("Dove Counter")]
    public TextMeshProUGUI doveText;
    public int bagLimit = 12;

    [Header("Shots Counter")]
    public TextMeshProUGUI shotsText;
    public int totalShots = 50;

    [Header("Chamber UI")]
    public Image[] shellIndicators;
    public int chamberSize = 3;
    public Sprite shellLoaded;    // your full shell PNG
    public Sprite shellEmpty;     // your ghost/outline shell PNG


    // Runtime state
    private int dovesKilled = 0;
    private int shotsFired = 0;
    private int shellsInChamber;

    public void RefreshScore()
    {
        if (scoreText != null)
            scoreText.text = DoveHuntScoreManager.Instance.GetRawScore().ToString();
    }
    
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        shellsInChamber = chamberSize;
    }

    private void Start()
    {
        RefreshAll();
    }

    // -- Called by GunController each shot ------------------
    public bool TryShoot()
    {
        if (shellsInChamber <= 0) return false;  // can't fire — empty

        shellsInChamber--;
        shotsFired++;
        RefreshChamber();
        RefreshShots();
        return true;
    }

    // -- Called by GunController after reload delay ----------
    public void Reload()
    {
        shellsInChamber = chamberSize;
        RefreshChamber();
    }



    // -- Called by DoveController when dove dies -------------
    public void RegisterKill()
    {
        dovesKilled++;
        RefreshDoves();

        if (dovesKilled >= bagLimit)
            GameOverManager.Instance?.TriggerGameOver();
    }

    // -- Getters for score system later ----------------------
    public int GetKills() => dovesKilled;
    public int GetShotsFired() => shotsFired;
    public int GetTotalShots() => totalShots;
    public bool IsOutOfAmmo() => shotsFired >= totalShots;
    public int GetShellsInChamber() => shellsInChamber;

    // -- UI refresh ------------------------------------------
    private void RefreshAll()
    {
        RefreshDoves();
        RefreshShots();
        RefreshChamber();
    }

    private void RefreshDoves()
    {
        if (doveText != null)
            doveText.text = dovesKilled + " / " + bagLimit;
    }

    private void RefreshShots()
    {
        if (shotsText != null)
            shotsText.text = (totalShots - shotsFired) + " / " + totalShots;

        if (shotsFired >= totalShots)
            GameOverManager.Instance?.TriggerGameOver();
    }

    private void RefreshChamber()
    {
        for (int i = 0; i < shellIndicators.Length; i++)
        {
            if (shellIndicators[i] == null) continue;
            shellIndicators[i].sprite = i < shellsInChamber
                ? shellLoaded
                : shellEmpty;
        }
    }
}