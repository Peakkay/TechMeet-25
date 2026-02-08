using UnityEngine;
using System.Collections;

public class Health : MonoBehaviour
{
    [Header("Stats")]
    public int maxHealth = 100;
    public int currentHealth;

    [Header("Hit Timing Settings")]
    public float hitCooldown = 1.0f; // How long you are safe after getting hit
    private float lastHitTime = 0f;  // Tracks exact time of last hit

    [Header("Visual Feedback")]
    public SpriteRenderer spriteRenderer;
    public Color damageColor = Color.red;

    // Player usually defaults to White, but you can change this if your sprite is tinted
    private Color normalColor = Color.white;

    [Header("Death")]
    public GameObject deathEffect;
    public bool destroyOnDeath = false; // Player usually shouldn't be destroyed, just disabled

    void Start()
    {
        currentHealth = maxHealth;
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        // Force player to look normal at start
        if (spriteRenderer != null) spriteRenderer.color = normalColor;

        // Set lastHitTime to negative so we can take damage immediately at start
        lastHitTime = -hitCooldown;
    }

    // Change 'void' to 'bool' here
    public bool TakeDamage(int damage)
    {
        // 1. Check Cooldown
        if (Time.time - lastHitTime < hitCooldown)
        {
            return false; // REJECTED: We are invincible right now
        }

        // 2. Apply Damage
        lastHitTime = Time.time;
        currentHealth -= damage;
        Debug.Log("Player took damage! Current HP: " + currentHealth);

        // 3. Visuals
        if (spriteRenderer != null) StartCoroutine(DamageFlash());

        if (currentHealth <= 0) Die();

        return true; // SUCCESS: We actually took damage
    }

    public void Heal(int amount)
    {
        currentHealth += amount;
        if (currentHealth > maxHealth) currentHealth = maxHealth;
    }

    private IEnumerator DamageFlash()
    {
        // Turn RED
        spriteRenderer.color = damageColor;

        // Wait for a fraction of a second
        yield return new WaitForSeconds(0.1f);

        // Turn back to WHITE
        spriteRenderer.color = normalColor;
    }

    private void Die()
    {
        if (deathEffect != null)
        {
            Instantiate(deathEffect, transform.position, Quaternion.identity);
        }

        bool isPlayer = CompareTag("Player");

        if (isPlayer)
        {
            // Ask UI manager to handle death flow (pause, show UI). The UI manager will re-enable player on respawn.
            if (GameUI.Instance != null)
            {
                GameUI.Instance.HandlePlayerDeath(gameObject);

                // Disable player GameObject so it disappears from scene (respawn will re-enable)
                gameObject.SetActive(false);
                return;
            }
        }

        // Non-player default behaviour
        if (destroyOnDeath)
        {
            Destroy(gameObject);
        }
        else
        {
            Destroy(gameObject); // keep previous behaviour for enemies (they were destroyed in EnemyHealth)
        }
    }
}