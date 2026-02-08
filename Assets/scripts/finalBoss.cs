using UnityEngine;
using System.Collections;

public class BossController : MonoBehaviour
{
    // --- SETTINGS ---
    [Header("Movement Stats")]
    public float walkSpeed = 3f;
    public float rushSpeed = 15f;
    public float rushDuration = 1.0f;

    [Header("Combat Stats")]
    public float attackCooldown = 2.5f;
    public float stopDistance = 1.5f; // Stops walking if closer than this
    [Range(0.1f, 5f)] public float stunDuration = 1.0f; // Slider for stun time

    [Header("References")]
    public Transform player;
    public Transform firePoint;          // Drag the empty child object here!
    public GameObject normalAcidPrefab;  // Drag small orange square prefab
    public GameObject massiveAcidPrefab; // Drag big orange square prefab
    public Animator anim;                // Added Animator reference

    // --- STATE MACHINE ---
    public enum BossState { Walking, Idle, Attacking, Rushing }
    public BossState currentState = BossState.Idle;

    private Rigidbody2D rb;
    private Collider2D myCollider; // Reference to own collider
    private float nextAttackTime;

    // Track facing direction (Assuming Sprite faces Right by default)
    private bool isFacingRight = true;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        myCollider = GetComponent<Collider2D>();

        // Auto-find components
        if (anim == null) anim = GetComponent<Animator>();
        if (player == null && GameObject.FindGameObjectWithTag("Player"))
            player = GameObject.FindGameObjectWithTag("Player").transform;

        nextAttackTime = Time.time + 2f; // Initial delay
    }

    void Update()
    {
        if (player == null) return;

        // CRITICAL: If attacking or rushing, do not move/chase!
        if (currentState == BossState.Attacking || currentState == BossState.Rushing)
            return;

        // Check if it's time to attack
        if (Time.time >= nextAttackTime)
        {
            StartCoroutine(ChooseAttack());
        }
        else
        {
            // If not attacking, chase the player
            ChasePlayer();
        }
    }

    // --- LOGIC ---

    void ChasePlayer()
    {
        FlipTowardsPlayer();

        // Calculate distance to player
        float dist = Vector2.Distance(transform.position, player.position);

        if (dist > stopDistance)
        {
            // Move towards player
            float moveDir = Mathf.Sign(player.position.x - transform.position.x);
            rb.linearVelocity = new Vector2(moveDir * walkSpeed, rb.linearVelocity.y);

            // Play Walk Animation
            currentState = BossState.Walking;
            if (anim != null)
            {
                anim.SetBool("IsWalking", true);
            }
        }
        else
        {
            // Stop moving if close enough
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            currentState = BossState.Idle;

            // Stop walking animation
            if (anim != null)
            {
                anim.SetBool("IsWalking", false);
            }
        }
    }

    void FlipTowardsPlayer()
    {
        if (currentState == BossState.Rushing) return; // Don't turn while charging

        // Logic: Compare x positions to determine desired direction
        if (player.position.x > transform.position.x && !isFacingRight)
        {
            Flip();
        }
        else if (player.position.x < transform.position.x && isFacingRight)
        {
            Flip();
        }
    }

    void Flip()
    {
        // Toggle the state
        isFacingRight = !isFacingRight;

        // --- PHYSICAL FLIP (ROTATION) ---
        // Instead of scaling, we rotate 180 degrees around Y.
        // This ensures the FirePoint and "Forward" direction flip physically.
        transform.Rotate(0f, 180f, 0f);
    }

    // --- ATTACKS ---

    IEnumerator ChooseAttack()
    {
        currentState = BossState.Attacking;
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y); // Stop moving X only, keep Gravity

        // Stop walking animation
        if (anim != null)
        {
            anim.SetBool("IsWalking", false);
        }

        // Randomly choose 0, 1, or 2
        int rand = Random.Range(0, 3);

        switch (rand)
        {
            case 0: // Normal Spit
                yield return StartCoroutine(SpitAttack(normalAcidPrefab, 0.5f));
                break;
            case 1: // Massive Spit
                yield return StartCoroutine(SpitAttack(massiveAcidPrefab, 1.2f));
                break;
            case 2: // Rush
                yield return StartCoroutine(RushAttack());
                break;
        }

        // Reset Timer
        nextAttackTime = Time.time + attackCooldown;
        currentState = BossState.Idle; // Unlock state
    }

    IEnumerator SpitAttack(GameObject projectilePrefab, float delay)
    {
        // Visual Warning (Turn Magenta)
        Color originalColor = GetComponent<SpriteRenderer>().color;
        GetComponent<SpriteRenderer>().color = Color.magenta;

        // Play Spit Animation
        if (anim != null)
        {
            anim.SetTrigger("Spit");
        }

        yield return new WaitForSeconds(delay); // Wait for animation

        GetComponent<SpriteRenderer>().color = originalColor; // Reset Color

        // Determine spawn position (FirePoint or Center)
        Vector3 spawnPos = (firePoint != null) ? firePoint.position : transform.position;

        // --- FIX: USE ROTATION ---
        // We use firePoint.rotation (or transform.rotation) instead of Quaternion.identity.
        // This ensures the bullet faces the same way the boss is facing.
        Quaternion spawnRot = (firePoint != null) ? firePoint.rotation : transform.rotation;

        // Spawn Projectile
        GameObject acid = Instantiate(projectilePrefab, spawnPos, spawnRot);

        // Explicitly ignore collision with self
        Collider2D acidCollider = acid.GetComponent<Collider2D>();
        if (myCollider != null && acidCollider != null)
        {
            Physics2D.IgnoreCollision(myCollider, acidCollider);
        }

        yield return new WaitForSeconds(0.5f); // Recovery time
    }

    IEnumerator RushAttack()
    {
        currentState = BossState.Rushing;

        // 1. Turn Red (Warning) - Ensure NO jump happens here
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        GetComponent<SpriteRenderer>().color = Color.red;

        yield return new WaitForSeconds(0.5f);

        // 2. Lock direction based on where player is NOW
        float rushDir = Mathf.Sign(player.position.x - transform.position.x);

        // Ensure we are visually facing the rush direction before moving
        if (rushDir > 0 && !isFacingRight) Flip();
        else if (rushDir < 0 && isFacingRight) Flip();

        // 3. Charge Loop - Play Rush Animation
        if (anim != null)
        {
            anim.SetTrigger("Rush");
        }

        float timer = 0;
        while (timer < rushDuration)
        {
            rb.linearVelocity = new Vector2(rushDir * rushSpeed, rb.linearVelocity.y);
            timer += Time.deltaTime;
            yield return null;
        }

        // 4. Stop & Recover
        rb.linearVelocity = Vector2.zero;
        GetComponent<SpriteRenderer>().color = Color.green;

        // Play Stun Animation
        if (anim != null)
        {
            anim.SetTrigger("Stun");
        }

        yield return new WaitForSeconds(stunDuration);

        // Reset color to white
        GetComponent<SpriteRenderer>().color = Color.white;
    }
}