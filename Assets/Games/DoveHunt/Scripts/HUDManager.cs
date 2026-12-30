using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUDManager : MonoBehaviour
{
    public static HUDManager Instance;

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
    public ScoreStrip Strip { get; private set; }     // clock, score and best across the top

    public void RefreshScore()
    {
        Strip.SetScore(DoveHuntScoreManager.Instance.GetRawScore());
    }
    
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        shellsInChamber = chamberSize;

        Strip = ScoreStrip.Create("DoveHunt", shotsText.font);
        if (doveText != null) doveText.color = ScoreStrip.Gold;
        shotsText.color = ScoreStrip.Gold;
    }

    private void Start()
    {
        RefreshAll();
    }

    // -- Called by GunController each shot ------------------
    public bool TryShoot()
    {
        if (IsOutOfAmmo()) return false;
        if (shellsInChamber <= 0) return false;  // can't fire - empty

        shellsInChamber--;
        shotsFired++;
        RefreshChamber();
        RefreshShots();
        if (IsOutOfAmmo()) StartCoroutine(LastShot());
        return true;
    }

    // The last shell: let its pellets finish before the round ends, so a final hit still counts.
    private IEnumerator LastShot()
    {
        yield return null;                       // the pellets appear just after this
        float giveUp = Time.time + 3f;
        while (Time.time < giveUp && FindFirstObjectByType<Pellet>() != null) yield return null;
        GameOverManager.Instance?.TriggerGameOver();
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
            doveText.text = dovesKilled + "/" + bagLimit;
    }

    private void RefreshShots()
    {
        if (shotsText != null)
            shotsText.text = (totalShots - shotsFired) + "/" + totalShots;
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