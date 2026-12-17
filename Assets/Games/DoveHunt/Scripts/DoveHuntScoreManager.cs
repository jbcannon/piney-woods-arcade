using System;
using UnityEngine;
using TMPro;

public class DoveHuntScoreManager : MonoBehaviour
{
    public static DoveHuntScoreManager Instance;

    [Header("Score Values")]
    public int killValue = 1000;
    public int shellPickupValue = 25;
    public int doubleShotBonus = 250;     // two doves with one shot (easy when they cluster)
    public int quickPairBonus = 500;      // two separate shots, two kills, within quickKillWindow (harder)
    public int tripleBonus = 750;         // three kills in a row, each within quickKillWindow
    public float quickKillWindow = 2f;    // seconds allowed between kills in a streak

    [Header("Clock")]
    public float clockSeconds = 150f;     // 2:30. The morning ends when it runs out.
    public TextMeshProUGUI clockText;     // leave empty: one is made at the top of the screen
    public int warningSeconds = 10;       // clock turns red for the last few seconds

    [Header("End Bonuses")]
    public int bagFullBonus = 2000;       // filled the bag limit before time or shells ran out
    public int timeBonusPerSecond = 20;
    public int ammoBonusPerShell = 100;

    [Header("High Score")]
    public string highScoreKey = "HighScore_DoveHunt";

    [Header("Pop-ups")]
    public Color comboColor = new Color(1f, 0.85f, 0.2f);
    public Color pickupColor = Color.white;
    public float comboFontSize = 40f;
    public float pickupFontSize = 32f;
    public float comboDelay = 0.35f;     // combos pop a beat after the +1000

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
    private int popupsThisFrame;
    private int popupFrame = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        timeLeft = clockSeconds;
    }

    private void Start()
    {
        if (clockText == null) MakeClockText();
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
        if (clockText == null) return;
        clockText.text = FormatTime(timeLeft);
        clockText.color = timeLeft <= warningSeconds ? new Color(1f, 0.35f, 0.3f) : Color.white;
    }

    // Copies the shells counter text (same font and size) and pins it to the top center.
    private void MakeClockText()
    {
        TextMeshProUGUI source = HUDManager.Instance != null ? HUDManager.Instance.shotsText : null;
        Canvas canvas = source != null ? source.canvas.rootCanvas : null;
        if (source == null || canvas == null) return;

        clockText = Instantiate(source, canvas.transform);
        clockText.name = "ClockText";
        clockText.raycastTarget = false;
        clockText.alignment = TextAlignmentOptions.Center;
        RectTransform rt = clockText.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -30f);
        rt.sizeDelta = new Vector2(400f, 80f);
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
        ShowPopup("+" + killValue, worldPos, pickupColor, pickupFontSize, 0);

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
        eventPos = worldPos;
        AddBonus("SHELL", shellPickupValue);
        HUDManager.Instance?.RefreshScore();
    }

    private void AddBonus(string label, int points)
    {
        rawScore += points;
        OnBonus?.Invoke(label, points);
        if (label == "SHELL")
            ShowPopup("+" + points, eventPos, pickupColor, pickupFontSize, 0);
        else
            StartCoroutine(ShowLater(label + " +" + points, eventPos));
    }

    private System.Collections.IEnumerator ShowLater(string message, Vector3 pos)
    {
        yield return new WaitForSeconds(comboDelay);
        ShowPopup(message, pos, comboColor, comboFontSize, 1);
    }

    // Floating label at a world position. Several in the same frame stack upward.
    private void ShowPopup(string message, Vector3 worldPos, Color color, float fontSize, int row)
    {
        TextMeshProUGUI source = HUDManager.Instance != null ? HUDManager.Instance.shotsText : null;
        if (source == null || Camera.main == null) return;
        Canvas canvas = source.canvas.rootCanvas;

        if (popupFrame != Time.frameCount) { popupFrame = Time.frameCount; popupsThisFrame = 0; }
        int stack = popupsThisFrame++ + row;       // combos start one row above the +1000

        TextMeshProUGUI t = Instantiate(source, canvas.transform);
        t.name = "Popup";
        t.raycastTarget = false;
        t.text = message;
        t.color = color;
        t.fontSize = fontSize;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.outlineWidth = 0.25f;                        // dark edge so it reads on any sky
        t.outlineColor = new Color32(30, 25, 40, 255);
        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(600f, 80f);

        RectTransform canvasRect = (RectTransform)canvas.transform;
        Vector2 screen = Camera.main.WorldToScreenPoint(worldPos);
        Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, uiCam, out Vector2 local);

        // keep it on screen
        Vector2 half = canvasRect.rect.size * 0.5f;
        local.x = Mathf.Clamp(local.x, -half.x + 220f, half.x - 220f);
        local.y = Mathf.Clamp(local.y + 40f + stack * 55f, -half.y + 150f, half.y - 120f);

        t.gameObject.AddComponent<DoveHuntPopup>().Begin(local);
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

    // Score + bag bonus + time bonus + ammo bonus, then the gun bonus on top. Saves the high score.
    public int CalculateFinalScore()
    {
        int finalScore = GetSubtotal() + GetGunBonus();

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
