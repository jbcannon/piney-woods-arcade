using UnityEngine;
using System.Collections;

public class GunController : MonoBehaviour
{
    [Header("Aim")]
    public float rotateSpeed = 120f;
    public float minAngle = 5f;
    public float maxAngle = 88f;

    [Header("Reload")]
    public float autoReloadTimePerShell = 1.25f;
    public float manualReloadTimePerShell = 1.25f;
    private bool isReloading = false;

    [Header("Firing")]
    public GameObject pelletPrefab;
    public Transform muzzlePoint;
    public float pelletSpeed = 18f;
    public float pelletRange = 12f;
    public float fireRate = 0.5f;
    public int pelletCount = 9;
    public float spreadAngle = 22f;

    [Header("Shell Casings")]
    public GameObject shellCasingPrefab;
    public float shellEjectX = 3f;
    public float shellEjectYMin = 3f;
    public float shellEjectYMax = 6f;
    public float shellSpinMin = 200f;
    public float shellSpinMax = 500f;

    [Header("Effects")]
    public ParticleSystem muzzleFlash;
    
    [Header("References")]
    public SpriteRenderer playerSprite;

    [Header("Gun Sprite")]
    public SpriteRenderer gunSprite;  // drag GunSprite in here

    [Header("Shoulder")]
    public float shoulderX = -0.333f;  // Gun local x when facing right; mirrored when facing left
    public SpriteRenderer farArmSprite; // back arm (child of Gun, drawn behind the body)

    [Header("Head")]
    public Transform head;              // Head child of Player, pivot at the neck
    public SpriteRenderer headSprite;
    public float headFollow = 0.4f;     // head tilt = this x aim angle...
    public float headMax = 30f;         // ...capped at this many degrees

    private bool facingRight = true;
    private float currentAngle = 45f;
    private float nextFireTime;

    private void Update()
    {
        if (FieldNoteCard.IsOpen) return;        // ready card or pause: hold still

        UpdateFacing();

        if (!isReloading)
            AimAtMouse();   // only aim when not reloading
        else
            HoldReloadPose();   // keep the gun pointed down on whichever side we face

        HandleFiring();
    }

    private void UpdateFacing()
    {
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);

        if (mouseWorld.x < transform.position.x && facingRight)
        {
            facingRight = false;
            if (playerSprite != null) playerSprite.flipX = true;
        }
        else if (mouseWorld.x > transform.position.x && !facingRight)
        {
            facingRight = true;
            if (playerSprite != null) playerSprite.flipX = false;
        }

        // Keep the Gun on the hunter's shoulder: mirror its local x with the body
        Vector3 gunLocal = transform.localPosition;
        gunLocal.x = facingRight ? shoulderX : -shoulderX;
        transform.localPosition = gunLocal;

        // Always set flipY based on current facing - can never get out of sync
        if (gunSprite != null) gunSprite.flipY = !facingRight;
        if (farArmSprite != null) farArmSprite.flipY = !facingRight;
        if (headSprite != null) headSprite.flipX = !facingRight;

        // After setting facingRight, adjust muzzle point Y
        if (muzzlePoint != null)
        {
            Vector3 muzzleLocal = muzzlePoint.localPosition;
            muzzleLocal.y = facingRight ? Mathf.Abs(muzzleLocal.y) : -Mathf.Abs(muzzleLocal.y);
            muzzlePoint.localPosition = muzzleLocal;
        }


    }

    private void AimAtMouse()
    {
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mouseWorld.z = 0f;

        Vector2 dir = (mouseWorld - transform.position).normalized;
        float rawAngle = Mathf.Atan2(dir.y, Mathf.Abs(dir.x)) * Mathf.Rad2Deg;
        float targetAngle = Mathf.Clamp(rawAngle, minAngle, maxAngle);

        currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, rotateSpeed * Time.deltaTime);

        float finalAngle = facingRight ? currentAngle : 180f - currentAngle;
        transform.rotation = Quaternion.Euler(0f, 0f, finalAngle);

        // Head looks up with the gun
        if (head != null)
        {
            float tilt = Mathf.Min(headMax, currentAngle * headFollow);
            head.localRotation = Quaternion.Euler(0f, 0f, facingRight ? tilt : -tilt);
        }
    }

    // Gun points down and forward while reloading. Set every frame so turning
    // around mid-reload keeps the gun on the correct side.
    private void HoldReloadPose()
    {
        float reloadAngle = facingRight ? -45f : 180f + 45f;
        transform.rotation = Quaternion.Euler(0f, 0f, reloadAngle);
    }

    private void HandleFiring()
    {
        // No shooting on the click that closes the ready card, or after the round ends
        if (FieldNoteCard.ClosedFrame == Time.frameCount) return;
        if (GameOverManager.Instance != null && GameOverManager.Instance.IsOver) return;

        // Click (not on a UI button) or Space
        bool overUI = UnityEngine.EventSystems.EventSystem.current != null &&
                      UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
        bool shootPressed = (Input.GetMouseButtonDown(0) && !overUI) || GameKeys.Pressed(GameKeys.Shoot);

        // Manual reload with R key
        if (GameKeys.Pressed(GameKeys.Reload) && !isReloading &&
            HUDManager.Instance.GetShellsInChamber() < 3)
        {
            StartCoroutine(ManualReload());
            return;
        }
        
        if (isReloading)
        {
            if (shootPressed) DoveHuntAudio.Instance?.Empty();   // dry click mid-reload
            return;
        }

        if (HUDManager.Instance != null && HUDManager.Instance.GetShellsInChamber() <= 0)
        {
            StartCoroutine(Reload());
            return;
        }

        if (shootPressed && Time.time >= nextFireTime)
        {
            if (HUDManager.Instance != null && !HUDManager.Instance.TryShoot())
                return;

            Fire();
            nextFireTime = Time.time + fireRate;
        }
    }

    private IEnumerator ManualReload()
    {
        isReloading = true;
        int shellsNeeded = HUDManager.Instance.chamberSize - HUDManager.Instance.GetShellsInChamber();
        float delay = shellsNeeded * manualReloadTimePerShell;
        DoveHuntAudio.Instance?.Reload(shellsNeeded, manualReloadTimePerShell);
        // Point gun down while reloading
        float reloadAngle = facingRight ? -45f : 180f + 45f;
        transform.rotation = Quaternion.Euler(0f, 0f, reloadAngle);
        yield return new WaitForSeconds(delay);
        HUDManager.Instance?.Reload();
        isReloading = false;
    }


    private IEnumerator Reload()
    {
        isReloading = true;
        int shellsNeeded = HUDManager.Instance.chamberSize - HUDManager.Instance.GetShellsInChamber();
        float delay = shellsNeeded * autoReloadTimePerShell;
        DoveHuntAudio.Instance?.Reload(shellsNeeded, autoReloadTimePerShell);

        // Point gun down while reloading
        float reloadAngle = facingRight ? -45f : 180f + 45f;
        transform.rotation = Quaternion.Euler(0f, 0f, reloadAngle);

        yield return new WaitForSeconds(delay);

        HUDManager.Instance?.Reload();
        isReloading = false;
    }

    private void Fire()
    {
        DoveHuntScoreManager.Instance?.NewVolley(); 
        
        if (pelletPrefab == null || muzzlePoint == null) return;

        Vector2 fireDir = (muzzlePoint.position - transform.position).normalized;
        float baseAngle = Mathf.Atan2(fireDir.y, fireDir.x) * Mathf.Rad2Deg;
        float halfSpread = spreadAngle / 2f;

        for (int i = 0; i < pelletCount; i++)
        {
            float randomAngle = baseAngle + Random.Range(-halfSpread, halfSpread);
            float rad = randomAngle * Mathf.Deg2Rad;
            Vector2 pelletDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            // Each pellet gets slightly different speed and range
            float randomSpeed = pelletSpeed * Random.Range(0.85f, 1.15f);
            float randomRange = pelletRange * Random.Range(0.75f, 1.25f);

            GameObject p = Instantiate(pelletPrefab, muzzlePoint.position, Quaternion.identity);
            Pellet pellet = p.GetComponent<Pellet>();
            if (pellet != null)
                pellet.Initialize(pelletDir, randomSpeed, randomRange);
        }

        // Eject a shell casing
        EjectShell();

        DoveHuntAudio.Instance?.Shot();
        if (HUDManager.Instance != null && HUDManager.Instance.GetShellsInChamber() > 0)
            DoveHuntAudio.Instance?.PumpAfterShot();     // rack the next shell (not after the last one)

        // Trigger muzzle flash (old particles, plus the pixel flash that actually reads)
        if (muzzleFlash != null) muzzleFlash.Play();
        StartCoroutine(PixelFlash(baseAngle));
        MuzzleSmoke.Spawn(muzzlePoint.position, fireDir);
        DoveController.FlareFromShot(muzzlePoint.position, fireDir);   // nearby birds dodge
    }

    // 7x5 pixel burst at the barrel tip, two frames, gone in about 0.08 s
    private static readonly System.Collections.Generic.Dictionary<char, Color32> FlashColors =
        new System.Collections.Generic.Dictionary<char, Color32>
        {
            { 'W', new Color32(255, 250, 225, 255) },
            { 'y', new Color32(255, 205, 70, 255) },
            { 'o', new Color32(240, 130, 40, 255) },
        };
    private static readonly string[] FlashBig =
    {
        "..o.o..",
        ".oyWyo.",
        "yWWWWWy",
        ".oyWyo.",
        "..o.o..",
    };
    private static readonly string[] FlashSmall =
    {
        ".......",
        "..o.o..",
        ".yWWy..",
        "..o.o..",
        ".......",
    };

    private System.Collections.IEnumerator PixelFlash(float angle)
    {
        GameObject g = new GameObject("PixelFlash");
        g.transform.SetParent(muzzlePoint, false);
        g.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        SpriteRenderer r = g.AddComponent<SpriteRenderer>();
        r.sortingOrder = 11;
        r.sprite = DoveHuntPixels.Make("flashBig", FlashBig, FlashColors, new Vector2(0.05f, 0.5f));
        yield return new WaitForSeconds(0.05f);
        r.sprite = DoveHuntPixels.Make("flashSmall", FlashSmall, FlashColors, new Vector2(0.05f, 0.5f));
        yield return new WaitForSeconds(0.04f);
        Destroy(g);
    }

    private void EjectShell()
    {
        if (shellCasingPrefab == null) return;

        GameObject shell = Instantiate(shellCasingPrefab, muzzlePoint.position, Quaternion.identity);
        ShellCasing sc = shell.GetComponent<ShellCasing>();

        if (sc != null)
        {
            float ejectX = facingRight ? -shellEjectX : shellEjectX;
            float ejectY = Random.Range(shellEjectYMin, shellEjectYMax);
            float spin = Random.Range(shellSpinMin, shellSpinMax) * (facingRight ? 1f : -1f);

            sc.Initialize(new Vector2(ejectX, ejectY), spin);
        }
    }
}