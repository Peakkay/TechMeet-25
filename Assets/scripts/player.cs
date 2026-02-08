using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerMovement2D : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float jumpForce = 12f;

    [Header("Dash Settings")]
    public float dashSpeed = 15f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 1f;

    [Header("Wall Climb Settings")]
    public Transform wallCheck;
    public float wallCheckRadius = 0.2f;
    public float climbSpeed = 5f;

    [Header("Animation Settings")]
    public Animator animator;
    public string idleAnimName = "Idle";
    public string runAnimName = "Run";
    public string jumpAnimName = "Jump";
    public string wallClimbAnimName = "WallClimb";

    [Header("Attack Animations")]
    public string attack1AnimName = "Attack1";
    public string attack2AnimName = "Attack2";

    [Header("Combat Settings")]
    public Transform attackPoint;
    public float attackRange = 0.5f;
    public int attackDamage = 20;
    public LayerMask enemyLayers;

    [Header("Combo Settings")]
    public float attackRate = 2f;
    public float comboWindow = 0.8f;
    private float nextAttackTime = 0f;
    private float lastAttackTime = 0f;
    private int comboStep = 0;

    [Header("Attack Timing (Sync)")]
    // Total length of the animation clip
    public float attack1Duration = 0.4f;
    public float attack2Duration = 0.5f;

    // How long to wait before damage happens
    public float attack1HitDelay = 0.2f;
    public float attack2HitDelay = 0.2f;

    [Header("Ground Detection")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.25f;
    public LayerMask groundLayer;

    // Components
    private Rigidbody2D rb;
    private Health myHealth; // Player's own health

    // States
    private bool isGrounded;
    private bool isTouchingWall;
    private string currentAnimState;

    // Action Flags
    private bool isDashing;
    private bool canDash = true;
    private bool isClimbing;
    public bool isStunned = false;
    private bool isAttacking = false;

    // Input control (added)
    [Header("Input")]
    [Tooltip("When false player input is ignored (used by pause/death UI).")]
    public bool inputEnabled = true;

    private Vector3 originalScale;
    private float attackFinishTime = 0f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (animator == null) animator = GetComponent<Animator>();
        myHealth = GetComponent<Health>();
        originalScale = transform.localScale;
    }

    void Update()
    {
        // Respect global input lock
        if (!inputEnabled)
        {
            // Keep physics stable and ensure player doesn't keep moving
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            UpdateAnimationState(0f);
            return;
        }

        if (isStunned) return;
        if (isDashing) return;

        // --- COMBO TIMEOUT ---
        if (comboStep > 0 && Time.time - lastAttackTime > comboWindow)
        {
            ResetCombo();
        }

        // --- ATTACK INPUT ---
        if (Time.time >= nextAttackTime && !isClimbing)
        {
            if (Input.GetMouseButtonDown(0))
            {
                PerformComboAttack();
            }
        }

        // --- MOVEMENT INPUT ---
        float move = 0f;
        if (!isAttacking)
        {
            if (Input.GetKey(KeyCode.A)) move = -1f;
            if (Input.GetKey(KeyCode.D)) move = 1f;
        }

        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        isTouchingWall = Physics2D.OverlapCircle(wallCheck.position, wallCheckRadius, groundLayer);

        // --- FLIP LOGIC ---
        if (move > 0) transform.localScale = new Vector3(Mathf.Abs(originalScale.x), originalScale.y, originalScale.z);
        else if (move < 0) transform.localScale = new Vector3(-Mathf.Abs(originalScale.x), originalScale.y, originalScale.z);


        // --- WALL CLIMB ---
        if (isTouchingWall && !isGrounded && Input.GetKey(KeyCode.Space) && SceneManager.GetActiveScene().buildIndex == 3)
        {
            isClimbing = true;
            rb.gravityScale = 0f;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, climbSpeed);
            ChangeAnimationState(wallClimbAnimName);
            ResetCombo();
        }
        else
        {
            isClimbing = false;
            rb.gravityScale = 1f;

            if (isAttacking)
            {
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            }
            else
            {
                rb.linearVelocity = new Vector2(move * moveSpeed, rb.linearVelocity.y);
            }

            if (Input.GetKeyDown(KeyCode.Space) && isGrounded && !isAttacking)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            }

            if (Input.GetKeyDown(KeyCode.LeftShift) && canDash && !isAttacking)
            {
                StartCoroutine(Dash());
            }

            UpdateAnimationState(move);
        }

    }

    void PerformComboAttack()
    {
        isAttacking = true;
        lastAttackTime = Time.time;

        if (comboStep == 0)
        {
            // --- ATTACK 1 ---
            animator.Play(attack1AnimName);
            currentAnimState = attack1AnimName;

            StartCoroutine(PerformDamageWithDelay(attack1HitDelay));

            comboStep = 1;
            attackFinishTime = Time.time + attack1Duration;
        }
        else if (comboStep == 1)
        {
            // --- ATTACK 2 ---
            animator.Play(attack2AnimName);
            currentAnimState = attack2AnimName;

            StartCoroutine(PerformDamageWithDelay(attack2HitDelay));

            comboStep = 0;
            nextAttackTime = Time.time + 1f / attackRate;
            attackFinishTime = Time.time + attack2Duration;
        }
    }

    IEnumerator PerformDamageWithDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (!isStunned)
        {
            DealDamage();
        }
    }

    // *** THIS IS THE FIXED FUNCTION ***
    void DealDamage()
    {
        if (attackPoint == null) return;

        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(attackPoint.position, attackRange, enemyLayers);

        foreach (Collider2D enemy in hitEnemies)
        {
            // 1. Try to find the 'EnemyHealth' script (The one we made for the Golem)
            EnemyHealth eHealth = enemy.GetComponent<EnemyHealth>();
            if (eHealth != null)
            {
                eHealth.TakeDamage(attackDamage);
            }
            // 2. Fallback: Try to find 'Health' script (If you haven't updated some enemies yet)
            else
            {
                Health genericHealth = enemy.GetComponent<Health>();
                if (genericHealth != null)
                {
                    genericHealth.TakeDamage(attackDamage);
                }
            }
        }
    }

    void ResetCombo()
    {
        comboStep = 0;
    }

    private IEnumerator Dash()
    {
        if (SceneManager.GetActiveScene().buildIndex > 1)
        {
            canDash = false;
            isDashing = true;
            float originalGravity = rb.gravityScale;
            rb.gravityScale = 0f;
            float dashDirection = Mathf.Sign(transform.localScale.x);
            rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
            ChangeAnimationState(jumpAnimName);
            yield return new WaitForSeconds(dashDuration);
            rb.gravityScale = 1f;
            rb.linearVelocity = Vector2.zero;
            isDashing = false;
            yield return new WaitForSeconds(dashCooldown);
            canDash = true;
        }
    }

    public void StunPlayer(float duration)
    {
        StartCoroutine(StunRoutine(duration));
    }

    private IEnumerator StunRoutine(float duration)
    {
        isStunned = true;
        rb.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(duration);
        isStunned = false;
    }

    void UpdateAnimationState(float moveDirection)
    {
        if (isAttacking && Time.time >= attackFinishTime)
        {
            isAttacking = false;
        }

        if (isAttacking) return;
        if (isClimbing) return;

        if (!isGrounded)
        {
            ChangeAnimationState(jumpAnimName);
            return;
        }

        if (moveDirection != 0)
        {
            ChangeAnimationState(runAnimName);
            return;
        }

        ChangeAnimationState(idleAnimName);
    }

    void ChangeAnimationState(string newAnimation)
    {
        if (currentAnimState == newAnimation) return;
        animator.Play(newAnimation);
        currentAnimState = newAnimation;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null) { Gizmos.color = Color.red; Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius); }
        if (wallCheck != null) { Gizmos.color = Color.blue; Gizmos.DrawWireSphere(wallCheck.position, wallCheckRadius); }
        if (attackPoint != null) { Gizmos.color = Color.green; Gizmos.DrawWireSphere(attackPoint.position, attackRange); }
    }

    // Public API to enable/disable player input (used by GameUI)
    public void SetInputEnabled(bool enabled)
    {
        inputEnabled = enabled;

        if (!enabled)
        {
            // clear action states to avoid lingering attacks or dashes
            isAttacking = false;
            isDashing = false;
            canDash = true;
            isClimbing = false;
            comboStep = 0;
            nextAttackTime = 0f;
            attackFinishTime = 0f;

            // stop movement and reset animator
            if (rb != null) rb.linearVelocity = Vector2.zero;
            if (animator != null) animator.Play(idleAnimName);
        }
    }
}