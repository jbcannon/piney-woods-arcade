using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverButtons : MonoBehaviour
{
    public void Restart()
    {
        SceneManager.LoadScene("TurtleDrift");
    }

    public void MainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}