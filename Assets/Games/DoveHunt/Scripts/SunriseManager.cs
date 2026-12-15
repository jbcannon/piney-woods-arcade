using System.Collections;
using UnityEngine;

public class SunriseManager : MonoBehaviour
{
    public static SunriseManager Instance;

    [Header("Backgrounds")]
    public SpriteRenderer background1;
    public SpriteRenderer background2;

    [Header("Sunrise Phases")]
    public Sprite[] phases;              // drag all 5 sprites in order here

    [Header("Transition")]
    public float fadeSpeed = 1f;         // how fast it crossfades

    private int currentPhase = 0;
    private bool isFading = false;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        // Set starting phase
        if (phases.Length > 0)
        {
            background1.sprite = phases[0];
            background1.color = Color.white;

            if (phases.Length > 1)
                background2.sprite = phases[1];

            background2.color = new Color(1f, 1f, 1f, 0f);
        }
    }

    private void Update()
    {
        UpdateProgress();
    }

    private void UpdateProgress()
    {
        if (HUDManager.Instance == null) return;

        int totalShots = HUDManager.Instance.GetTotalShots();
        int shotsFired = HUDManager.Instance.GetShotsFired();
        int bagLimit = HUDManager.Instance.bagLimit;
        int kills = HUDManager.Instance.GetKills();

        // Progress is whichever is higher
        float shotProgress = totalShots > 0 ? (float)shotsFired / totalShots : 0f;
        float killProgress = bagLimit > 0 ? (float)kills / bagLimit : 0f;
        float progress = Mathf.Max(shotProgress, killProgress);

        // Which phase should we be showing?
        // 0-0.2 = phase 1, 0.2-0.4 = phase 2, etc.
        int targetPhase = Mathf.Min(
            Mathf.FloorToInt(progress * phases.Length),
            phases.Length - 1);

        if (targetPhase > currentPhase && !isFading)
            StartCoroutine(FadeToNextPhase());
    }

    private IEnumerator FadeToNextPhase()
    {
        isFading = true;
        currentPhase++;

        if (currentPhase < phases.Length)
            background2.sprite = phases[currentPhase];

        // Only fade Background2 IN -- don't touch Background1
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * fadeSpeed;
            background2.color = new Color(1f, 1f, 1f, t);
            yield return null;
        }

        // Swap
        background1.sprite = background2.sprite;
        background1.color = Color.white;

        if (currentPhase + 1 < phases.Length)
            background2.sprite = phases[currentPhase + 1];

        background2.color = new Color(1f, 1f, 1f, 0f);

        isFading = false;
    }
}