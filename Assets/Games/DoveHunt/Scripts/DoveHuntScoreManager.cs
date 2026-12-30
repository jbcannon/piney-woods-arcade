using System;
using UnityEngine;
using TMPro;

public class DoveHuntScoreManager : MonoBehaviour
{
    public static DoveHuntScoreManager Instance;

    [Header("Score Values")]
    public int killValue = 1000;
    public int shellPoints = 50;          // picking up an empty shell
    public int doubleShotBonus = 250;     // two doves with one shot (easy when they cluster)
    public int quickPairBonus = 500;      // two separate shots, two kills, within quickKillWindow (harder)
    public int tripleBonus = 750;         // three kills in a row, each within quickKillWindow
    public float quickKillWindow = 2f;    // seconds allowed between kills in a streak

    [Header("Clock")]
    public float clockSeconds = 150f;     // 2:30. The morning ends when it runs out.
    public int warningSeconds = 10;       // clock turns red for the last few seconds

    [Header("End Bonuses")]
    public int bagFullBonus = 2000;       // filled the bag limit before time or shells ran out
    public int timeBonusPerSecond = 20;
    public int ammoBonusPerShell = 100;

    // Fired for every bonus: (label, points).
    public event Action<string, int> OnBonus;

    // Runtime tracking
    private int rawScore = 0;
    private float lastKillTime = -99f;
    private int streak = 0;
    private int lastVolleyId = -1;
    private int currentVolleyId = 0;
    private float timeLeft;
    private bool clockRunning = true;
    private Vector3 eventPos;            // where the current kill or pickup happened
    private int toastRow;                // next free line above the current kill

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        timeLeft = clockSeconds;
    }

    private void Start()
    {
        RefreshClock();
    }

    private void Update()
    {
        if (!clockRunning) return;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            clockRunning = false;
            GameOverManager.Instance?.TriggerGameOver();
        }
        RefreshClock();
    }

    // -- Clock -------------------------------------------------
    public void StopClock() => clockRunning = false;
    public float GetTimeLeft() => timeLeft;
    public float GetClockProgress() => clockSeconds > 0 ? 1f - timeLeft / clockSeconds : 0f;

    public static string FormatTime(float seconds)
    {
        int s = Mathf.CeilToInt(seconds);
        return (s / 60) + ":" + (s % 60).ToString("00");
    }

    private void RefreshClock()
    {
        ScoreStrip strip = HUDManager.Instance != null ? HUDManager.Instance.Strip : null;
        if (strip != null) strip.SetLeft(FormatTime(timeLeft), timeLeft <= warningSeconds ? new Color(1f, 0.35f, 0.3f) : ScoreStrip.Gold);
    }

    // -- Called by GunController each time Fire() runs ---
    public void NewVolley()
    {
        currentVolleyId++;
    }

    // -- Called by DoveController when dove dies ---------
    public void RegisterKill() => RegisterKill(Vector3.zero);

    public void RegisterKill(Vector3 worldPos)
    {
        eventPos = worldPos;
        rawScore += killValue;
        ScoreToast.Points(killValue, worldPos);
        toastRow = 1;

        // Streak: each kill within quickKillWindow of the last one keeps it going
        streak = (Time.time - lastKillTime <= quickKillWindow) ? streak + 1 : 1;

        // Two doves with one shot
        if (currentVolleyId == lastVolleyId)
            AddBonus("DOUBLE!", doubleShotBonus);

        if (streak == 3)
        {
            AddBonus("TRIPLE!", tripleBonus);
            streak = 0;                         // start a fresh streak after a triple
        }
        else if (streak == 2 && currentVolleyId != lastVolleyId)
        {
            AddBonus("QUICK PAIR!", quickPairBonus);
        }

        lastKillTime = Time.time;
        lastVolleyId = currentVolleyId;

        HUDManager.Instance?.RefreshScore();
    }

    // -- Called by shell pickup ---------------------------
    public void RegisterShellPickup() => RegisterShellPickup(Vector3.zero);

    public void RegisterShellPickup(Vector3 worldPos)
    {
        rawScore += shellPoints;
        OnBonus?.Invoke("SHELL", shellPoints);
        ScoreToast.Points(shellPoints, worldPos);
        HUDManager.Instance?.RefreshScore();
    }

    private void AddBonus(string label, int points)
    {
        rawScore += points;
        OnBonus?.Invoke(label, points);
        ScoreToast.Points(points, eventPos, toastRow++);      // white points, gold words above them
        ScoreToast.Special(label, eventPos, toastRow++);
    }

    // -- End of game ------------------------------------------
    public int GetShellsLeft()
    {
        if (HUDManager.Instance == null) return 0;
        return Mathf.Max(0, HUDManager.Instance.GetTotalShots() - HUDManager.Instance.GetShotsFired());
    }

    public bool BagFull() => HUDManager.Instance != null && HUDManager.Instance.GetKills() >= HUDManager.Instance.bagLimit;
    public int GetBagBonus() => BagFull() ? bagFullBonus : 0;
    public int GetTimeBonus() => Mathf.CeilToInt(timeLeft) * timeBonusPerSecond;
    public int GetAmmoBonus() => GetShellsLeft() * ammoBonusPerShell;

    // Gun bonus: harder gun multiplies everything else (e.g. 20 gauge x1.25)
    public int GetSubtotal() => rawScore + GetBagBonus() + GetTimeBonus() + GetAmmoBonus();
    public int GetGunBonus() => Mathf.RoundToInt(GetSubtotal() * (DoveHuntReadyCard.GunBonus - 1f));

    // Score + bag bonus + time bonus + ammo bonus, then the gun bonus on top (GameOverCard saves it)
    public int GetFinalScore() => GetSubtotal() + GetGunBonus();

    public int GetRawScore() => rawScore;
}
