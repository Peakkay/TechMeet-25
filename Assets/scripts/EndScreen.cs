using System.Xml.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.UIElements.UxmlAttributeDescription;

public class endScreenUI : MonoBehaviour
{
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    // Hook this to the Main Menu button OnClick
    public void OnClickMainMenu()
    {
        // Prefer scenechange if your project uses it; else fallback to SceneManager
        if (scenechange.instance != null)
        {
            scenechange.instance.LoadSceneByName(mainMenuSceneName);
            return;
        }

        SceneManager.LoadSceneAsync(mainMenuSceneName);
    }

    // Hook this to the Quit button OnClick
    public void OnClickQuit()
    {
#if UNITY_EDITOR
        // In editor, stop play mode
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}