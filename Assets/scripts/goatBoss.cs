using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer), typeof(Animator))]
public class GoatBossAnimations : MonoBehaviour
{
    [Header("References")]
    public Transform player;

    [Header("Stats")]
    public float runSpeed = 3f;
    public float dashSpeed = 12f;
    public int contactDamage = 20;
    public float knockbackForce = 15f;

    [Header("Pattern Timing")]
    public float runDuration = 4f;
    public float dashTelegraphTime = 0.5f;
    public float dashDuration = 0.5f;
    public float stunDuration = 2.0f;

    [Header("Visuals")]
    public Color telegraphColor = Color.gray;
    public Color stunColor = Color.green;

    [Header("Boss Health")]
    public int maxHealth = 200;
    public int currentHealth;
    public GameObject deathEffect;

    // Internal Variables
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator anim;
    private Color originalColor;
    private float stateTimer;
    private bool isFacingRight = true;

    private enum State { Running, PreparingDash, Dashing, Stunned }
    private State currentState = State.Running;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        originalColor = spriteRenderer.color;

        currentHealth = maxHealth;
        stateTimer = runDuration;
    }

    void Update()
    {
        if (player == null) return;

        if (currentState == State.Running)
        {
            HandleRun();
        }
    }

    void HandleRun()
    {
        Vector2 direction = (player.position - transform.position).normalized;
        rb.linearVelocity = new Vector2(direction.x * runSpeed, rb.linearVelocity.y);

        if (direction.x > 0 && !isFacingRight) Flip();
        else if (direction.x < 0 && isFacingRight) Flip();

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0)
        {
            StartCoroutine(DashAttackRoutine());
        }
    }

    IEnumerator DashAttackRoutine()
    {
        // PHASE 1: PREPARE - Turn gray to telegraph the dash
        currentState = State.PreparingDash;
        rb.linearVelocity = Vector2.zero;
        spriteRenderer.color = telegraphColor;

        // Face the player before dashing
        if (player.position.x > transform.position.x && !isFacingRight) Flip();
        else if (player.position.x < transform.position.x && isFacingRight) Flip();

        yield return new WaitForSeconds(dashTelegraphTime);

        // PHASE 2: DASH - Charge forward
        currentState = State.Dashing;
        spriteRenderer.color = originalColor;

        float dashDir = isFacingRight ? 1f : -1f;
        rb.linearVelocity = new Vector2(dashDir * dashSpeed, 0);

        yield return new WaitForSeconds(dashDuration);

        // PHASE 3: STUNNED - Recover after dash
        currentState = State.Stunned;
        rb.linearVelocity = Vector2.zero;
        spriteRenderer.color = stunColor;

        // Stop animations during stun
        if (anim != null)
        {
            anim.enabled = false;
        }

        yield return new WaitForSeconds(stunDuration);

        // PHASE 4: RESUME RUNNING
        // Re-enable animations
        if (anim != null)
        {
            anim.enabled = true;
        }

        currentState = State.Running;
        stateTimer = runDuration;
        spriteRenderer.color = originalColor;
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        // Don't deal damage while stunned
        if (currentState == State.Stunned) return;

        if (collision.gameObject.CompareTag("Player"))
        {
            Health playerHealth = collision.gameObject.GetComponent<Health>();

            if (playerHealth != null)
            {
                bool damageTaken = playerHealth.TakeDamage(contactDamage);

                if (damageTaken)
                {
                    Rigidbody2D playerRb = collision.gameObject.GetComponent<Rigidbody2D>();
                    if (playerRb != null)
                    {
                        Vector2 knockbackDir = (collision.transform.position - transform.position).normalized;
                        knockbackDir.y = 0.5f;

                        playerRb.linearVelocity = Vector2.zero;
                        playerRb.AddForce(knockbackDir * knockbackForce, ForceMode2D.Impulse);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Apply damage to the boss. When health reaches 0, the boss dies.
    /// </summary>
    public bool TakeDamage(int damage)
    {
        if (damage <= 0) return false;

        currentHealth -= damage;
        Debug.Log($"Boss hit! Health: {currentHealth}/{maxHealth}");

        // Flash red when hurt
        if (spriteRenderer != null)
        {
            StartCoroutine(HurtFlash());
        }

        // Check if dead
        if (currentHealth <= 0)
        {
            Die();
        }

        return true;
    }

    private IEnumerator HurtFlash()
    {
        Color prev = spriteRenderer.color;
        spriteRenderer.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        spriteRenderer.color = prev;
    }

    private void Die()
    {
        Debug.Log("Boss defeated!");

        if (deathEffect != null)
        {
            Instantiate(deathEffect, transform.position, Quaternion.identity);
        }

        StopAllCoroutines();
        gameObject.SetActive(false);
    }

    private void Flip()
    {
        isFacingRight = !isFacingRight;
        Vector3 scale = transform.localScale;
        scale.x *= -1;
        transform.localScale = scale;
    }
}