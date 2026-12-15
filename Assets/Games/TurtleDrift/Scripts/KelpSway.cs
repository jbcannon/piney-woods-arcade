using UnityEngine;

// Plays the kelp sway frames in a loop.
// Each kelp starts on a random frame so neighbors don't sway in sync.
public class KelpSway : MonoBehaviour
{
    public Sprite[] frames;
    public float framesPerSecond = 6f;

    private SpriteRenderer sr;
    private float frameTimer;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    // Called by KelpSpawner right after it creates the kelp
    public void Setup(Sprite[] newFrames, float fps)
    {
        frames = newFrames;
        framesPerSecond = fps;
        frameTimer = Random.Range(0f, frames.Length);   // random start frame
        sr.sprite = frames[(int)frameTimer];
    }

    void Update()
    {
        if (frames == null || frames.Length == 0) return;

        frameTimer += Time.deltaTime * framesPerSecond;
        sr.sprite = frames[(int)frameTimer % frames.Length];
    }
}
