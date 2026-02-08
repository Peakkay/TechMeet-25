using UnityEngine;
using System.Collections;

public class PatrolAndThrowEnemy : MonoBehaviour
{
    [Header("Components")]
    private Animator animator;
    private Rigidbody2D rb;

    [Header("Patrol Settings")]
    public Transform pointA;
    public Transform pointB;
    public float moveSpeed = 2f;
    private Transform currentTarget;

    [Header("Combat Settings")]
    public GameObject boomerangPrefab;
    public Transform throwPoint;
    public Transform player;
    public float throwCooldown = 3f;
    public float detectionRange = 10f;

    [Tooltip("How long the attack animation takes (in seconds)")]
    public float attackAnimationDuration = 1.0f;

    [Range(-1f, 1f)]
    public float viewAngleThreshold = 0.2f;

    private float cooldownTimer;
    private bool isFacingRight = true;
    private bool isAttacking = false;
    private GameObject currentBoomerang;

    void Start()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();

        if (animator == null)
        {
            Debug.LogError("Level2_boss: Animator component NOT found!");
            return;
        }

        currentTarget = pointA;
        if (player == null && GameObject.FindGameObjectWithTag("Player") != null)
            player = GameObject.FindGameObjectWithTag("Player").transform;

        Debug.Log("Level2_boss initialized. Animator found.");
    }

    void Update()
    {
        if (animator == null) return;

        if (isAttacking) return;

        Patrol();
        HandleCombat();
    }

    void Patrol()
    {
        if (pointA == null || pointB == null)
        {
            Debug.LogWarning("Level2_boss: Patrol points not assigned!");
            return;
        }

        Vector2 targetAtEnemyHeight = new Vector2(currentTarget.position.x, transform.position.y);
        float distance = Vector2.Distance(transform.position, targetAtEnemyHeight);

        bool isMoving = distance > 0.2f;

        if (isMoving)
        {
            transform.position = Vector2.MoveTowards(transform.position, currentTarget.position, moveSpeed * Time.deltaTime);
        }
        else
        {
            currentTarget = (currentTarget == pointA) ? pointB : pointA;
        }

        Vector2 directionToTarget = currentTarget.position - transform.position;
        if (Mathf.Abs(directionToTarget.x) > 0.1f)
        {
            if (directionToTarget.x > 0 && !isFacingRight) Flip();
            else if (directionToTarget.x < 0 && isFacingRight) Flip();
        }
    }

    void HandleCombat()
    {
        cooldownTimer -= Time.deltaTime;

        if (currentBoomerang != null) return;
        if (player == null) return;

        Vector2 dirToPlayer = player.position - transform.position;
        if (dirToPlayer.magnitude > detectionRange) return;

        Vector2 facingDir = isFacingRight ? Vector2.right : Vector2.left;
        float dotProduct = Vector2.Dot(facingDir, dirToPlayer.normalized);

        if (dotProduct > viewAngleThreshold && cooldownTimer <= 0)
        {
            Debug.Log("Level2_boss: Starting attack!");
            StartCoroutine(AttackSequence());
            cooldownTimer = throwCooldown;
        }
    }

    IEnumerator AttackSequence()
    {
        isAttacking = true;
        animator.SetTrigger("Attack");
        Debug.Log("Attack animation triggered");

        // Wait a bit for the throw to happen (adjust this timing)
        yield return new WaitForSeconds(0.4f);

        SpawnBoomerangFrame();

        // Wait for the rest of the animation to finish
        yield return new WaitForSeconds(attackAnimationDuration - 0.4f);

        isAttacking = false;
        Debug.Log("Attack finished");
    }

    public void SpawnBoomerangFrame()
    {
        if (player == null) return;

        Vector2 dirToPlayer = (player.position - transform.position).normalized;
        currentBoomerang = Instantiate(boomerangPrefab, throwPoint.position, Quaternion.identity);

        BoomerangProjectile script = currentBoomerang.GetComponent<BoomerangProjectile>();
        if (script != null)
        {
            script.Initialize(transform, dirToPlayer);
            Debug.Log("Boomerang spawned!");
        }
    }

    public void FinishAttack()
    {
        isAttacking = false;
        Debug.Log("Attack finished via Animation Event");
    }

    void Flip()
    {
        isFacingRight = !isFacingRight;
        Vector3 scale = transform.localScale;
        scale.x *= -1;
        transform.localScale = scale;
    }
}