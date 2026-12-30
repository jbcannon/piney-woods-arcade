using UnityEngine;

public class ShellCasing : MonoBehaviour
{
    [Header("Physics")]
    public float leftBound = -9f;
    public float rightBound = 9f;
    public float groundY = -2.5f;

    [Header("Pickup")]
    public float pickupRadius = 0.5f;

    private Rigidbody2D rb;
    private bool hasLanded = false;

    public void Initialize(Vector2 ejectVelocity, float spin)
    {
        rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = ejectVelocity;
        rb.AddTorque(spin, ForceMode2D.Impulse);
    }

    private void Update()
    {
        // Keep within screen bounds
        Vector3 pos = transform.position;

        if (pos.x < leftBound)
        {
            pos.x = leftBound;
            rb.linearVelocity = new Vector2(Mathf.Abs(rb.linearVelocity.x) * 0.7f, rb.linearVelocity.y);
            transform.position = pos;
        }
        else if (pos.x > rightBound)
        {
            pos.x = rightBound;
            rb.linearVelocity = new Vector2(-Mathf.Abs(rb.linearVelocity.x) * 0.7f, rb.linearVelocity.y);
            transform.position = pos;
        }

        // Check for E key pickup when player is nearby
        if (!FieldNoteCard.IsOpen && !(GameOverManager.Instance != null && GameOverManager.Instance.IsOver) && GameKeys.Pressed(GameKeys.PickUp))
        {
            TryPickup();
        }
    }

    private void TryPickup()
    {
        // Find the player and check distance
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return;

        float dist = Vector2.Distance(transform.position, player.transform.position);
        if (dist < pickupRadius)  // pickup radius - tune in Inspector later
        {
            DoveHuntScoreManager.Instance?.RegisterShellPickup(transform.position);
            DoveHuntAudio.Instance?.Pickup();
            Destroy(gameObject);
        }
    }

    private void OnCollisionEnter2D(Collision2D col)
    {
        if (!hasLanded)
        {
            hasLanded = true;
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x * 0.8f,
                Mathf.Abs(rb.linearVelocity.y) * 0.9f
            );
        }
    }
}