using UnityEngine;

public class DeerController : MonoBehaviour
{
    public enum DeerType { Fawn, Doe, MatureDoe, ButtonBuck, YoungBuck, MatureBuck }
    public enum DeerState { Idle, Walking, HeadUp, Spooked, Hit, Dead }

    [Header("Identity")]
    public DeerType deerType;
    public float estimatedWeight;
    public DeerSpriteLibrary spriteLibrary;

    [Header("Sprites")]
    public SpriteRenderer spriteRenderer;
    public Sprite spriteIdle;
    public Sprite spriteHeadUp;
    public Sprite spriteDead;

    [Header("Movement")]
    public float walkSpeedMin = 0.5f;
    public float walkSpeedMax = 1.5f;
    public float spookSpeed = 8f;
    public float depthSpeedMin = 0.1f;
    public float depthSpeedMax = 0.3f;
    public float minScale = 0.6f;
    public float maxScale = 1.4f;
    public float minY = -2f;
    public float maxY = 0.5f;

    [Header("Behavior Timing")]
    public float idleTimeMin = 1f;
    public float idleTimeMax = 3f;
    public float walkTimeMin = 2f;
    public float walkTimeMax = 5f;
    public float headUpTimeMin = 1.5f;
    public float headUpTimeMax = 3.5f;
    public float randomHeadUpChance = 0.3f;
    public float randomHeadUpInterval = 5f;

    [Header("Knockback")]
    public float knockbackForce = 3f;
    public float knockbackUpward = 1.5f;

    public DeerState CurrentState { get; private set; }

    private float stateTimer;
    private float headUpCheckTimer;
    private Vector2 walkDirection;
    private float walkSpeed;
    private float depthDirection = 1f;
    private float depthSpeed;
    private Rigidbody2D rb;
    private bool isDead = false;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        AssignWeight();
        SetupFacing();
        EnterIdle();
        headUpCheckTimer = randomHeadUpInterval;

    }

    void Update()
    {
        if (isDead) return;

        stateTimer -= Time.deltaTime;

        switch (CurrentState)
        {
            case DeerState.Idle:
                headUpCheckTimer -= Time.deltaTime;
                if (headUpCheckTimer <= 0f)
                {
                    headUpCheckTimer = randomHeadUpInterval;
                    if (Random.value < randomHeadUpChance)
                    {
                        EnterHeadUp();
                        return;
                    }
                }
                if (stateTimer <= 0f)
                    EnterWalking();
                break;

            case DeerState.Walking:
                MoveDepth();
                transform.Translate(walkDirection * walkSpeed * Time.deltaTime);
                UpdateScaleFromDepth();
                CheckOffscreen();
                if (stateTimer <= 0f)
                    EnterIdle();
                break;

            case DeerState.HeadUp:
                if (stateTimer <= 0f)
                    EnterWalking();
                break;

            case DeerState.Spooked:
                transform.Translate(walkDirection * spookSpeed * Time.deltaTime);
                CheckOffscreen();
                break;
        }
    }

    void MoveDepth()
    {
        float newY = transform.position.y + depthDirection * depthSpeed * Time.deltaTime;
        if (newY > maxY || newY < minY)
        {
            depthDirection *= -1f;
            newY = Mathf.Clamp(newY, minY, maxY);
        }
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);
    }

    public void InitializeSprites()
    {
        if (spriteLibrary != null)
        {
            spriteIdle = spriteLibrary.GetIdle(deerType);
            spriteHeadUp = spriteLibrary.GetHeadUp(deerType);
            spriteDead = spriteLibrary.GetDead(deerType);
            spriteRenderer.sprite = spriteIdle;
        }
    }
    
    void UpdateScaleFromDepth()
    {
        float t = Mathf.InverseLerp(minY, maxY, transform.position.y);
        float s = Mathf.Lerp(minScale, maxScale, t);
        transform.localScale = new Vector3(
            walkDirection.x < 0 ? -s : s, s, 1f);
    }

    void EnterIdle()
    {
        CurrentState = DeerState.Idle;
        stateTimer = Random.Range(idleTimeMin, idleTimeMax);
        spriteRenderer.sprite = spriteIdle;
    }

    void EnterWalking()
    {
        CurrentState = DeerState.Walking;
        stateTimer = Random.Range(walkTimeMin, walkTimeMax);
        walkSpeed = Random.Range(walkSpeedMin, walkSpeedMax);
        depthSpeed = Random.Range(depthSpeedMin, depthSpeedMax);
        depthDirection = Random.value > 0.5f ? 1f : -1f;
        spriteRenderer.sprite = spriteIdle;
    }

    void EnterHeadUp()
    {
        CurrentState = DeerState.HeadUp;
        stateTimer = Random.Range(headUpTimeMin, headUpTimeMax);
        spriteRenderer.sprite = spriteHeadUp;
    }

    public void Spook()
    {
        if (isDead || CurrentState == DeerState.Spooked) return;
        CurrentState = DeerState.Spooked;
        // flee toward nearest horizontal edge
        walkDirection = transform.position.x > 0
            ? Vector2.right : Vector2.left;
        spriteRenderer.sprite = spriteIdle;
    }

    public void TriggerHeadUp()
    {
        if (isDead || CurrentState == DeerState.Spooked
            || CurrentState == DeerState.HeadUp) return;
        EnterHeadUp();
    }

    public void GetHit()
    {
        if (isDead) return;
        isDead = true;
        CurrentState = DeerState.Hit;
        spriteRenderer.sprite = spriteDead;

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            Vector2 force = new Vector2(
                Random.Range(-0.5f, 0.5f) * knockbackForce,
                knockbackUpward);
            rb.AddForce(force, ForceMode2D.Impulse);
            rb.angularVelocity = Random.Range(-200f, 200f);
        }

        Invoke(nameof(EnterDead), 1.2f);
    }

    void EnterDead()
    {
        CurrentState = DeerState.Dead;
        if (rb != null) rb.bodyType = RigidbodyType2D.Kinematic;
        spriteRenderer.sprite = spriteDead;
    }

    void SetupFacing()
    {
        // random initial walk direction
        walkDirection = Random.value > 0.5f ? Vector2.right : Vector2.left;
        float s = transform.localScale.x;
        transform.localScale = new Vector3(
            walkDirection.x < 0 ? -Mathf.Abs(s) : Mathf.Abs(s), s, 1f);
    }

    void AssignWeight()
    {
        estimatedWeight = deerType switch
        {
            DeerType.Fawn => Random.Range(40f, 70f),
            DeerType.Doe => Random.Range(80f, 120f),
            DeerType.MatureDoe => Random.Range(120f, 160f),
            DeerType.ButtonBuck => Random.Range(50f, 80f),
            DeerType.YoungBuck => Random.Range(90f, 130f),
            DeerType.MatureBuck => Random.Range(140f, 200f),
            _ => 100f
        };
    }

    void CheckOffscreen()
    {
        if (Mathf.Abs(transform.position.x) > 12f)
            Destroy(gameObject);
    }

    public void FaceRight()
    {
        walkDirection = Vector2.right;
    }

    public void FaceLeft()
    {
        walkDirection = Vector2.left;
    }
}