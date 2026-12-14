using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    // Called by the "Start Game" button.
    public void StartGame()
    {
        // The menu is scene 0 in Build Settings, so the first level is scene 1.
        SceneManager.LoadScene(1);
    }

    // Called by the "Quit Game" button.
    public void QuitGame()
    {
        Debug.Log("Quit Game pressed");
        Application.Quit();

#if UNITY_EDITOR
        // Application.Quit does nothing inside the Editor, so stop Play mode instead.
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
