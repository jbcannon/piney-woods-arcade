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
        UpdateFacing();

        if (!isReloading)
            AimAtMouse();   // only aim when not reloading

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

        // Always set flipY based on current facing — can never get out of sync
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

    private void HandleFiring()
    {
        // Manual reload with R key
        if (Input.GetKeyDown(KeyCode.R) && !isReloading &&
            HUDManager.Instance.GetShellsInChamber() < 3)
        {
            StartCoroutine(ManualReload());
            return;
        }
        
        if (isReloading) return;

        if (HUDManager.Instance != null && HUDManager.Instance.GetShellsInChamber() <= 0)
        {
            StartCoroutine(Reload());
            return;
        }

        if (Input.GetMouseButtonDown(0) && Time.time >= nextFireTime)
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

        // Trigger muzzle flash
        if (muzzleFlash != null) muzzleFlash.Play();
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