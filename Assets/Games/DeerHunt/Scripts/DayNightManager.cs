using UnityEngine;
using UnityEngine.Events;

public class DayNightManager : MonoBehaviour
{
    public static DayNightManager Instance;

    [Header("Background Renderers")]
    public SpriteRenderer backgroundA;
    public SpriteRenderer backgroundB;

    [Header("Day Phases")]
    public Sprite spriteNight;
    public Sprite spriteDawn;
    public Sprite spriteMidday;
    public Sprite spriteDusk;

    [Header("Timing (seconds per phase)")]
    public float preNightDuration = 15f;
    public float dawnDuration = 60f;
    public float middayDuration = 40f;
    public float duskDuration = 60f;
    public float transitionDuration = 4f;

    [Header("Events")]
    public UnityEvent onNightfall;

    public enum TimePhase { PreNight, Dawn, Midday, Dusk, Night }
    public TimePhase CurrentPhase { get; private set; }

    private Sprite[] phases;
    private int currentIndex = 0;
    private float phaseTimer = 0f;
    private float transitionTimer = 0f;
    private bool transitioning = false;
    private bool gameOver = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        phases = new Sprite[] { spriteNight, spriteDawn, spriteMidday, spriteDusk, spriteNight };
        backgroundA.sprite = phases[0];
        backgroundB.color = new Color(1, 1, 1, 0);
        CurrentPhase = TimePhase.PreNight;
        phaseTimer = preNightDuration;
    }

    void Update()
    {
        if (gameOver) return;

        if (transitioning)
        {
            transitionTimer += Time.deltaTime;
            float t = Mathf.Clamp01(transitionTimer / transitionDuration);
            backgroundB.color = new Color(1, 1, 1, t);

            if (t >= 1f)
            {
                backgroundA.sprite = backgroundB.sprite;
                backgroundA.color = Color.white;
                backgroundB.color = new Color(1, 1, 1, 0);
                transitioning = false;
            }
            return;
        }

        phaseTimer -= Time.deltaTime;
        if (phaseTimer <= 0f)
            AdvancePhase();
    }

    void AdvancePhase()
    {
        currentIndex++;

        if (currentIndex >= phases.Length)
        {
            gameOver = true;
            CurrentPhase = TimePhase.Night;
            onNightfall.Invoke();
            return;
        }

        CurrentPhase = (TimePhase)currentIndex;

        backgroundB.sprite = phases[currentIndex];
        backgroundB.color = new Color(1, 1, 1, 0);
        transitionTimer = 0f;
        transitioning = true;

        phaseTimer = currentIndex == 1 ? dawnDuration :
                     currentIndex == 2 ? middayDuration :
                     currentIndex == 3 ? duskDuration : 0f;
    }
}