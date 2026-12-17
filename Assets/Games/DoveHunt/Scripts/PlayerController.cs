using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float runSpeed = 4.5f;      // while Shift is held

    [Header("World Bounds")]
    public float leftBound = -8f;
    public float rightBound = 8f;
    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        float input = Input.GetAxisRaw("Horizontal");

        // Move
        Vector2 vel = rb.linearVelocity;
        bool running = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        vel.x = input * (running ? runSpeed : moveSpeed);
        rb.linearVelocity = vel;


        // Clamp so player can't walk off screen
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, leftBound, rightBound);
        transform.position = pos;
    }
}