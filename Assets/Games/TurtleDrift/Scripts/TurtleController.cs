using System.Collections;
using UnityEngine;

// Turtle movement:
//  - Space = swim up (and play the flap animation)
//  - tilts nose up when rising, nose down when falling
//  - losing a life (hit kelp or leave the screen): tuck into shell, sink and spin,
//    and the world stops scrolling
//  - lives left: kelp clears, the turtle floats back to its start spot and
//    waits for Space/tap, then the run picks up at the same speed and score
//  - no lives left: game over
public class TurtleController : MonoBehaviour
{
    [Header("Swimming")]
    public float swimForce = 5f;
    public float maxFallSpeed = -5f;
    public float topBoundary = 4f;
    public float bottomBoundary = -4f;

    [Header("Tilt")]
    public float tiltPerSpeed = 1.5f;     // degrees of tilt per unit of vertical speed
    public float maxTilt = 12f;           // never tilt more than this
    public float tiltSmoothing = 10f;     // higher = snappier

    [Header("Just for fun")]
    public float doubleTapTime = 0.3f;    // two Space presses closer than this = double tap
    [Range(0f, 1f)] public float fartChance = 0.35f;
    private float lastSwimTime = -10f;

    [Header("Lives")]
    public int lives = 3;
    public float respawnDelay = 1.5f;     // seconds of sinking before the turtle comes back
    public float hoverBobAmount = 0.15f;  // gentle bob while waiting for Space
    public float hoverBobSpeed = 3f;

    [Header("Game Over")]
    public float sinkSpeed = 1.2f;
    public float spinSpeed = 40f;         // degrees per second

    private Rigidbody2D rb;
    private TurtleAnimator anim;
    private Collider2D col;
    private TurtleBubbles bubbles;
    private TurtleSounds sounds;
    private KelpSpawner spawner;

    private bool isDead = false;          // sinking (or out of lives)
    private bool waitingToResume = false; // respawned, hovering until Space/tap
    private Vector3 startPos;
    private float startGravity;
    private float savedSpeed, savedSpeedRate;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<TurtleAnimator>();
        bubbles = GetComponent<TurtleBubbles>();
        sounds = GetComponent<TurtleSounds>();
        col = GetComponent<Collider2D>();
        spawner = FindFirstObjectByType<KelpSpawner>();

        startPos = transform.position;
        startGravity = rb.gravityScale;
        ScoreManager.instance.SetLives(lives);
    }

    void OnCollisionEnter2D(Collision2D other)
    {
        LoseLife(true);
    }

    void Update()
    {
        if (isDead) return;

        // Space, a mouse click or a screen tap (phones turn taps into clicks)
        bool tap = Input.GetMouseButtonDown(0) && !TurtleReadyCard.OverArrow(Input.mousePosition);
        bool swimPressed = Input.GetKeyDown(KeyCode.Space) || tap;

        if (waitingToResume)
        {
            // bob in place until the player is ready
            float bob = Mathf.Sin(Time.time * hoverBobSpeed) * hoverBobAmount;
            transform.position = startPos + new Vector3(0f, bob, 0f);
            if (!swimPressed) return;
            Resume();
        }

        if (swimPressed)
        {
            rb.linearVelocity = new Vector2(0, swimForce);
            if (anim != null) anim.PlayFlap();
            if (sounds != null) sounds.Swim();
            if (bubbles != null) bubbles.Puff();

            // quick double tap: sometimes the effort makes him toot
            if (Time.time - lastSwimTime < doubleTapTime && Random.value < fartChance)
            {
                if (bubbles != null) bubbles.Fart();
                if (sounds != null) sounds.Fart();
            }
            lastSwimTime = Time.time;
        }

        // cap how fast it falls
        if (rb.linearVelocity.y < maxFallSpeed)
        {
            rb.linearVelocity = new Vector2(0, maxFallSpeed);
        }

        // tilt with vertical speed
        float targetTilt = Mathf.Clamp(rb.linearVelocity.y * tiltPerSpeed, -maxTilt, maxTilt);
        rb.rotation = Mathf.LerpAngle(rb.rotation, targetTilt, Time.deltaTime * tiltSmoothing);

        Vector3 pos = transform.position;
        if (pos.y > topBoundary || pos.y < bottomBoundary)
        {
            LoseLife(false);
        }
    }

    void LoseLife(bool hitKelp)
    {
        if (isDead || waitingToResume) return;   // only once per life
        isDead = true;
        lives--;
        ScoreManager.instance.SetLives(lives);

        bool finalDeath = lives <= 0;
        if (sounds != null) sounds.Crash(hitKelp, finalDeath);

        // tuck in, then sink slowly and spin
        if (anim != null) anim.PlayTuck();
        if (col != null) col.enabled = false;      // don't bump into kelp while sinking
        rb.gravityScale = 0f;
        rb.freezeRotation = false;                 // Freeze Rotation is on during play; let it spin now
        rb.linearVelocity = new Vector2(0f, -sinkSpeed);
        rb.angularVelocity = spinSpeed;

        // stop the world scrolling (remember the speed so the next life picks up from here)
        if (spawner != null)
        {
            savedSpeed = spawner.scrollSpeed;
            savedSpeedRate = spawner.speedIncreaseRate;
            spawner.scrollSpeed = 0f;
            spawner.enabled = false;
        }

        if (finalDeath) ScoreManager.instance.ShowGameOver();
        else StartCoroutine(Respawn());
    }

    IEnumerator Respawn()
    {
        yield return new WaitForSeconds(respawnDelay);

        // clear all kelp so the turtle comes back to open water
        foreach (KelpMover kelp in FindObjectsByType<KelpMover>(FindObjectsSortMode.None))
            Destroy(kelp.gameObject);

        // back to the start spot, upright, swimming, frozen in place
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.rotation = 0f;
        rb.freezeRotation = true;
        transform.position = startPos;
        if (anim != null) anim.PlayIdle();

        isDead = false;
        waitingToResume = true;
    }

    void Resume()
    {
        waitingToResume = false;
        rb.gravityScale = startGravity;
        if (col != null) col.enabled = true;

        if (spawner != null)
        {
            spawner.scrollSpeed = savedSpeed;
            spawner.speedIncreaseRate = savedSpeedRate;
            spawner.enabled = true;
        }
    }
}
