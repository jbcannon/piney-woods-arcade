using UnityEngine;
using UnityEngine.SceneManagement;

// Lives on the Game Over panel, so Update only runs after the turtle dies.
// Space = Play Again (after a short delay, so a player still mashing Space
// doesn't restart before seeing their score).
public class GameOverButtons : MonoBehaviour
{
    public float spaceDelay = 0.8f;
    private float shownAt;

    void OnEnable()
    {
        shownAt = Time.unscaledTime;
    }

    void Update()
    {
        if (Time.unscaledTime - shownAt >= spaceDelay && Input.GetKeyDown(KeyCode.Space))
        {
            Restart();
        }
    }

    public void Restart()
    {
        SceneManager.LoadScene("TurtleDrift");
    }

    public void MainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
