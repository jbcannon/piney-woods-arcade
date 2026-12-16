using UnityEngine;

// Turtle movement:
//  - Space = swim up (and play the flap animation)
//  - tilts nose up when rising, nose down when falling
//  - game over (hit kelp or leave the screen): tuck into shell, sink and spin,
//    and the world stops scrolling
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

    [Header("Game Over")]
    public float sinkSpeed = 1.2f;
    public float spinSpeed = 40f;         // degrees per second

    private Rigidbody2D rb;
    private TurtleAnimator anim;
    private Collider2D col;
    private TurtleBubbles bubbles;
    private TurtleSounds sounds;
    private bool isDead = false;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<TurtleAnimator>();
        bubbles = GetComponent<TurtleBubbles>();
        sounds = GetComponent<TurtleSounds>();
        col = GetComponent<Collider2D>();
    }

    void OnCollisionEnter2D(Collision2D other)
    {
        GameOver(true);
    }

    void Update()
    {
        if (isDead) return;

        // Space, a mouse click or a screen tap (phones turn taps into clicks)
        bool tap = Input.GetMouseButtonDown(0) && !TurtleReadyCard.OverArrow(Input.mousePosition);
        if (Input.GetKeyDown(KeyCode.Space) || tap)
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
            GameOver(false);
        }
    }

    void GameOver(bool hitKelp)
    {
        if (isDead) return;          // only once
        isDead = true;

        if (sounds != null) sounds.Crash(hitKelp);

        // tuck in, then sink slowly and spin
        if (anim != null) anim.PlayTuck();
        if (col != null) col.enabled = false;      // don't bump into kelp while sinking
        rb.gravityScale = 0f;
        rb.freezeRotation = false;                 // Freeze Rotation is on during play; let it spin now
        rb.linearVelocity = new Vector2(0f, -sinkSpeed);
        rb.angularVelocity = spinSpeed;

        // stop the world scrolling
        KelpSpawner spawner = FindFirstObjectByType<KelpSpawner>();
        if (spawner != null)
        {
            spawner.scrollSpeed = 0f;
            spawner.speedIncreaseRate = 0f;
            spawner.enabled = false;
        }

        ScoreManager.instance.ShowGameOver();
    }
}
