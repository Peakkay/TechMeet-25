using UnityEngine;

public class AcidProjectile : MonoBehaviour
{
    [Header("Movement Settings")]
    public float speed = 25f;
    public float groundDuration = 5f;

    [Header("Damage Settings")]
    public int damage = 1;
    public float knockbackForce = 10f;

    private Rigidbody2D rb;
    private Collider2D myCollider;
    private bool isPuddle = false;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        myCollider = GetComponent<Collider2D>();

        // 1. IGNORE BOSS & ENEMY
        string[] tagsToIgnore = { "Boss", "Enemy" };

        foreach (string tag in tagsToIgnore)
        {
            GameObject[] objects = GameObject.FindGameObjectsWithTag(tag);
            foreach (GameObject obj in objects)
            {
                Collider2D otherCollider = obj.GetComponent<Collider2D>();
                if (otherCollider != null)
                {
                    Physics2D.IgnoreCollision(myCollider, otherCollider);
                }
            }
        }

        // 2. FLY TOWARDS PLAYER
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            Vector2 direction = (player.transform.position - transform.position).normalized;
            rb.AddForce(direction * speed, ForceMode2D.Impulse);
        }
    }

    // ---------------------------------------------------------
    // PHASE 1: PROJECTILE (Solid Object)
    // ---------------------------------------------------------
    void OnCollisionEnter2D(Collision2D collision)
    {
        // If we are already a puddle, ignore physical collisions
        if (isPuddle) return;

        // A. HIT PLAYER DIRECTLY (While flying)
        if (collision.gameObject.CompareTag("Player"))
        {
            DealDamage(collision.gameObject);
            Destroy(gameObject); // Destroy the spit so it doesn't stick to them
            return;
        }

        // B. HIT GROUND (Become Puddle)
        if (collision.gameObject.CompareTag("Ground"))
        {
            BecomePuddle();
        }
        else
        {
            Destroy(gameObject); // Hit a wall or something else
        }
    }

    // ---------------------------------------------------------
    // PHASE 2: PUDDLE (Trigger Area)
    // ---------------------------------------------------------
    void OnTriggerEnter2D(Collider2D other)
    {
        // Only do this logic if we are actually a puddle
        if (isPuddle)
        {
            if (other.CompareTag("Player"))
            {
                // Deal damage, but DO NOT destroy the puddle.
                // The puddle stays on the ground until the timer runs out.
                DealDamage(other.gameObject);
            }
        }
    }

    void DealDamage(GameObject target)
    {
        // 1. Deal Health Damage
        Health targetHealth = target.GetComponent<Health>();
        if (targetHealth != null)
        {
            targetHealth.TakeDamage(damage);
        }

        // 2. Apply Knockback (Optional for puddle, but good for feedback)
        Rigidbody2D targetRb = target.GetComponent<Rigidbody2D>();
        if (targetRb != null)
        {
            Vector2 pushDirection = (target.transform.position - transform.position).normalized;

            // Force an upward knockback so they don't slide along the floor
            if (pushDirection.y < 0.2f) pushDirection.y = 0.5f;

            pushDirection = pushDirection.normalized;

            targetRb.linearVelocity = Vector2.zero;
            targetRb.AddForce(pushDirection * knockbackForce, ForceMode2D.Impulse);
        }
    }

    void BecomePuddle()
    {
        isPuddle = true;

        // 1. Stop Moving & Freeze Position
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.bodyType = RigidbodyType2D.Static; // Freezes it in place

        // 2. MAKE IT A TRIGGER
        // This allows the player to walk *through* it, but OnTriggerEnter2D will still detect them.
        if (myCollider != null)
        {
            myCollider.isTrigger = true;
        }

        // 3. Visuals: Reset Rotation & Flatten
        transform.rotation = Quaternion.identity;

        float currentSizeX = transform.localScale.x;
        float currentSizeY = transform.localScale.y;

        float targetYScale = 0.2f;
        float verticalCorrection = (currentSizeY - targetYScale) / 2f;

        transform.position -= new Vector3(0, verticalCorrection, 0);
        transform.localScale = new Vector3(currentSizeX, targetYScale, 1f);

        // 4. Destroy after time
        Destroy(gameObject, groundDuration);
    }
}