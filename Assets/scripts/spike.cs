using UnityEngine;

public class SpikeDamage : MonoBehaviour
{
    [Header("Spike Stats")]
    public int damage = 1; // How much health to take
    public float knockbackForce = 10f; // How hard to throw the player back

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Check if we hit the player
        if (collision.gameObject.CompareTag("Player"))
        {
            // 1. Deal Damage
            Health playerHealth = collision.gameObject.GetComponent<Health>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage);
            }

            // 2. Apply Knockback
            // We push the player away so they don't stand on the spike taking infinite damage
            Rigidbody2D playerRb = collision.gameObject.GetComponent<Rigidbody2D>();
            if (playerRb != null)
            {
                // Calculate direction: From Spike Center -> to Player Center
                Vector2 pushDirection = (collision.transform.position - transform.position).normalized;

                // Hack: Always ensure we push them UP a little bit, 
                // otherwise hitting the side might slide them into the spike further.
                if (pushDirection.y < 0.2f)
                {
                    pushDirection.y = 0.5f;
                }

                pushDirection = pushDirection.normalized;

                // Stop previous movement for a consistent knockback
                playerRb.linearVelocity = Vector2.zero;
                playerRb.AddForce(pushDirection * knockbackForce, ForceMode2D.Impulse);
            }
        }
    }
}