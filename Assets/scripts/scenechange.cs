using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class scenechange : MonoBehaviour
{
    public static scenechange instance;
    [SerializeField] Animator transitionAnim;

    // Whether transitions are enabled for the currently active scene.
    private bool transitionsEnabled;

    // When true the Start trigger will be played immediately after the next scene loads.
    private bool playStartOnNextLoad;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);

            transitionsEnabled = SceneManager.GetActiveScene().buildIndex >= 1;

            if (transitionAnim != null)
                transitionAnim.gameObject.SetActive(transitionsEnabled);

            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Re-evaluate transitionsEnabled for the newly loaded scene
        transitionsEnabled = scene.buildIndex >= 1;

        if (transitionAnim != null)
            transitionAnim.gameObject.SetActive(transitionsEnabled);

        // If requested, play the Start trigger after the scene finished loading
        if (playStartOnNextLoad && transitionAnim != null)
        {
            // Ensure the animator GameObject is active before triggering
            if (!transitionAnim.gameObject.activeInHierarchy)
                transitionAnim.gameObject.SetActive(true);

            transitionAnim.SetTrigger("Start");
            playStartOnNextLoad = false;
        }
    }

    // Public API: request that the "Start" trigger be played as soon as the next scene loads.
    public void PlayStartAfterNextLoad()
    {
        playStartOnNextLoad = true;
    }

    public void NextLevel()
    {
        int currentIndex = SceneManager.GetActiveScene().buildIndex;
        int nextIndex = currentIndex + 1;

        // Special case: Main Menu (buildIndex 0) -> Level 1 (buildIndex 1)
        if (currentIndex == 0)
        {
            SceneManager.LoadSceneAsync(nextIndex);
            return;
        }

        StartCoroutine(LoadLevelByIndex(nextIndex, skipFadeIn: false));
    }

    // NEW: load any scene by name with transitions
    public void LoadSceneByName(string sceneName, bool skipFadeIn = false)
    {
        StartCoroutine(LoadLevelByName(sceneName, skipFadeIn));
    }

    // Internal loaders
    private IEnumerator LoadLevelByIndex(int nextIndex, bool skipFadeIn)
    {
        if (transitionAnim != null && !transitionAnim.gameObject.activeInHierarchy)
            transitionAnim.gameObject.SetActive(true);

        if (transitionAnim != null)
            transitionAnim.SetTrigger("End");

        yield return new WaitForSeconds(1f);

        AsyncOperation op = SceneManager.LoadSceneAsync(nextIndex);
        op.allowSceneActivation = false;

        while (op.progress < 0.9f)
            yield return null;

        op.allowSceneActivation = true;

        while (!op.isDone)
            yield return null;

        yield return null;

        if (!skipFadeIn && transitionAnim != null)
            transitionAnim.SetTrigger("Start");
    }

    private IEnumerator LoadLevelByName(string sceneName, bool skipFadeIn)
    {
        if (transitionAnim != null && !transitionAnim.gameObject.activeInHierarchy)
            transitionAnim.gameObject.SetActive(true);

        if (transitionAnim != null)
            transitionAnim.SetTrigger("End");

        yield return new WaitForSeconds(1f);

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        op.allowSceneActivation = false;

        while (op.progress < 0.9f)
            yield return null;

        op.allowSceneActivation = true;

        while (!op.isDone)
            yield return null;

        yield return null;

        if (!skipFadeIn && transitionAnim != null)
            transitionAnim.SetTrigger("Start");
    }
}