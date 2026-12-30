using UnityEngine;

public class DoveController : MonoBehaviour
{
    public enum DoveState { Flying, Hit, Dead }

    [Header("Movement")]
    public float flySpeed = 3f;
    public float swoopAmplitude = 0.4f;   // height of the wave
    public float swoopFrequency = 1.2f;   // how fast it waves

    [Header("Jinks (unpredictable turns)")]
    public float jinkEveryMin = 0.35f;     // seconds between changes of mind
    public float jinkEveryMax = 1.1f;
    public float jinkClimb = 2.8f;        // fastest climb or dive, units per second
    public float jinkSpeed = 0.5f;        // speed can change by +/- this fraction
    public float jinkEase = 8f;           // how quickly it swings into the new path
    public float minFlyY = 0f;            // keeps jinks inside the sky
    public float maxFlyY = 3.1f;          // plus the wave, this stays just under the score strip

    [Header("Flare (dodge when a shot goes by)")]
    public float flareRadius = 3f;        // doves this close to the shot's path flare
    public float flareDelay = 0.25f;      // reaction time, so on-target birds still get hit
    public float flareClimb = 4.5f;       // climb or dive speed away from the shot
    public float flareSpeed = 1.7f;       // speed multiplier while flaring
    public float flareTime = 0.9f;        // how long the flare lasts
    public float flareEase = 18f;         // much snappier than a normal jink

    // Every flying dove, so a shot can warn them all
    private static readonly System.Collections.Generic.List<DoveController> all =
        new System.Collections.Generic.List<DoveController>();

    [Header("Limp fall")]
    public float fallGravity = 9.8f;
    public float airDrag = 1.5f;          // sideways slowdown while falling
    public float spinMin = 200f, spinMax = 500f;   // tumble speed (degrees/s) right after the hit
    public float spinDecay = 0.8f;        // tumble winds down as it falls
    public float flopMin = 0.06f, flopMax = 0.16f; // seconds between floppy-wing frames
    public float bounce = 0.25f;          // one small bounce on landing
    private float spin, flopTimer;
    private bool bounced;

    [Header("Ground")]
    public float groundY = -2.5f;

    // One look per dove type (male, female, juvenile). Each bird picks one at random.
    [System.Serializable]
    public class DoveLook
    {
        public Sprite up, mid, down, limp;
        public Sprite fold, flopUp, flopDown;    // limp fall: wings tucked, loose wing up, loose wing down
    }

    [Header("Art")]
    public DoveLook[] looks;
    public Sprite hitFlash;               // solid white dove, shown for a blink when it is hit
    public float hitFlashTime = 0.08f;
    public float flapFps = 10f;           // wing frames per second (each bird varies +/-20%)

    private DoveLook look;
    private float flapTimer;
    private float myFlapFps;

    private DoveState currentState = DoveState.Flying;
    private bool movingRight;
    private Vector2 velocity;
    private float stateTimer;
    private float startY;         // baseline Y to wave around
    private float swoopOffset;    // random phase so not all doves wave in sync
    private float baseSpeed, speed, targetSpeed;   // horizontal speed (no sign)
    private float driftY, targetDriftY;            // climb (+) or dive (-) speed
    private float nextJink;
    private float ease;                            // current turn sharpness (jinkEase or flareEase)
    private SpriteRenderer sr;

    public void Initialize(bool goingRight)
    {
        movingRight = goingRight;

        // Randomize each bird's individual characteristics
        float randomSpeed = flySpeed * Random.Range(0.75f, 1.25f);
        float randomAmplitude = swoopAmplitude * Random.Range(0.5f, 1.5f);
        float randomFrequency = swoopFrequency * Random.Range(0.7f, 1.3f);

        velocity = new Vector2(randomSpeed * (movingRight ? 1f : -1f), 0f);
        baseSpeed = speed = targetSpeed = randomSpeed;
        ease = jinkEase;
        nextJink = Random.Range(jinkEveryMin, jinkEveryMax);
        startY = transform.position.y;
        swoopOffset = Random.Range(0f, Mathf.PI * 2f);

        // Store the randomized values for use in UpdateFlying
        swoopAmplitude = randomAmplitude;
        swoopFrequency = randomFrequency;

        sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.flipX = !movingRight;

        // Random look and wing speed for this bird
        if (looks != null && looks.Length > 0)
            look = looks[Random.Range(0, looks.Length)];
        myFlapFps = flapFps * Random.Range(0.8f, 1.2f);
        flapTimer = Random.Range(0f, 1f);      // so a flock doesn't flap in sync
    }

    private void Update()
    {
        stateTimer += Time.deltaTime;

        switch (currentState)
        {
            case DoveState.Flying: UpdateFlying(); break;
            case DoveState.Hit: UpdateHit(); break;
            case DoveState.Dead: UpdateDead(); break;
        }
    }

    private void UpdateFlying()
    {
        // Jink: every so often pick a new climb/dive and speed, then ease into it
        nextJink -= Time.deltaTime;
        if (nextJink <= 0f)
        {
            nextJink = Random.Range(jinkEveryMin, jinkEveryMax);
            targetDriftY = Random.Range(-jinkClimb, jinkClimb);
            targetSpeed = baseSpeed * Random.Range(1f - jinkSpeed, 1f + jinkSpeed);
            ease = jinkEase;                       // a flare (if any) is over
        }
        driftY = Mathf.MoveTowards(driftY, targetDriftY, ease * Time.deltaTime);
        speed = Mathf.MoveTowards(speed, targetSpeed, ease * Time.deltaTime);
        startY += driftY * Time.deltaTime;
        if (startY < minFlyY) { startY = minFlyY; targetDriftY = Mathf.Abs(targetDriftY); }
        if (startY > maxFlyY) { startY = maxFlyY; targetDriftY = -Mathf.Abs(targetDriftY); }
        velocity.x = speed * (movingRight ? 1f : -1f);

        // Horizontal movement
        float newX = transform.position.x + velocity.x * Time.deltaTime;

        // Gentle sine wave on Y - each dove has a random phase offset
        // so they don't all bob in sync
        float newY = startY + Mathf.Sin((stateTimer * swoopFrequency) + swoopOffset) * swoopAmplitude;

        transform.position = new Vector3(newX, newY, transform.position.z);

        // Wing flap: up, mid, down, mid
        if (look != null && sr != null)
        {
            flapTimer += Time.deltaTime * myFlapFps;
            int f = (int)flapTimer % 4;
            sr.sprite = f == 0 ? look.up : (f == 2 ? look.down : look.mid);
        }

        if (Mathf.Abs(transform.position.x) > 15f)
            Destroy(gameObject);
    }

    private void OnEnable() { all.Add(this); }
    private void OnDisable() { all.Remove(this); }

    // Called by the gun on every shot. Doves near the shot's path flare away from it.
    public static void FlareFromShot(Vector2 origin, Vector2 dir)
    {
        dir.Normalize();
        foreach (DoveController d in all.ToArray())
        {
            if (d.currentState != DoveState.Flying) continue;
            Vector2 toDove = (Vector2)d.transform.position - origin;
            float along = Vector2.Dot(toDove, dir);
            if (along < 0f) continue;                          // behind the gun
            Vector2 offPath = toDove - dir * along;            // from the shot's line to the dove
            if (offPath.magnitude > d.flareRadius) continue;
            float away = offPath.y >= 0f ? 1f : -1f;           // above the line climbs, below dives
            d.StartCoroutine(d.Flare(away));
        }
    }

    private System.Collections.IEnumerator Flare(float away)
    {
        yield return new WaitForSeconds(flareDelay);
        if (currentState != DoveState.Flying) yield break;    // got hit first
        targetDriftY = away * flareClimb;
        targetSpeed = baseSpeed * flareSpeed;
        ease = flareEase;
        nextJink = flareTime;                                  // next jink ends the flare
    }

    private void UpdateHit()
    {
        float dt = Time.deltaTime;
        velocity.y -= fallGravity * dt;
        velocity.x *= Mathf.Exp(-airDrag * dt);
        transform.Translate(velocity * dt, Space.World);
        spin *= Mathf.Exp(-spinDecay * dt);
        transform.Rotate(0f, 0f, spin * dt);

        // loose wings flop in the wind: swap frames at uneven times
        flopTimer -= dt;
        if (flopTimer <= 0f && look != null && sr != null && look.fold != null)
        {
            flopTimer = Random.Range(flopMin, flopMax);
            Sprite[] f = { look.fold, look.flopUp, look.flopDown };
            Sprite next = sr.sprite;
            while (next == sr.sprite) next = f[Random.Range(0, f.Length)];
            sr.sprite = next;
        }

        if (transform.position.y <= groundY)
        {
            transform.position = new Vector3(transform.position.x, groundY, 0f);
            if (!bounced && velocity.y < -2f)
            {
                velocity = new Vector2(velocity.x * 0.5f, -velocity.y * bounce);   // one little hop
                spin *= 0.3f;
                bounced = true;
                DoveHuntAudio.Instance?.Thud();
            }
            else
            {
                SetState(DoveState.Dead);
                if (look != null && sr != null && look.fold != null) sr.sprite = look.fold;   // lies still, wings tucked
                transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-12f, 12f));
                if (!bounced) DoveHuntAudio.Instance?.Thud();
            }
        }
    }

    private void UpdateDead()
    {
        if (stateTimer > 1.5f)
            Destroy(gameObject);          // the kill was already scored when it was hit
    }

    private void SetState(DoveState next)
    {
        currentState = next;
        stateTimer = 0f;
    }

    public void GetHit()
    {
        if (currentState != DoveState.Flying) return;
        if (GameOverManager.Instance != null && GameOverManager.Instance.IsOver) return;   // too late to count
        SetState(DoveState.Hit);
        if (look != null && sr != null) sr.sprite = look.flopUp != null ? look.flopUp : look.limp;   // goes limp
        StartCoroutine(HitFlash());
        velocity = new Vector2(velocity.x * 0.5f, 1.5f);   // small pop up, then it drops
        spin = (Random.value < 0.5f ? -1f : 1f) * Random.Range(spinMin, spinMax);
        flopTimer = hitFlashTime + Random.Range(flopMin, flopMax);   // the wings start flopping after the flash
        bounced = false;

        // Score right away (not when it lands) and puff feathers
        HUDManager.Instance?.RegisterKill();
        DoveHuntScoreManager.Instance?.RegisterKill(transform.position);
        FeatherBurst.Spawn(transform.position, sr != null ? sr.sortingOrder : 0);
    }

    private System.Collections.IEnumerator HitFlash()
    {
        if (sr == null) yield break;
        // White is a sprite's normal color, so a real flash needs an all-white picture of the bird
        Sprite limp = sr.sprite;
        if (hitFlash != null) sr.sprite = hitFlash;
        yield return new WaitForSeconds(hitFlashTime);
        if (hitFlash != null && sr.sprite == hitFlash) sr.sprite = limp;
        sr.color = new Color(0.4f, 0.4f, 0.4f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Pellet pellet = other.GetComponent<Pellet>();
        if (pellet != null)
        {
            Destroy(other.gameObject);
            GetHit();
        }
    }
}