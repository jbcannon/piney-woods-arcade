using TMPro;
using UnityEngine;

// Rifle scope: right-click to scope, mouse to aim, Space to hold breath.
// Aim is a point in the world (aimWorld). The camera follows it while scoped,
// so you can pan across the whole plot. The reticle stays near screen center
// and never sits still. Its wobble is the sum of:
//   sway       slow Perlin drift, grows with fatigue the longer you stay scoped
//   breathing  slow up-and-down; holding your breath fades it out, then you pay with heavy breathing
//   heartbeat  a small thump every beat; heart rate rises with buck fever (bigger buck in the scope)
public class ScopeController : MonoBehaviour
{
    [Header("References")]
    public Camera mainCamera;
    public RectTransform scopeRoot;
    public CanvasGroup vignetteGroup;
    public CanvasGroup reticleGroup;
    public TMP_FontAsset hudFont;          // given to the heart meter

    [Header("Zoom")]
    public float normalFOV = 5f;
    public float scopedFOV = 0.9f;         // about 5.5x
    public float zoomSpeed = 8f;

    [Header("Mouse Aiming")]
    public float mouseSensitivity = 150f;
    public Vector2 aimMin = new Vector2(-8.5f, -4.5f);   // how far the scope can pan (world units)
    public Vector2 aimMax = new Vector2(8.5f, 3.5f);

    [Header("Sway")]
    public float swayAmount = 30f;
    public float swaySpeed = 0.8f;
    public float swayFatigueRate = 0.15f;
    public float maxFatigueMultiplier = 2.5f;

    [Header("Breathing")]
    public float breathAmount = 22f;       // canvas pixels, mostly up and down
    public float breathRate = 0.25f;       // breaths per second (one every 4 s)
    public float heavyBreathMultiplier = 2f;   // after holding too long

    [Header("Breath Hold")]
    public float breathHoldDuration = 2f;
    public float breathRecoveryDuration = 4f;
    public float breathHoldSwayReduction = 0.1f;

    [Header("Heartbeat")]
    public float restingBPM = 65f;
    public float maxBPM = 150f;
    public float beatKick = 8f;            // thump size at resting rate; grows with heart rate
    public float kickSettle = 14f;         // how fast the thump settles
    public float heartRiseRate = 12f;      // bpm per second when excited
    public float heartFallRate = 4f;       // bpm per second when calming
    public float holdBreathBPM = 12f;      // holding your breath raises heart rate a little

    [Header("Buck Fever (extra bpm when this deer is in the scope)")]
    public float feverRadius = 1.2f;       // world units around the reticle
    public float feverMonster = 75f;
    public float feverOkBuck = 40f;
    public float feverSpike = 15f;
    public float feverOther = 5f;

    [Header("Camera Tracking")]
    public float cameraTrackSpeed = 5f;

    [Header("Deer Alert")]
    public float fastMoveThreshold = 60f;  // mouse aim speed that makes deer look up
    public float alertRadius = 8f;

    public bool IsScoped { get; private set; }
    public bool IsHoldingBreath { get; private set; }
    public bool IsRecovering => inRecovery;
    public float HeartRate { get; private set; }
    public float BeatPulse { get; private set; }      // 1 on a beat, fades to 0
    public float ScopeAlpha => scopeAlpha;            // 0 unscoped, 1 fully scoped
    public Vector3 ScopeWorldPoint { get; private set; }
    public event System.Action OnBeat;                // fires on every heartbeat

    private float targetFOV;
    private float swayFatigue = 1f;
    private float breathHoldTimer;
    private bool inRecovery;
    private float breathWeight = 1f;       // 1 = normal breathing, 0 = held
    private float breathPhase;
    private float beatPhase;
    private Vector2 kickOffset;
    private Vector2 recoilOffset;
    private float noiseOffsetX, noiseOffsetY;
    private float scopeAlpha;
    private Vector2 aimWorld;
    private Vector2 mouseDelta;
    private Vector3 defaultCameraPosition;
    private Canvas canvas;

    void Start()
    {
        targetFOV = normalFOV;
        noiseOffsetX = Random.Range(0f, 100f);
        noiseOffsetY = Random.Range(0f, 100f);
        SetScopeAlpha(0f);
        breathHoldTimer = breathHoldDuration;
        defaultCameraPosition = mainCamera.transform.position;
        HeartRate = restingBPM;
        canvas = scopeRoot.GetComponentInParent<Canvas>();

        // scope add-ons live on this object; add them here so nothing needs wiring in the scene
        if (GetComponent<DeerRifle>() == null)
        {
            var rifle = gameObject.AddComponent<DeerRifle>();
            rifle.scope = this;
            rifle.font = hudFont;
        }
        if (GetComponent<HeartMeter>() == null)
        {
            var hm = gameObject.AddComponent<HeartMeter>();
            hm.scope = this;
            hm.font = hudFont;
        }
    }

    void Update()
    {
        HandleInput();
        HandleZoom();
        UpdateHeart();
        if (IsScoped)
        {
            HandleAim();
            HandleFatigue();
            CheckDeerAlert();
        }
        HandleCameraTracking();
        UpdateScopeVisibility();
        UpdateScopeWorldPoint();
    }

    void HandleInput()
    {
        if (Input.GetMouseButtonDown(1))
        {
            IsScoped = true;
            targetFOV = scopedFOV;
            // start aiming at whatever was under the mouse
            Vector3 m = mainCamera.ScreenToWorldPoint(new Vector3(
                Input.mousePosition.x, Input.mousePosition.y, -mainCamera.transform.position.z));
            aimWorld = ClampAim(m);
        }

        if (Input.GetMouseButtonUp(1))
        {
            IsScoped = false;
            IsHoldingBreath = false;
            targetFOV = normalFOV;
            scopeRoot.anchoredPosition = Vector2.zero;
        }

        if (IsScoped && !inRecovery)
        {
            if (Input.GetKeyDown(KeyCode.Space))
                IsHoldingBreath = true;
            if (Input.GetKeyUp(KeyCode.Space) && IsHoldingBreath)
            {
                IsHoldingBreath = false;
                breathHoldTimer = breathHoldDuration;
            }
        }

        if (IsHoldingBreath)
        {
            breathHoldTimer -= Time.deltaTime;
            if (breathHoldTimer <= 0f)
            {
                // held too long: gasp and breathe heavy for a while
                IsHoldingBreath = false;
                inRecovery = true;
                breathHoldTimer = breathRecoveryDuration;
            }
        }
        else if (inRecovery)
        {
            breathHoldTimer -= Time.deltaTime;
            if (breathHoldTimer <= 0f)
            {
                inRecovery = false;
                breathHoldTimer = breathHoldDuration;
            }
        }
    }

    void HandleZoom()
    {
        mainCamera.orthographicSize = Mathf.Lerp(
            mainCamera.orthographicSize, targetFOV, Time.deltaTime * zoomSpeed);
    }

    Vector2 ClampAim(Vector2 p)
    {
        return new Vector2(Mathf.Clamp(p.x, aimMin.x, aimMax.x), Mathf.Clamp(p.y, aimMin.y, aimMax.y));
    }

    // ---------- heart ----------

    void UpdateHeart()
    {
        float dt = Time.deltaTime;

        float target = restingBPM;
        if (IsScoped) target += BuckFever();
        if (IsHoldingBreath) target += holdBreathBPM;
        target = Mathf.Min(target, maxBPM);

        float rate = target > HeartRate ? heartRiseRate : heartFallRate;
        HeartRate = Mathf.MoveTowards(HeartRate, target, rate * dt);

        // beat timing
        beatPhase += HeartRate / 60f * dt;
        if (beatPhase >= 1f)
        {
            beatPhase -= 1f;
            BeatPulse = 1f;
            OnBeat?.Invoke();
            float strength = beatKick * (HeartRate / restingBPM);
            kickOffset += new Vector2(Random.Range(-0.5f, 0.5f), 1f) * strength;
        }
        BeatPulse = Mathf.MoveTowards(BeatPulse, 0f, dt * 4f);
        kickOffset = Vector2.Lerp(kickOffset, Vector2.zero, dt * kickSettle);
        recoilOffset = Vector2.Lerp(recoilOffset, Vector2.zero, dt * 5f);
    }

    // Extra heart rate from the most exciting deer near the reticle.
    float BuckFever()
    {
        float best = 0f;
        foreach (var col in Physics2D.OverlapCircleAll(ScopeWorldPoint, feverRadius))
        {
            DeerController dc = col.GetComponent<DeerController>();
            if (dc == null) continue;
            float f = dc.deerClass switch
            {
                DeerController.DeerClass.MonsterBuck => feverMonster,
                DeerController.DeerClass.OkBuck => feverOkBuck,
                DeerController.DeerClass.Spike => feverSpike,
                _ => feverOther
            };
            best = Mathf.Max(best, f);
        }
        return best;
    }

    // ---------- aim ----------

    void HandleAim()
    {
        float dt = Time.deltaTime;

        // mouse moves the aim point in the world (scaled so it feels the same at any screen size)
        mouseDelta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * mouseSensitivity;
        float worldPerPixel = scopedFOV * 2f / 1080f;
        aimWorld = ClampAim(aimWorld + mouseDelta * worldPerPixel);

        // sway
        float time = Time.time * swaySpeed;
        float swayMult = (IsHoldingBreath ? breathHoldSwayReduction : 1f) * swayFatigue;
        Vector2 sway = new Vector2(
            (Mathf.PerlinNoise(time, noiseOffsetX) - 0.5f) * 2f,
            (Mathf.PerlinNoise(noiseOffsetY, time) - 0.5f) * 2f) * swayAmount * swayMult;

        // breathing: fades out while holding, heavy while recovering
        float wantBreath = IsHoldingBreath ? 0f : inRecovery ? heavyBreathMultiplier : 1f;
        breathWeight = Mathf.MoveTowards(breathWeight, wantBreath, dt * 2f);
        float rate = inRecovery ? breathRate * 1.8f : breathRate;
        breathPhase += rate * dt;
        float b = Mathf.Sin(breathPhase * Mathf.PI * 2f);
        Vector2 breath = new Vector2(b * 0.25f, b) * breathAmount * breathWeight;

        // reticle wobbles around screen center; the camera does the panning
        scopeRoot.anchoredPosition = sway + breath + kickOffset + recoilOffset;
    }

    // Rifle recoil: the scope jumps up and settles back.
    public void Recoil(float amount)
    {
        recoilOffset += new Vector2(Random.Range(-0.2f, 0.2f), 1f) * amount;
    }

    void HandleCameraTracking()
    {
        Vector3 targetPos = IsScoped
            ? new Vector3(aimWorld.x, aimWorld.y, defaultCameraPosition.z)
            : defaultCameraPosition;
        mainCamera.transform.position = Vector3.Lerp(
            mainCamera.transform.position, targetPos, Time.deltaTime * cameraTrackSpeed);
    }

    void HandleFatigue()
    {
        if (!IsHoldingBreath)
            swayFatigue = Mathf.Min(swayFatigue + swayFatigueRate * Time.deltaTime, maxFatigueMultiplier);
        else
            swayFatigue = Mathf.Max(swayFatigue - swayFatigueRate * Time.deltaTime, 1f);
    }

    // Only your own fast mouse moves alert deer, not sway or heartbeat.
    void CheckDeerAlert()
    {
        float moveSpeed = mouseDelta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        if (moveSpeed <= fastMoveThreshold) return;

        foreach (var col in Physics2D.OverlapCircleAll(mainCamera.transform.position, alertRadius))
        {
            DeerController dc = col.GetComponent<DeerController>();
            if (dc != null) dc.TriggerHeadUp();
        }
    }

    // Where the reticle center is in the world (used for buck fever, and for shooting next).
    void UpdateScopeWorldPoint()
    {
        Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(uiCam, scopeRoot.position);
        Vector3 w = mainCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -mainCamera.transform.position.z));
        ScopeWorldPoint = new Vector3(w.x, w.y, 0f);
    }

    void UpdateScopeVisibility()
    {
        scopeAlpha = Mathf.Lerp(scopeAlpha, IsScoped ? 1f : 0f, Time.deltaTime * 10f);
        SetScopeAlpha(scopeAlpha);
    }

    void SetScopeAlpha(float alpha)
    {
        vignetteGroup.alpha = alpha;
        reticleGroup.alpha = alpha;
    }
}
