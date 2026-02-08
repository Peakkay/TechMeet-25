using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class portal : MonoBehaviour
{
    [Tooltip("Optional: assign the portal's trigger collider. If null, the script will use the first Collider2D found on this object or children.")]
    [SerializeField] private Collider2D portalCollider;

    [Tooltip("Optional: visual renderer(s) to enable/disable with the portal (e.g. SpriteRenderer).")]
    [SerializeField] private Renderer[] visuals;

    [Header("Activation")]
    [Tooltip("If true this portal will play the boss cutscene (if available) before advancing.")]
    [SerializeField] private bool isFinalPortal = false;

    [Tooltip("Auto-activate the portal when a boss dies (works in any scene).")]
    [SerializeField] private bool autoActivateOnBossDeath = true;

    [Tooltip("Boss lookup Tag. If empty, defaults to 'Boss'.")]
    [SerializeField] private string bossTag = "Boss";

    private bool portalActive;
    private bool bossMonitoringActive = false;

    private void Start()
    {
        if (portalCollider == null)
            portalCollider = GetComponentInChildren<Collider2D>();

        // Start fully hidden/unusable
        SetPortalActive(false);

        // Auto-monitor boss death in any scene when enabled.
        if (autoActivateOnBossDeath)
        {
            var tagToUse = string.IsNullOrWhiteSpace(bossTag) ? "Boss" : bossTag;
            GameObject boss = null;

            try
            {
                boss = GameObject.FindWithTag(tagToUse);
            }
            catch { boss = null; }

            if (boss != null)
            {
                Debug.Log($"[portal] Boss found with tag '{tagToUse}': {boss.name}. Monitoring for destruction...");
                bossMonitoringActive = true;
                StartCoroutine(MonitorBossByTag(boss, tagToUse));
            }
            else
            {
                Debug.Log($"[portal] No boss found with tag '{tagToUse}' in this level. Portal will remain inactive.");
                bossMonitoringActive = false;
            }
        }
        else
        {
            Debug.Log("[portal] autoActivateOnBossDeath disabled. Portal stays inactive until manually activated.");
            bossMonitoringActive = false;
        }
    }

    // Monitor boss by checking if the tagged GameObject still exists
    private IEnumerator MonitorBossByTag(GameObject boss, string tag)
    {
        // Keep checking if the boss still exists in the scene
        while (boss != null && GameObject.FindWithTag(tag) != null)
        {
            yield return null;
        }

        Debug.Log($"[portal] Boss with tag '{tag}' has been destroyed — activating portal.");
        bossMonitoringActive = false;
        SetPortalActive(true);
    }

    private void SetPortalActive(bool active)
    {
        portalActive = active;

        if (portalCollider != null)
            portalCollider.enabled = active;

        foreach (var col in GetComponentsInChildren<Collider2D>(true))
            col.enabled = active;

        foreach (var r in GetComponentsInChildren<Renderer>(true))
            r.enabled = active;

        if (visuals != null)
        {
            foreach (var r in visuals)
            {
                if (r != null) r.enabled = active;
            }
        }

        foreach (var ps in GetComponentsInChildren<ParticleSystem>(true))
        {
            var em = ps.emission;
            em.enabled = active;
        }

        foreach (var a in GetComponentsInChildren<Animator>(true))
            a.enabled = active;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!portalActive) return;
        if (!collision.CompareTag("Player")) return;

        // Final portal: play cutscene with immediate overlay blocking, then advance to EndScreen
        if (isFinalPortal && CutsceneManager.instance != null)
        {
            Debug.Log("[portal] Final portal entered: playing boss outro cutscene then advancing.");
            CutsceneManager.instance.PlayBossOutroThenImmediateLoad("EndScreen");
            return;
        }

        // Non-final or no cutscene available: advance normally
        if (scenechange.instance != null)
        {
            scenechange.instance.NextLevel();
        }
        else
        {
            SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex + 1);
        }
    }
}