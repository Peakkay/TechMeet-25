using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using UnityEngine.UI;

public class CutsceneManager : MonoBehaviour
{
    public static CutsceneManager instance { get; private set; }

    [Header("Video Players")]
    [Tooltip("Assign a VideoPlayer for the intro cutscene (optional). Configure its output in inspector).")]
    [SerializeField] private VideoPlayer introVideoPlayer;
    [Tooltip("Assign a VideoPlayer for the boss outro cutscene (optional).")]
    [SerializeField] private VideoPlayer bossOutroVideoPlayer;

    [Header("Overlay / input blocking")]
    [Tooltip("CanvasGroup used to block clicks and control overlay alpha (optional).")]
    [SerializeField] private CanvasGroup overlayGroup;

    [Header("UI display (optional)")]
    [Tooltip("RawImage that will display the RenderTexture / video texture. Optional — if left null make sure the VideoPlayer renders to a RenderTexture that the UI already uses.")]
    [SerializeField] private RawImage rawImage;

    [Tooltip("Optional AspectRatioFitter on the RawImage. If assigned the fitter will be updated to avoid cropping.")]
    [SerializeField] private AspectRatioFitter aspectFitter;

    [Header("Cutscene settings")]
    [Tooltip("Scene build index where the intro should auto-play (optional).")]
    [SerializeField] private int introSceneIndex = 1;

    [Header("Objects to disable during cutscene")]
    [Tooltip("GameObjects to disable (setActive false) while a cutscene runs, e.g. player, cameras, UI that should not show).")]
    [SerializeField] private GameObject[] disableWhilePlaying;

    [Header("Skip settings")]
    [Tooltip("Hold this key for SkipHoldDuration seconds to skip the currently playing cutscene.")]
    [SerializeField] private KeyCode skipKey = KeyCode.Space;
    [Tooltip("Seconds the skip key must be held to skip the cutscene.")]
    [SerializeField] private float skipHoldDuration = 5f;

    // internal
    private bool isPlaying;
    private bool skipRequested;

    // runtime skip tracking
    private float skipHoldTimer;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        if (overlayGroup != null)
        {
            overlayGroup.alpha = 0f;
            overlayGroup.blocksRaycasts = false;
            overlayGroup.interactable = false;
        }

        // Ensure VideoPlayers cannot auto-start:
        if (introVideoPlayer != null)
        {
            introVideoPlayer.playOnAwake = false;
            introVideoPlayer.Stop();
            introVideoPlayer.gameObject.SetActive(false);
        }

        if (bossOutroVideoPlayer != null)
        {
            bossOutroVideoPlayer.playOnAwake = false;
            bossOutroVideoPlayer.Stop();
            bossOutroVideoPlayer.gameObject.SetActive(false);
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Intro will NOT auto-play here. Use MainMenu to call PlayIntroThenLoad when Play is clicked.
    }

    private void Update()
    {
        // When a cutscene is playing, allow long-press skip.
        if (!isPlaying) return;

        if (Input.GetKey(skipKey))
        {
            // use unscaled delta so skipping works regardless of timeScale
            skipHoldTimer += Time.unscaledDeltaTime;
            if (skipHoldTimer >= skipHoldDuration && !skipRequested)
            {
                skipRequested = true;
                Debug.Log("[CutsceneManager] Cutscene skip triggered by long-press.");
            }
        }
        else
        {
            // reset hold timer when key released
            if (skipHoldTimer > 0f) skipHoldTimer = 0f;
        }
    }

    /// <summary>
    /// Play intro video then:
    /// - if an onComplete callback is provided it will be invoked after the video (recommended when you want custom load behavior).
    /// - otherwise CutsceneManager prefers the central scenechange singleton and will call scenechange.instance.NextLevel() if available.
    /// Call this from MainMenu when Play is clicked.
    /// </summary>
    public void PlayIntroThenLoad(Action onComplete = null)
    {
        if (introVideoPlayer != null)
        {
            // If caller provided a callback, run that after the cutscene.
            // If not provided, fallback to using scenechange.instance.NextLevel() if present.
            Action finishAction = onComplete ?? new Action(() =>
            {
                if (scenechange.instance != null)
                    scenechange.instance.NextLevel();
            });

            StartCoroutine(PlayVideoRoutine(introVideoPlayer, finishAction));
            return;
        }

        // No intro video — invoke provided callback or fallback to scenechange
        if (onComplete != null)
            onComplete();
        else if (scenechange.instance != null)
            scenechange.instance.NextLevel();
    }

    /// <summary>
    /// New API: play intro video, then immediately load the provided scene index while keeping the overlay active
    /// so the Main Menu is never shown between video end and scene load. After load completes the overlay, objects
    /// and audio are restored. If scenechange exists, request it to play the entry animation on scene load.
    /// Call this from MainMenu to get instant load after the cutscene.
    /// </summary>
    public void PlayIntroThenImmediateLoad(int sceneBuildIndex)
    {
        if (introVideoPlayer != null)
        {
            StartCoroutine(PlayVideoThenImmediateLoadCoroutine(introVideoPlayer, sceneBuildIndex));
            return;
        }

        // If no video, do the immediate load (prefer scenechange to play entry)
        if (scenechange.instance != null)
        {
            scenechange.instance.PlayStartAfterNextLoad();
        }
        SceneManager.LoadSceneAsync(sceneBuildIndex);
    }

    /// <summary>
    /// Play boss-defeat cutscene. Optional callback invoked after cutscene finishes.
    /// Portal currently passes a callback to continue — keep that behaviour.
    /// </summary>
    public void PlayBossDefeatCutscene(Action onComplete = null)
    {
        if (bossOutroVideoPlayer != null)
        {
            StartCoroutine(PlayVideoRoutine(bossOutroVideoPlayer, onComplete));
            return;
        }

        // No video configured: respect the caller's callback (portal uses this to load EndScreen)
        if (onComplete != null)
        {
            onComplete.Invoke();
            return;
        }

        // Fallback: advance using scenechange if no callback provided
        if (scenechange.instance != null)
            scenechange.instance.NextLevel();
    }

    // Allow user to skip currently playing video (call from UI button)
    public void SkipCurrentCutscene()
    {
        if (!isPlaying) return;
        skipRequested = true;
    }

    // Existing video routine (keeps behavior unchanged)
    private IEnumerator PlayVideoRoutine(VideoPlayer vp, Action onComplete)
    {
        if (vp == null)
        {
            onComplete?.Invoke();
            yield break;
        }

        // Prevent re-entrancy
        if (isPlaying) yield break;
        isPlaying = true;
        skipRequested = false;
        skipHoldTimer = 0f;

        // Pause global audio (simple, works with existing audio manager)
        bool audioWasPaused = AudioListener.pause;
        AudioListener.pause = true;

        // Block input + show overlay
        if (overlayGroup != null)
        {
            overlayGroup.blocksRaycasts = true;
            overlayGroup.interactable = true;
            overlayGroup.alpha = 1f;
        }

        // Disable requested objects
        if (disableWhilePlaying != null)
        {
            foreach (var go in disableWhilePlaying)
                if (go != null) go.SetActive(false);
        }

        // Ensure VideoPlayer GO is active
        vp.gameObject.SetActive(true);

        // --- TRY TO AVOID CROPPING ---
        // 1) Request the player use FitInside aspect mode
        vp.aspectRatio = VideoAspectRatio.FitInside;

        // 2) Prepare the player so we can access texture dimensions reliably
        vp.Prepare();

        float prepareTimeout = 5f;
        float t = 0f;
        while (!vp.isPrepared && t < prepareTimeout)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        // If RawImage is assigned, update it to show the prepared texture / render texture
        Texture videoTexture = vp.targetTexture != null ? (Texture)vp.targetTexture : vp.texture;
        if (rawImage != null && videoTexture != null)
        {
            rawImage.texture = videoTexture;

            // Update AspectRatioFitter if present so UI fits without cropping
            if (aspectFitter != null && videoTexture.width > 0 && videoTexture.height > 0)
            {
                aspectFitter.aspectRatio = (float)videoTexture.width / (float)videoTexture.height;
                aspectFitter.enabled = true;
            }
        }

        bool finished = false;
        void OnFinished(VideoPlayer source) => finished = true;
        vp.loopPointReached += OnFinished;

        // Start playback (Play() should now show correctly sized frames)
        try
        {
            vp.Play();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[CutsceneManager] VideoPlayer Play() failed: " + ex.Message);
            finished = true;
        }

        // Wait until video finishes or skip requested
        while (!finished && !skipRequested)
            yield return null;

        // If skip was requested, stop immediately
        if (skipRequested)
        {
            vp.Stop();
            finished = true;
        }

        // Cleanup subscription
        vp.loopPointReached -= OnFinished;

        // Hide video player object
        vp.gameObject.SetActive(false);

        // Restore disabled objects
        if (disableWhilePlaying != null)
        {
            foreach (var go in disableWhilePlaying)
                if (go != null) go.SetActive(true);
        }

        // Restore overlay/input
        if (overlayGroup != null)
        {
            overlayGroup.blocksRaycasts = false;
            overlayGroup.interactable = false;
            overlayGroup.alpha = 0f;
        }

        // Restore audio
        AudioListener.pause = audioWasPaused;

        isPlaying = false;
        skipRequested = false;
        skipHoldTimer = 0f;

        // Callback
        onComplete?.Invoke();
    }

    // New coroutine: keep overlay active while performing immediate load to avoid showing main menu between video end and load
    private IEnumerator PlayVideoThenImmediateLoadCoroutine(VideoPlayer vp, int sceneBuildIndex)
    {
        if (vp == null)
        {
            // fallback immediate load
            if (scenechange.instance != null) scenechange.instance.PlayStartAfterNextLoad();
            SceneManager.LoadSceneAsync(sceneBuildIndex);
            yield break;
        }

        // Prevent re-entrancy
        if (isPlaying) yield break;
        isPlaying = true;
        skipRequested = false;
        skipHoldTimer = 0f;

        bool audioWasPaused = AudioListener.pause;
        AudioListener.pause = true;

        // Block input + show overlay and keep it visible until load completes
        if (overlayGroup != null)
        {
            overlayGroup.blocksRaycasts = true;
            overlayGroup.interactable = true;
            overlayGroup.alpha = 1f;
        }

        if (disableWhilePlaying != null)
        {
            foreach (var go in disableWhilePlaying)
                if (go != null) go.SetActive(false);
        }

        vp.gameObject.SetActive(true);
        vp.aspectRatio = VideoAspectRatio.FitInside;
        vp.Prepare();

        float prepareTimeout = 5f;
        float t = 0f;
        while (!vp.isPrepared && t < prepareTimeout)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        Texture videoTexture = vp.targetTexture != null ? (Texture)vp.targetTexture : vp.texture;
        if (rawImage != null && videoTexture != null)
        {
            rawImage.texture = videoTexture;
            if (aspectFitter != null && videoTexture.width > 0 && videoTexture.height > 0)
            {
                aspectFitter.aspectRatio = (float)videoTexture.width / (float)videoTexture.height;
                aspectFitter.enabled = true;
            }
        }

        bool finished = false;
        void OnFinished(VideoPlayer source) => finished = true;
        vp.loopPointReached += OnFinished;

        try { vp.Play(); }
        catch (Exception ex) { Debug.LogWarning("[CutsceneManager] VideoPlayer Play() failed: " + ex.Message); finished = true; }

        while (!finished && !skipRequested) yield return null;

        if (skipRequested)
        {
            vp.Stop();
            finished = true;
        }

        vp.loopPointReached -= OnFinished;
        vp.gameObject.SetActive(false);

        // BEFORE hiding overlay: request scenechange to play entry (Start) when new scene loads,
        // then start the async load immediately, keeping overlay visible to mask the MainMenu.
        if (scenechange.instance != null)
            scenechange.instance.PlayStartAfterNextLoad();

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneBuildIndex);
        // load immediately; do not wait for allowSceneActivation false — let unity activate as soon as ready.
        // Keep overlay visible until sceneLoaded is invoked (SceneManager handles activation).
        while (!op.isDone)
            yield return null;

        // one frame to allow new scene objects to initialize
        yield return null;

        // Now restore overlay/input and disabled objects (new scene is active)
        if (overlayGroup != null)
        {
            overlayGroup.blocksRaycasts = false;
            overlayGroup.interactable = false;
            overlayGroup.alpha = 0f;
        }

        if (disableWhilePlaying != null)
        {
            foreach (var go in disableWhilePlaying)
                if (go != null) go.SetActive(true);
        }

        AudioListener.pause = audioWasPaused;

        isPlaying = false;
        skipRequested = false;
        skipHoldTimer = 0f;
    }
    public void PlayBossOutroThenImmediateLoad(string sceneName)
    {
        if (bossOutroVideoPlayer != null)
        {
            StartCoroutine(PlayBossOutroThenImmediateLoadCoroutine(bossOutroVideoPlayer, sceneName));
            return;
        }

        // No video: still block overlay while loading to avoid flash
        if (overlayGroup != null)
        {
            overlayGroup.blocksRaycasts = true;
            overlayGroup.interactable = true;
            overlayGroup.alpha = 1f;
        }

        if (disableWhilePlaying != null)
        {
            foreach (var go in disableWhilePlaying)
                if (go != null) go.SetActive(false);
        }

        if (scenechange.instance != null)
            scenechange.instance.PlayStartAfterNextLoad();

        SceneManager.LoadSceneAsync(sceneName);
    }

    private IEnumerator PlayBossOutroThenImmediateLoadCoroutine(VideoPlayer vp, string sceneName)
    {
        if (vp == null)
        {
            if (scenechange.instance != null) scenechange.instance.PlayStartAfterNextLoad();
            SceneManager.LoadSceneAsync(sceneName);
            yield break;
        }

        // Prevent re-entrancy
        if (isPlaying) yield break;
        isPlaying = true;
        skipRequested = false;
        skipHoldTimer = 0f;

        bool audioWasPaused = AudioListener.pause;
        AudioListener.pause = true;

        // Immediately show overlay to block Level 3 visuals
        if (overlayGroup != null)
        {
            overlayGroup.blocksRaycasts = true;
            overlayGroup.interactable = true;
            overlayGroup.alpha = 1f;
        }

        if (disableWhilePlaying != null)
        {
            foreach (var go in disableWhilePlaying)
                if (go != null) go.SetActive(false);
        }

        vp.gameObject.SetActive(true);
        vp.aspectRatio = VideoAspectRatio.FitInside;
        vp.Prepare();

        float prepareTimeout = 5f;
        float t = 0f;
        while (!vp.isPrepared && t < prepareTimeout)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        Texture videoTexture = vp.targetTexture != null ? (Texture)vp.targetTexture : vp.texture;
        if (rawImage != null && videoTexture != null)
        {
            rawImage.texture = videoTexture;
            if (aspectFitter != null && videoTexture.width > 0 && videoTexture.height > 0)
            {
                aspectFitter.aspectRatio = (float)videoTexture.width / (float)videoTexture.height;
                aspectFitter.enabled = true;
            }
        }

        bool finished = false;
        void OnFinished(VideoPlayer source) => finished = true;
        vp.loopPointReached += OnFinished;

        try { vp.Play(); }
        catch (Exception ex) { Debug.LogWarning("[CutsceneManager] VideoPlayer Play() failed: " + ex.Message); finished = true; }

        while (!finished && !skipRequested) yield return null;

        if (skipRequested)
        {
            vp.Stop();
            finished = true;
        }

        vp.loopPointReached -= OnFinished;
        vp.gameObject.SetActive(false);

        // Request scene entry animation and load immediately, keeping overlay visible
        if (scenechange.instance != null)
            scenechange.instance.PlayStartAfterNextLoad();

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        while (!op.isDone)
            yield return null;

        yield return null;

        // Now restore overlay/input and disabled objects (new scene is active)
        if (overlayGroup != null)
        {
            overlayGroup.blocksRaycasts = false;
            overlayGroup.interactable = false;
            overlayGroup.alpha = 0f;
        }

        if (disableWhilePlaying != null)
        {
            foreach (var go in disableWhilePlaying)
                if (go != null) go.SetActive(true);
        }

        AudioListener.pause = audioWasPaused;

        isPlaying = false;
        skipRequested = false;
        skipHoldTimer = 0f;
    }
}