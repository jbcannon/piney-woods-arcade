using UnityEngine;
using UnityEngine.UI;

public class ScopeController : MonoBehaviour
{
    [Header("References")]
    public Camera mainCamera;
    public RectTransform scopeRoot;
    public CanvasGroup vignetteGroup;
    public CanvasGroup reticleGroup;

    [Header("Zoom")]
    public float normalFOV = 5f;
    public float scopedFOV = 2f;
    public float zoomSpeed = 8f;

    [Header("Mouse Aiming")]
    public float mouseSensitivity = 150f;

    [Header("Sway")]
    public float swayAmount = 30f;
    public float swaySpeed = 0.8f;
    public float swayFatigueRate = 0.15f;
    public float maxFatigueMultiplier = 2.5f;

    [Header("Breath Hold")]
    public float breathHoldDuration = 2f;
    public float breathRecoveryDuration = 4f;
    public float breathHoldSwayReduction = 0.1f;

    [Header("Camera Tracking")]
    public float cameraTrackSpeed = 5f;

    [Header("Deer Alert")]
    public float fastMoveThreshold = 60f;
    public float alertRadius = 8f;

    public bool IsScoped { get; private set; }
    public bool IsHoldingBreath { get; private set; }

    private float targetFOV;
    private float swayFatigue = 1f;
    private float breathHoldTimer = 0f;
    private bool inRecovery = false;
    private float noiseOffsetX;
    private float noiseOffsetY;
    private Vector2 lastScopePos;
    private float scopeAlpha = 0f;
    private Vector2 aimPosition;
    private Vector3 defaultCameraPosition;

    void Start()
    {
        targetFOV = normalFOV;
        noiseOffsetX = Random.Range(0f, 100f);
        noiseOffsetY = Random.Range(0f, 100f);
        SetScopeAlpha(0f);
        breathHoldTimer = breathHoldDuration;
        defaultCameraPosition = mainCamera.transform.position;
    }

    void Update()
    {
        HandleInput();
        HandleZoom();
        if (IsScoped)
        {
            HandleSway();
            HandleFatigue();
            CheckDeerAlert();
            HandleCameraTracking();
        }
        else
        {
            HandleCameraTracking();
        }
        UpdateScopeVisibility();
    }

    void HandleInput()
    {
        if (Input.GetMouseButtonDown(1))
        {
            IsScoped = true;
            targetFOV = scopedFOV;
            Vector2 mousePos = Input.mousePosition;
            Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
            aimPosition = mousePos - screenCenter;
        }

        if (Input.GetMouseButtonUp(1))
        {
            IsScoped = false;
            IsHoldingBreath = false;
            targetFOV = normalFOV;
            aimPosition = Vector2.zero;
            scopeRoot.anchoredPosition = Vector2.zero;
        }

        if (IsScoped && !inRecovery)
        {
            if (Input.GetKeyDown(KeyCode.Space))
                IsHoldingBreath = true;
            if (Input.GetKeyUp(KeyCode.Space))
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
                IsHoldingBreath = false;
                inRecovery = true;
                breathHoldTimer = breathRecoveryDuration;
            }
        }

        if (inRecovery)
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

    void HandleSway()
    {
        float time = Time.time * swaySpeed;
        float swayMult = IsHoldingBreath ? breathHoldSwayReduction : 1f;
        swayMult *= swayFatigue;

        float noiseX = (Mathf.PerlinNoise(time, noiseOffsetX) - 0.5f) * 2f;
        float noiseY = (Mathf.PerlinNoise(noiseOffsetY, time) - 0.5f) * 2f;
        Vector2 swayOffset = new Vector2(noiseX, noiseY) * swayAmount * swayMult;

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;
        aimPosition += new Vector2(mouseX, mouseY);

        aimPosition.x = Mathf.Clamp(aimPosition.x, -800f, 800f);
        aimPosition.y = Mathf.Clamp(aimPosition.y, -450f, 450f);

        scopeRoot.anchoredPosition = aimPosition + swayOffset;
    }

    void HandleCameraTracking()
    {
        if (IsScoped)
        {
            float worldUnitsPerPixel = (mainCamera.orthographicSize * 2f) / Screen.height;
            Vector3 targetPos = defaultCameraPosition + new Vector3(
                aimPosition.x * worldUnitsPerPixel,
                aimPosition.y * worldUnitsPerPixel,
                0f);
            mainCamera.transform.position = Vector3.Lerp(
                mainCamera.transform.position, targetPos,
                Time.deltaTime * cameraTrackSpeed);
        }
        else
        {
            mainCamera.transform.position = Vector3.Lerp(
                mainCamera.transform.position, defaultCameraPosition,
                Time.deltaTime * cameraTrackSpeed);
        }
    }

    void HandleFatigue()
    {
        if (!IsHoldingBreath)
        {
            swayFatigue = Mathf.Min(
                swayFatigue + swayFatigueRate * Time.deltaTime,
                maxFatigueMultiplier);
        }
        else
        {
            swayFatigue = Mathf.Max(
                swayFatigue - swayFatigueRate * Time.deltaTime, 1f);
        }
    }

    void CheckDeerAlert()
    {
        Vector2 currentPos = scopeRoot.anchoredPosition;
        float moveSpeed = (currentPos - lastScopePos).magnitude / Time.deltaTime;
        lastScopePos = currentPos;

        if (moveSpeed > fastMoveThreshold)
        {
            Collider2D[] nearby = Physics2D.OverlapCircleAll(
                mainCamera.transform.position, alertRadius);
            foreach (var col in nearby)
            {
                DeerController dc = col.GetComponent<DeerController>();
                if (dc != null) dc.TriggerHeadUp();
            }
        }
    }

    void UpdateScopeVisibility()
    {
        float targetAlpha = IsScoped ? 1f : 0f;
        scopeAlpha = Mathf.Lerp(scopeAlpha, targetAlpha, Time.deltaTime * 10f);
        SetScopeAlpha(scopeAlpha);
    }

    void SetScopeAlpha(float alpha)
    {
        vignetteGroup.alpha = alpha;
        reticleGroup.alpha = alpha;
    }
}