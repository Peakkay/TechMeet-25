//MiniBoss
using UnityEngine;

public class JumpingEnemy : MonoBehaviour
{
    [Header("Setup Fields - DRAG STUFF HERE")]
    public Transform pointA;
    public Transform pointB;
    public GameObject shockwavePrefab;
    public Transform groundCheckPoint;
    public Transform player;

    [Header("Settings")]
    public float moveSpeed = 3f;
    public float jumpForce = 8f;
    public float jumpCooldown = 3f;
    public float detectionRange = 10f;

    [Header("Animation Settings")]
    public Animator animator;

    // Internal State
    private Transform currentTarget;
    private float cooldownTimer;
    private bool isJumping = false;
    private bool isFacingRight = true;
    private Rigidbody2D rb;


    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (animator == null)
            animator = GetComponent<Animator>();
        currentTarget = pointA;

        // Auto-find player if not assigned
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void Update()
    {
        cooldownTimer -= Time.deltaTime;

        // If in air, do nothing (wait for landing)
        if (isJumping) return;

        Patrol();
        CheckForJump();
        UpdateAnimationState();
    }

    void Patrol()
    {
        if (pointA == null || pointB == null) return;

        // Move towards target (Height-Blind logic)
        Vector2 targetPos = new Vector2(currentTarget.position.x, transform.position.y);
        transform.position = Vector2.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);

        // Check if arrived (X-axis only)
        if (Mathf.Abs(transform.position.x - currentTarget.position.x) < 0.2f)
        {
            currentTarget = (currentTarget == pointA) ? pointB : pointA;
        }

        // Flip Sprite
        if (transform.position.x < currentTarget.position.x && !isFacingRight) Flip();
        else if (transform.position.x > currentTarget.position.x && isFacingRight) Flip();
    }

    void CheckForJump()
    {
        if (player == null || cooldownTimer > 0) return;

        float dist = Vector2.Distance(transform.position, player.position);

        // 1. Range Check
        if (dist > detectionRange) return;

        // 2. Direction Check (Is player in front?)
        Vector2 dirToPlayer = (player.position - transform.position).normalized;
        Vector2 facing = isFacingRight ? Vector2.right : Vector2.left;

        if (Vector2.Dot(facing, dirToPlayer) > 0.4f) // 0.4 means vaguely in front
        {
            DoJump();
        }
    }

    void DoJump()
    {
        isJumping = true;
        cooldownTimer = jumpCooldown;

        // Zero out Y velocity ensures consistent jump height
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0);
        rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);

        // Play jump animation
        if (animator != null)
            animator.SetBool("IsWalking", false);

        Debug.Log("JUMPING!");
    }

    // THIS IS WHERE THE MAGIC HAPPENS
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Only spawn if we were jumping AND we hit ground
        if (isJumping && collision.gameObject.CompareTag("Ground"))
        {
            Debug.Log("LANDED! Spawning Wave.");
            SpawnShockwave();
            isJumping = false; // Resume patrolling
        }
    }

    void SpawnShockwave()
    {
        if (shockwavePrefab == null || groundCheckPoint == null)
        {
            Debug.LogError("Missing Prefab or CheckPoint assignment!");
            return;
        }

        // Spawn left and right waves
        CreateWave(Vector2.right);
        CreateWave(Vector2.left);
    }

    void CreateWave(Vector2 direction)
    {
        GameObject wave = Instantiate(shockwavePrefab, groundCheckPoint.position, Quaternion.identity);

        // Rotate the wave sprite to face the correct way
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        wave.transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
    }

    void Flip()
    {
        isFacingRight = !isFacingRight;
        Vector3 scale = transform.localScale;
        scale.x *= -1;
        transform.localScale = scale;
    }

    void UpdateAnimationState()
    {
        if (animator == null) return;

        // Set walking state - true when not jumping, false when jumping
        animator.SetBool("IsWalking", !isJumping);
    }
}