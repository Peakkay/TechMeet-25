using UnityEngine;

/// <summary>
/// Manages the display and interaction of the Controls Overlay panel.
/// This script can be called from external pause menus or UI systems.
/// </summary>
public class ControlsOverlayManager : MonoBehaviour
{
    [Header("Panel Reference")]
    [Tooltip("The root GameObject of the controls overlay panel")]
    public GameObject controlsPanel;

    [Header("Settings")]
    [Tooltip("Allow ESC key to close the controls overlay")]
    public bool allowEscapeToClose = true;

    void Start()
    {
        // Ensure panel is hidden on start
        if (controlsPanel != null)
        {
            controlsPanel.SetActive(false);
        }
        else
        {
            Debug.LogWarning("ControlsOverlayManager: Controls Panel reference is not assigned!");
        }
    }

    void Update()
    {
        // Optional: Allow ESC to close controls
        if (allowEscapeToClose && controlsPanel != null && controlsPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HideControls();
            }
        }
    }

    /// <summary>
    /// Shows the controls overlay panel.
    /// Call this method from your pause menu or other UI.
    /// </summary>
    public void ShowControls()
    {
        if (controlsPanel != null)
        {
            controlsPanel.SetActive(true);
        }
    }

    /// <summary>
    /// Hides the controls overlay panel.
    /// Called by the Back button or externally.
    /// </summary>
    public void HideControls()
    {
        if (controlsPanel != null)
        {
            controlsPanel.SetActive(false);
        }
    }

    /// <summary>
    /// Toggles the controls overlay visibility.
    /// </summary>
    public void ToggleControls()
    {
        if (controlsPanel != null)
        {
            bool isActive = controlsPanel.activeSelf;
            controlsPanel.SetActive(!isActive);
        }
    }
}
