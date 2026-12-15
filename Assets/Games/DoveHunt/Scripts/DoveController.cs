using UnityEngine;

public class DoveController : MonoBehaviour
{
    public enum DoveState { Flying, Hit, Dead }

    [Header("Movement")]
    public float flySpeed = 3f;
    public float swoopAmplitude = 0.4f;   // height of the wave
    public float swoopFrequency = 1.2f;   // how fast it waves

    [Header("Ground")]
    public float groundY = -2.5f;

    // One look per dove type (male, female, juvenile). Each bird picks one at random.
    [System.Serializable]
    public class DoveLook
    {
        public Sprite up, mid, down, limp;
    }

    [Header("Art")]
    public DoveLook[] looks;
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
    private SpriteRenderer sr;

    public void Initialize(bool goingRight)
    {
        movingRight = goingRight;

        // Randomize each bird's individual characteristics
        float randomSpeed = flySpeed * Random.Range(0.75f, 1.25f);
        float randomAmplitude = swoopAmplitude * Random.Range(0.5f, 1.5f);
        float randomFrequency = swoopFrequency * Random.Range(0.7f, 1.3f);

        velocity = new Vector2(randomSpeed * (movingRight ? 1f : -1f), 0f);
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
        // Horizontal movement
        float newX = transform.position.x + velocity.x * Time.deltaTime;

        // Gentle sine wave on Y — each dove has a random phase offset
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

    private void UpdateHit()
    {
        velocity.y -= 9.8f * Time.deltaTime;
        transform.Translate(velocity * Time.deltaTime, Space.World);
        transform.Rotate(0f, 0f, 360f * Time.deltaTime * (movingRight ? -1f : 1f));

        if (transform.position.y <= groundY)
        {
            transform.position = new Vector3(transform.position.x, groundY, 0f);
            SetState(DoveState.Dead);
        }
    }

    private void UpdateDead()
    {
        if (stateTimer > 1.5f)
        {
            HUDManager.Instance?.RegisterKill();
            DoveHuntScoreManager.Instance?.RegisterKill();
            Destroy(gameObject);
        }
        Debug.Log("HUDManager null: " + (HUDManager.Instance == null));
    }

    private void SetState(DoveState next)
    {
        currentState = next;
        stateTimer = 0f;
    }

    public void GetHit()
    {
        if (currentState != DoveState.Flying) return;
        SetState(DoveState.Hit);
        if (look != null && sr != null) sr.sprite = look.limp;   // wings fold, falls limp
        StartCoroutine(HitFlash());
        velocity = new Vector2(velocity.x * 0.3f, 2f);
    }

    private System.Collections.IEnumerator HitFlash()
    {
        if (sr != null) sr.color = Color.white;
        yield return new WaitForSeconds(0.08f);
        if (sr != null) sr.color = new Color(0.4f, 0.4f, 0.4f);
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