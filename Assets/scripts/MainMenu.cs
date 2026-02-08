using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public void PlayGame()
    {
        int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;

        // If CutsceneManager exists, play intro THEN immediately load the level while keeping overlay
        if (CutsceneManager.instance != null)
        {
            CutsceneManager.instance.PlayIntroThenImmediateLoad(nextIndex);
            return;
        }

        // Fallback: use existing scenechange or direct load
        if (scenechange.instance != null)
        {
            scenechange.instance.PlayStartAfterNextLoad();
            SceneManager.LoadSceneAsync(nextIndex);
            return;
        }

        SceneManager.LoadSceneAsync(nextIndex);
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}