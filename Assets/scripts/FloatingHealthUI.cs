using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Floating health UI that reads directly from Health (player) or EnemyHealth (enemies).
/// - Shows numeric "current / max" and a Slider.
/// - Colors: playerColor (green) for Player tag, enemyColor (red) for EnemyHealth presence.
/// - Place under a Screen Space Canvas. Leave `target` empty to follow GameUI.Instance.player.
///
/// New: set `attachToTarget` = true to parent this UI under the target (useful for prefab-level world-space UI).
/// When attached, `worldOffset` is used as localPosition. Optionally `faceCamera` to billboard towards camera.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class FloatingHealthUI : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("If empty, GameUI.Instance.player will be used (if available).")]
    public Transform target;
    [Tooltip("Offset above target in world units. When attached, this is a local offset.")]
    public Vector3 worldOffset = new Vector3(0f, 1.6f, 0f);

    [Header("Canvas")]
    [Tooltip("Parent Canvas this UI element lives under. Leave empty if using attachToTarget with a world-space canvas on the prefab.")]
    public Canvas parentCanvas;

    [Header("Attach / World")]
    [Tooltip("If true, the UI will be parented to the target transform and use local positioning (good for prefab-level world-space UI).")]
    public bool attachToTarget = false;
    [Tooltip("When attached, optionally billboard the UI to face the main camera.")]
    public bool faceCamera = true;

    [Header("UI Elements")]
    public Slider healthSlider;
    public TMP_Text healthText; // TMP support

    [Header("Colors")]
    public Color playerColor = Color.green;
    public Color enemyColor = Color.red;
    public Color neutralColor = Color.white;

    [Header("Visual")]
    public bool smooth = true;
    public float smoothSpeed = 8f;

    [Header("Update")]
    public float updateInterval = 0.05f;

    // internals
    private RectTransform rt;
    private RectTransform canvasRect;
    private Camera uiCamera;

    private Health directHealth;
    private EnemyHealth enemyHealth;

    private Image sliderFillImage;
    private float displayedValue;

    private Transform originalParent;

    private CanvasGroup canvasGroup; // add

    private void Awake()
    {
        rt = GetComponent<RectTransform>();
        originalParent = transform.parent;

        if (parentCanvas == null)
            parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
            canvasRect = parentCanvas.GetComponent<RectTransform>();

        uiCamera = parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? parentCanvas.worldCamera : null;

        if (healthSlider == null) healthSlider = GetComponentInChildren<Slider>(true);
        if (healthText == null) healthText = GetComponentInChildren<TMP_Text>(true);

        if (healthSlider != null && healthSlider.fillRect != null)
            sliderFillImage = healthSlider.fillRect.GetComponent<Image>();

        // Ensure we have a CanvasGroup to toggle visibility without disabling GameObject
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    private void OnEnable()
    {
        StartCoroutine(UpdateRoutine());
    }

    private IEnumerator UpdateRoutine()
    {
        while (true)
        {
            UpdateTargetReferenceIfNeeded();
            UpdatePosition();
            UpdateHealthUI();
            yield return new WaitForSeconds(updateInterval);
        }
    }

    private void UpdateTargetReferenceIfNeeded()
    {
        // Prefer explicit target. If not set, try GameUI then tag as a fallback.
        if (target == null)
        {
            if (GameUI.Instance != null && GameUI.Instance.player != null)
            {
                target = GameUI.Instance.player.transform;
            }
            else
            {
                var playerGo = GameObject.FindWithTag("Player");
                if (playerGo != null) target = playerGo.transform;
            }
        }

        directHealth = null;
        enemyHealth = null;

        if (target != null)
        {
            directHealth = target.GetComponent<Health>();
            if (directHealth == null)
                enemyHealth = target.GetComponent<EnemyHealth>();
        }

        // Handle attaching/detaching to target depending on setting
        if (attachToTarget && target != null)
        {
            if (transform.parent != target)
            {
                transform.SetParent(target, worldPositionStays: false);
                rt.localPosition = worldOffset;
            }
        }
        else
        {
            if (attachToTarget == false && transform.parent != originalParent)
            {
                transform.SetParent(originalParent, worldPositionStays: true);
                if (parentCanvas == null)
                    parentCanvas = GetComponentInParent<Canvas>();
                if (parentCanvas != null)
                    canvasRect = parentCanvas.GetComponent<RectTransform>();
                uiCamera = parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                    ? parentCanvas.worldCamera
                    : null;
            }
        }
        // In UpdateTargetReferenceIfNeeded(), replace the initial target finding block with:
        if (target == null)
        {
            if (attachToTarget)
            {
                // When used on a prefab, default to the prefab root so each instance self-targets.
                target = transform.root;
            }
            else if (GameUI.Instance != null && GameUI.Instance.player != null)
            {
                target = GameUI.Instance.player.transform;
            }
            else
            {
                var playerGo = GameObject.FindWithTag("Player");
                if (playerGo != null) target = playerGo.transform;
            }
        }
    }

    private void UpdatePosition()
    {
        if (target == null) return;

        if (attachToTarget)
        {
            rt.localPosition = worldOffset;

            if (faceCamera && Camera.main != null)
            {
                Vector3 dir = transform.position - Camera.main.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(dir);
            }
            return;
        }

        if (parentCanvas == null || canvasRect == null) return;

        Vector3 worldPos = target.position + worldOffset;
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(uiCamera ?? Camera.main, worldPos);

        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, uiCamera, out localPoint);
        rt.anchoredPosition = localPoint;
    }

    private void UpdateHealthUI()
    {
        float max = 1f;
        float current = 0f;
        bool has = false;

        if (directHealth != null)
        {
            current = directHealth.currentHealth;
            max = directHealth.maxHealth;
            has = true;
        }
        else if (enemyHealth != null)
        {
            current = enemyHealth.currentHealth;
            max = enemyHealth.maxHealth;
            has = true;
        }

        if (!has)
        {
            SetVisible(false);
            return;
        }

        SetVisible(true);

        // Determine color
        Color fillColor = neutralColor;
        if (target != null)
        {
            if (target.CompareTag("Player")) fillColor = playerColor;
            else if (enemyHealth != null) fillColor = enemyColor;
        }

        if (sliderFillImage != null) sliderFillImage.color = fillColor;
        if (healthText != null) healthText.color = fillColor;

        float clampedMax = Mathf.Max(1f, max);
        float clampedCurrent = Mathf.Clamp(current, 0f, clampedMax);

        if (healthSlider != null)
        {
            if (healthSlider.maxValue != clampedMax) healthSlider.maxValue = clampedMax;
            displayedValue = smooth
                ? Mathf.Lerp(displayedValue, clampedCurrent, Time.unscaledDeltaTime * smoothSpeed)
                : clampedCurrent;
            healthSlider.value = displayedValue;
        }

        if (healthText != null)
            healthText.text = $"{Mathf.CeilToInt(clampedCurrent)} / {Mathf.CeilToInt(clampedMax)}";
    }

    private void SetVisible(bool visible)
    {
        // Do NOT disable the GameObject; just fade UI. This avoids parent inactive issues.
        if (canvasGroup != null)
        {
            canvasGroup.alpha = visible ? 1f : 0f;
        }
    }
}