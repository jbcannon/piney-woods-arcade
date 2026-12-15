using UnityEngine;

// Moves a kelp pair left at the spawner's current speed,
// gives a point when it passes the turtle, and removes it offscreen.
public class KelpMover : MonoBehaviour
{
    public float scoreX = -7f;      // score once the kelp is past this x (just behind the turtle)
    public float destroyX = -13f;   // remove once fully offscreen

    private bool scored = false;
    private KelpSpawner spawner;

    void Awake()
    {
        spawner = FindFirstObjectByType<KelpSpawner>();
    }

    void Update()
    {
        if (spawner == null) return;

        transform.position += Vector3.left * spawner.scrollSpeed * Time.deltaTime;

        if (!scored && transform.position.x < scoreX)
        {
            scored = true;
            ScoreManager.instance.AddScore();
        }

        if (transform.position.x < destroyX)
        {
            Destroy(gameObject);
        }
    }
}
