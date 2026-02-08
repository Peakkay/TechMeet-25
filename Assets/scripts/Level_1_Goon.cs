using UnityEngine;

public class EnemyPatrolSimple : MonoBehaviour
{
    [Header("References")]
    public EnemyAttack combatScript;
    public Transform pointA;
    public Transform pointB;
    public Transform player;

    [Header("Movement Settings")]
    public float moveSpeed = 2f;
    public float attackRange = 1.0f;

    [Header("Combat Timing")]
    [Tooltip("Cooldown time between attacks (in seconds).")]
    public float attackCooldown = 1.5f;

    [Header("Animation")]
    public Animator anim;

    // Internal Variables
    private Rigidbody2D rb;
    private Transform currentTarget;
    private bool isFacingRight = true;
    private float lastAttackTime = -999f;
    private int currentAnimHash = 0;
    private bool isAttacking = false;

    private int runAnimHash = Animator.StringToHash("Run");
    private int idleAnimHash = Animator.StringToHash("Idle");
    private int attackAnimHash = Animator.StringToHash("Attack");

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        currentTarget = pointB;

        if (pointA != null) pointA.parent = null;
        if (pointB != null) pointB.parent = null;

        if (anim == null) anim = GetComponent<Animator>();
        if (combatScript == null) combatScript = GetComponent<EnemyAttack>();

        lastAttackTime = Time.time - attackCooldown;

        if (anim == null)
            Debug.LogError($"[{name}] Animator component not found!");
    }

    void Update()
    {
        if (player == null || anim == null) return;

        float distToPlayer = Vector2.Distance(transform.position, player.position);

        // PRIORITY 1: Check if player is in range and in front
        if (distToPlayer <= attackRange && IsPlayerInFront())
        {
            HandleAttackState();
        }
        // PRIORITY 2: Not in attack range - ALWAYS WALK
        else
        {
            isAttacking = false;
            MovePatrol();
        }
    }

    bool IsPlayerInFront()
    {
        float directionToPlayer = player.position.x - transform.position.x;

        if (isFacingRight && directionToPlayer > 0) return true;
        if (!isFacingRight && directionToPlayer < 0) return true;

        return false;
    }

    void HandleAttackState()
    {
        rb.linearVelocity = Vector2.zero;

        float timeSinceLastAttack = Time.time - lastAttackTime;

        if (timeSinceLastAttack >= attackCooldown)
        {
            // Ready to attack
            lastAttackTime = Time.time;
            isAttacking = true;
            PlayAnimation(attackAnimHash);

            if (combatScript != null)
            {
                combatScript.EnemyMelee();
            }
        }
        else
        {
            // On cooldown - stand idle and wait
            PlayAnimation(idleAnimHash);
        }
    }

    void MovePatrol()
    {
        // Only play walk animation if not attacking
        if (!isAttacking)
        {
            PlayAnimation(runAnimHash);
        }

        // Always move toward current target
        Vector2 direction = (currentTarget.position - transform.position).normalized;
        rb.linearVelocity = new Vector2(direction.x * moveSpeed, rb.linearVelocity.y);

        FaceTarget(currentTarget.position);

        // Check if reached target
        float distanceToTarget = Vector2.Distance(transform.position, currentTarget.position);
        if (distanceToTarget < 0.5f)
        {
            // Switch to the other patrol point
            SwitchTarget();
        }
    }

    void SwitchTarget()
    {
        currentTarget = (currentTarget == pointA) ? pointB : pointA;
    }

    void FaceTarget(Vector3 targetPos)
    {
        if (targetPos.x > transform.position.x && !isFacingRight) Flip();
        else if (targetPos.x < transform.position.x && isFacingRight) Flip();
    }

    void Flip()
    {
        isFacingRight = !isFacingRight;
        Vector3 scale = transform.localScale;
        scale.x *= -1;
        transform.localScale = scale;
    }

    void PlayAnimation(int animHash)
    {
        if (currentAnimHash == animHash) return;

        anim.SetTrigger(animHash);
        currentAnimHash = animHash;
    }
}