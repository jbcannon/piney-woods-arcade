using UnityEngine;

// Swaps the hunter body sprite: standing when still, walk frames when moving.
// Reads the Rigidbody2D's speed (physics moves the player only ~50 times a second,
// so checking position every frame made him flicker back to standing).
// The frame is picked by distance walked, so the feet never slide at any speed.
// Facing (flipX) is still handled by GunController. Backing up plays the cycle in reverse.
public class HunterWalk : MonoBehaviour
{
    public SpriteRenderer bodySprite;   // the Player's SpriteRenderer
    public Sprite standing;
    public Sprite[] walkFrames;         // hunter_walk_0 to hunter_walk_7, in order
    public int[] stepFrames = { 0, 4 };  // frames where a foot lands (footstep sound)
    public float unitsPerFrame = 0.28f;  // 5 art px at 18 px per unit: one 8-frame stride is about 40 px

    private Rigidbody2D rb;
    private float distance;
    private int lastFrame = -1;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        float vx = rb != null ? rb.linearVelocity.x : 0f;

        if (Mathf.Abs(vx) < 0.05f || walkFrames.Length == 0)
        {
            bodySprite.sprite = standing;
            lastFrame = -1;
            return;
        }

        // Walking the way he faces plays the cycle forward; backing up plays it in reverse
        bool facingRight = !bodySprite.flipX;
        distance += (facingRight ? vx : -vx) * Time.deltaTime;
        int frame = Mathf.FloorToInt(distance / unitsPerFrame) % walkFrames.Length;
        if (frame < 0) frame += walkFrames.Length;
        bodySprite.sprite = walkFrames[frame];

        if (frame != lastFrame && System.Array.IndexOf(stepFrames, frame) >= 0)
            DoveHuntAudio.Instance?.Step();
        lastFrame = frame;
    }
}
