using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Handles Pause and Death UI flows:
/// - Pause/Resume (Escape key)
/// - Show Death UI and provide Respawn / Restart / Quit actions
/// - Respawn moves the player to a configured spawn point and restores health
/// - RestartLevel reloads the current scene; RestartGame loads build index 0 (Main Menu).
/// </summary>
public class GameUI : MonoBehaviour
{
    public static GameUI Instance { get; private set; }

    [Header("Root Game UI Group")]
    [Tooltip("Root object that contains PauseMenu, DeathMenu, HealthUI, Controls, etc.")]
    public GameObject gameUIRoot;

    [Header("UI")]
    [Tooltip("Root GameObject of the pause menu UI (set inactive by default)")]
    public GameObject pauseMenu;

    [Tooltip("Root GameObject of the death / game over UI (set inactive by default)")]
    public GameObject deathMenu;

    [Header("Player / Respawn")]
    [Tooltip("Reference to the player GameObject (will be enabled/disabled on death/respawn)")]
    public GameObject player;

    [Tooltip("Transform to place the player when respawning. If null will use player's current position.")]
    public Transform playerSpawn;

    [Header("Audio (optional)")]
    [Tooltip("Optional: reference to your audiomanager if you want to pause/resume music instead of AudioListener")]
    public audiomanager audioManager;

    private bool isPaused;
    private bool sceneAllowsUI = true;
    private EventSystem cachedEventSystem;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Ensure menus are hidden at start
        if (pauseMenu != null) pauseMenu.SetActive(false);
        if (deathMenu != null) deathMenu.SetActive(false);
        isPaused = false;

        // Initialize sceneAllowsUI based on current scene
        sceneAllowsUI = SceneManager.GetActiveScene().buildIndex != 0;

        // Enable / disable full in-game UI based on scene
        if (gameUIRoot != null)
            gameUIRoot.SetActive(sceneAllowsUI);

        // Listen for scene changes
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Only disable UI in Main Menu (build index 0)
        sceneAllowsUI = scene.buildIndex != 0;

        Debug.Log($"Scene loaded: {scene.name} (buildIndex: {scene.buildIndex}), sceneAllowsUI: {sceneAllowsUI}");

        // Enable or disable whole in-game UI based on scene
        if (gameUIRoot != null)
        {
            gameUIRoot.SetActive(sceneAllowsUI);
            Debug.Log($"gameUIRoot set to ACTIVE: {sceneAllowsUI}");

            // Diagnose UI setup
            if (sceneAllowsUI)
            {
                DiagnoseUISetup();
            }
        }
        else
        {
            Debug.LogWarning("GameUI: gameUIRoot is NOT assigned in the Inspector!");
        }

        // Always ensure menus are hidden on scene load
        if (pauseMenu != null) pauseMenu.SetActive(false);
        if (deathMenu != null) deathMenu.SetActive(false);
        isPaused = false;

        Time.timeScale = 1f;
        AudioListener.pause = false;

        // Auto-find player if missing
        if (sceneAllowsUI && player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p;
        }

        // Ensure only ONE EventSystem per scene
        EnsureEventSystem();
    }

    private void EnsureEventSystem()
    {
        // Find existing EventSystem
        EventSystem[] eventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);

        if (eventSystems.Length == 0)
        {
            // Create new EventSystem
            GameObject esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
            esGO.AddComponent<StandaloneInputModule>();
            Debug.Log("✓ EventSystem created");
        }
        else if (eventSystems.Length > 1)
        {
            // Destroy duplicates, keep first one
            Debug.LogWarning($"Found {eventSystems.Length} EventSystems! Cleaning up duplicates...");
            for (int i = 1; i < eventSystems.Length; i++)
            {
                Destroy(eventSystems[i].gameObject);
                Debug.Log($"✓ Destroyed duplicate EventSystem");
            }
        }
        else
        {
            Debug.Log("✓ EventSystem found: OK");
        }
    }

    private void DiagnoseUISetup()
    {
        if (gameUIRoot == null) return;

        Debug.Log($"Diagnosing UI setup for: {gameUIRoot.name}");

        // Check if Canvas exists
        Canvas canvas = gameUIRoot.GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = gameUIRoot.GetComponentInChildren<Canvas>();
        }

        if (canvas == null)
        {
            Debug.LogError("GameUI: No Canvas found in gameUIRoot or its children!");
            return;
        }

        Debug.Log($"✓ Canvas found: {canvas.name}");
        Debug.Log($"✓ Canvas RenderMode: {canvas.renderMode}");

        // Check for GraphicRaycaster
        GraphicRaycaster raycaster = canvas.GetComponent<GraphicRaycaster>();
        if (raycaster == null)
        {
            Debug.LogWarning($"Canvas '{canvas.name}' missing GraphicRaycaster. Adding it...");
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            Debug.Log("✓ GraphicRaycaster added");
        }
        else
        {
            Debug.Log("✓ GraphicRaycaster found");
        }

        // Check buttons
        Button[] buttons = gameUIRoot.GetComponentsInChildren<Button>();
        Debug.Log($"✓ Found {buttons.Length} buttons in gameUIRoot");
        foreach (Button btn in buttons)
        {
            Debug.Log($"  - {btn.name}: Interactable={btn.interactable}, Active={btn.gameObject.activeInHierarchy}");
        }

        if (buttons.Length == 0)
        {
            Debug.LogWarning("⚠ No buttons found! Check your UI hierarchy.");
        }
    }

    private void Update()
    {
        if (!sceneAllowsUI) return;

        // Toggle pause with Escape/E key
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E))
        {
            if (deathMenu != null && deathMenu.activeSelf)
                return;

            TogglePause();
        }
    }

    public void TogglePause()
    {
        if (!sceneAllowsUI) return;

        if (isPaused) ResumeGame();
        else PauseGame();
    }

    public void PauseGame()
    {
        if (!sceneAllowsUI || isPaused) return;
        isPaused = true;

        if (pauseMenu != null) pauseMenu.SetActive(true);

        Time.timeScale = 0f;
        AudioListener.pause = true;

        if (player != null)
        {
            var pm = player.GetComponent<PlayerMovement2D>();
            if (pm != null) pm.SetInputEnabled(false);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        if (!isPaused) return;
        isPaused = false;

        if (pauseMenu != null) pauseMenu.SetActive(false);

        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (player != null)
        {
            var pm = player.GetComponent<PlayerMovement2D>();
            if (pm != null) pm.SetInputEnabled(true);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
    }

    public void HandlePlayerDeath(GameObject deadPlayer)
    {
        if (!sceneAllowsUI) return;

        Time.timeScale = 0f;

        if (deathMenu != null) deathMenu.SetActive(true);

        AudioListener.pause = true;

        if (player == null && deadPlayer != null && deadPlayer.CompareTag("Player"))
            player = deadPlayer;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Respawn()
    {
        if (deathMenu != null) deathMenu.SetActive(false);

        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (player != null)
        {
            player.SetActive(true);

            if (playerSpawn != null)
                player.transform.position = playerSpawn.position;

            var h = player.GetComponent<Health>();
            if (h != null)
                h.currentHealth = h.maxHealth;

            var pm = player.GetComponent<PlayerMovement2D>();
            if (pm != null)
            {
                pm.isStunned = false;
                var rb = player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
                pm.SetInputEnabled(true);
            }
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
    }

    public void RestartLevel()
    {
        if (pauseMenu != null) pauseMenu.SetActive(false);
        if (deathMenu != null) deathMenu.SetActive(false);
        isPaused = false;

        Time.timeScale = 1f;
        AudioListener.pause = false;

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void RestartGame()
    {
        if (pauseMenu != null) pauseMenu.SetActive(false);
        if (deathMenu != null) deathMenu.SetActive(false);
        isPaused = false;

        Time.timeScale = 1f;
        AudioListener.pause = false;

        SceneManager.LoadScene(0);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}