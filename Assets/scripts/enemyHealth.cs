using UnityEngine;
using System.Collections;

public class EnemyHealth : MonoBehaviour
{
    [Header("Stats")]
    public int maxHealth = 50;
    public int currentHealth; // made public so UI can read it

    [Header("Hit Settings")]
    public float hitCooldown = 0.5f; // "Set amount of time" between hits
    private float lastHitTime = 0f;  // Tracks when damage last happened

    [Header("Visual Feedback")]
    public SpriteRenderer spriteRenderer;
    public Color damageColor = Color.red;
    public Color normalColor = Color.white; // Or generic white

    // We need to store the original color in case the enemy is Purple/Green etc.
    private Color originalColor;

    [Header("Death")]
    public GameObject deathEffect;
    public GameObject objectToDeactivate;   // drag your 2D square here


    void Start()
    {
        currentHealth = maxHealth;
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        // Remember what the enemy looked like before getting hit
        if (spriteRenderer != null) originalColor = spriteRenderer.color;
    }

    public void TakeDamage(int damage)
    {
        // 1. CHECK TIME: Has enough time passed since the last hit?
        if (Time.time - lastHitTime < hitCooldown)
        {
            // If not enough time has passed, ignore this damage
            return;
        }

        // 2. APPLY DAMAGE
        lastHitTime = Time.time; // Reset the timer
        currentHealth -= damage;
        Debug.Log(gameObject.name + " took damage! HP: " + currentHealth);

        // 3. FLASH RED
        if (spriteRenderer != null)
        {
            // Update original color just in case the Golem changed to Molten (Red) recently
            // This ensures we return to the correct state color after flashing
            originalColor = spriteRenderer.color;
            StartCoroutine(DamageFlash());
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private IEnumerator DamageFlash()
    {
        // Set to Red
        spriteRenderer.color = damageColor;

        // Wait for a fraction of a second (The visual "Ouch")
        yield return new WaitForSeconds(0.1f);

        // Return to whatever color we were before (White, Purple, etc.)
        spriteRenderer.color = originalColor;
    }

    private void Die()
    {
        if (deathEffect != null)
        {
            Instantiate(deathEffect, transform.position, Quaternion.identity);
        }

        // deactivate square
        if (objectToDeactivate != null)
            objectToDeactivate.SetActive(false);

        Destroy(gameObject);
    }
}