using UnityEngine;

// Swaps the hunter body sprite: standing when still, walk frames when moving.
// The frame is picked by distance walked, so the feet never slide at any speed.
// Facing (flipX) is still handled by GunController.
public class HunterWalk : MonoBehaviour
{
    public SpriteRenderer bodySprite;   // the Player's SpriteRenderer
    public Sprite standing;
    public Sprite[] walkFrames;         // hunter_walk_0 to hunter_walk_7, in order
    public float unitsPerFrame = 0.139f; // 2.5 art px at 18 px per unit

    private float distance;
    private float lastX;

    private void Start()
    {
        lastX = transform.position.x;
    }

    private void Update()
    {
        float dx = transform.position.x - lastX;
        lastX = transform.position.x;

        if (Mathf.Abs(dx) < 0.0001f || walkFrames.Length == 0)
        {
            bodySprite.sprite = standing;
            return;
        }

        distance += Mathf.Abs(dx);
        int frame = (int)(distance / unitsPerFrame) % walkFrames.Length;
        bodySprite.sprite = walkFrames[frame];
    }
}
