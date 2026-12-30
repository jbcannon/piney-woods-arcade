using UnityEngine;

// Turtle movement:
//  - Space = swim up (and play the flap animation)
//  - tilts nose up when rising, nose down when falling
//  - one life: hit kelp or leave the screen and the turtle tucks into its shell, sinks and
//    spins, the world stops scrolling, and the run is over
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
    private KelpSpawner spawner;

    private bool isDead = false;
    private int cardHandled;              // last frame we checked for the ready card closing

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<TurtleAnimator>();
        bubbles = GetComponent<TurtleBubbles>();
        sounds = GetComponent<TurtleSounds>();
        col = GetComponent<Collider2D>();
        spawner = FindFirstObjectByType<KelpSpawner>();

        cardHandled = Time.frameCount;
    }

    void OnCollisionEnter2D(Collision2D other)
    {
        Die(true);
    }

    void Update()
    {
        if (FieldNoteCard.IsOpen) return;        // ready card or pause
        if (isDead) return;

        // the press that closed the ready card is also the first swim
        bool justStarted = FieldNoteCard.ClosedFrame > cardHandled;
        cardHandled = Time.frameCount;

        // Space, a mouse click or a screen tap (phones turn taps into clicks)
        bool tap = Input.GetMouseButtonDown(0);
        bool swimPressed = GameKeys.Pressed(GameKeys.Swim) || tap || justStarted;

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
            Die(false);
        }
    }

    void Die(bool hitKelp)
    {
        if (isDead) return;                        // only once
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
        if (spawner != null)
        {
            spawner.scrollSpeed = 0f;
            spawner.enabled = false;
        }

        ScoreManager.instance.ShowGameOver();
    }
}
