using System.Collections.Generic;
using UnityEngine;

public class EnemyContactDamage : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Optional: Determine the center point for damage/knockback calculations. If empty, uses this object's transform.")]
    public Transform attackPoint;

    [Header("Combat Stats")]
    public int damage = 15;
    public float knockbackForce = 10f;
    public float stunDuration = 0f; // 0 = no stun

    [Header("Direction Settings")]
    [Tooltip("If true, damage restricts to specific angles (Front, and optionally Top).")]
    public bool frontOnly = true;

    [Tooltip("How strict the 'front' angle is. 1.0 = Exact center. 0.0 = 180 degree wide. -1.0 = 360 degrees.")]
    [Range(-1f, 1f)]
    public float frontAngleThreshold = 0.2f;

    [Tooltip("If true, the top side of the enemy will also deal damage.")]
    public bool includeTop = true;

    [Tooltip("How strict the 'top' angle is. Higher values mean a narrower cone above the enemy.")]
    [Range(-1f, 1f)]
    public float topAngleThreshold = 0.5f;

    [Header("Contact Cooldown")]
    [Tooltip("Minimum time between successive contact damage applications per target.")]
    public float contactCooldown = 1.0f;

    // Track last time we applied contact damage to each target (by InstanceID)
    private readonly Dictionary<int, float> _lastContactHitTime = new Dictionary<int, float>();

    // Changed from 'Enter' to 'Stay' so it checks every single frame
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player"))
            return;

        // Enforce per-target contact cooldown
        int id = collision.gameObject.GetInstanceID();
        float lastTime;
        if (_lastContactHitTime.TryGetValue(id, out lastTime))
        {
            if (Time.time - lastTime < contactCooldown)
            {
                return; // still within cooldown; skip
            }
        }

        // Determine the Origin point for calculations
        Vector3 originPosition = (attackPoint != null) ? attackPoint.position : transform.position;

        // --- DIRECTION CHECK ---
        if (frontOnly)
        {
            // 1. Get direction from Origin (AttackPoint) to Player center
            Vector2 dirToPlayer = (collision.transform.position - originPosition).normalized;

            // 2. Check Front (transform.right flips with local scale)
            bool hitFront = Vector2.Dot(transform.right, dirToPlayer) >= frontAngleThreshold;

            // 3. Check Top (if enabled)
            bool hitTop = false;
            if (includeTop)
            {
                hitTop = Vector2.Dot(transform.up, dirToPlayer) >= topAngleThreshold;
            }

            // 4. If neither angle matched, stop here (no damage)
            if (!hitFront && !hitTop)
                return;
        }

        // --- DAMAGE LOGIC ---
        Health playerHealth = collision.gameObject.GetComponent<Health>();
        PlayerMovement2D playerMove = collision.gameObject.GetComponent<PlayerMovement2D>();

        if (playerHealth != null)
        {
            // Try to apply damage (Health also has its own hit cooldown)
            bool didHit = playerHealth.TakeDamage(damage);

            if (didHit)
            {
                // Start contact cooldown now that damage was applied
                _lastContactHitTime[id] = Time.time;

                // Apply Knockback
                Rigidbody2D playerRb = collision.gameObject.GetComponent<Rigidbody2D>();
                if (playerRb != null)
                {
                    Vector2 knockbackDir = (collision.transform.position - originPosition).normalized;
                    playerRb.AddForce(knockbackDir * knockbackForce, ForceMode2D.Impulse);
                }

                // Apply Stun
                if (stunDuration > 0 && playerMove != null)
                {
                    playerMove.StunPlayer(stunDuration);
                }
            }
            else
            {
                // If Health rejected (e.g., player invincible due to its own cooldown),
                // we can optionally start our contact cooldown to avoid spamming checks.
                // Commented out by default; uncomment to enforce cooldown regardless.
                // _lastContactHitTime[id] = Time.time;
            }
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        // Optionally clear cooldown entry when player leaves contact (not required).
        if (collision.gameObject.CompareTag("Player"))
        {
            int id = collision.gameObject.GetInstanceID();
            _lastContactHitTime.Remove(id);
        }
    }
}