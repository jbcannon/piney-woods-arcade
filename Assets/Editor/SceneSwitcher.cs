using UnityEditor;
using UnityEditor.SceneManagement;

// Editor only: a "Scenes" menu at the top of Unity for jumping between scenes.
// Asks to save the current scene first. Not part of the game build.
// Hotkeys: Ctrl+Alt+1 Diamondback, Ctrl+Alt+2 Pocket Gopher, Ctrl+Alt+0 Main Menu.
public static class SceneSwitcher
{
    [MenuItem("Scenes/Diamondback %&1")]
    static void Diamondback() => Open("Assets/Games/Diamondback/Scenes/Diamondback.unity");

    [MenuItem("Scenes/Pocket Gopher %&2")]
    static void PocketGopher() => Open("Assets/Games/PocketGopher/Scenes/PocketGopher.unity");

    [MenuItem("Scenes/Main Menu %&0")]
    static void MainMenu() => Open("Assets/Scenes/MainMenu.unity");

    static void Open(string path)
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(path);
    }
}
