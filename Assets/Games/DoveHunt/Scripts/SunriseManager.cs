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

    [Tooltip("Progress (0-1) where each phase starts. Phase 1 is short so the dark start doesn't drag.")]
    public float[] phaseStarts = { 0f, 0.08f, 0.3f, 0.55f, 0.8f };

    private int currentPhase = 0;
    public int CurrentPhase => currentPhase;   // 0 = predawn ... 4 = morning (BackgroundDoves reads it)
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
        // The sky follows the round clock only, so the morning is the same length every time
        if (DoveHuntScoreManager.Instance == null) return;
        float progress = DoveHuntScoreManager.Instance.GetClockProgress();

        // Which phase should we be showing? The last start point we've passed.
        int targetPhase = 0;
        for (int i = 1; i < phaseStarts.Length && i < phases.Length; i++)
            if (progress >= phaseStarts[i]) targetPhase = i;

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