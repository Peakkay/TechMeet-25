using UnityEngine;
using System.Collections;

public class EnemyThrower2D : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public GameObject stonePrefab;
    public Transform throwPoint;

    [Header("Animation Settings")]
    public string idleAnim = "Idle";
    public string throwAnim = "Throw";

    private Animator animator;

    [Header("Stats")]
    public float throwForce = 7f;
    public float throwInterval = 1f;
    public float attackRange = 10f;
    public float throwDelay = 0.5f;

    private float timer;
    private bool isAttacking = false;

    void Start()
    {
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        if (player == null) return;

        // 1. If attacking, do nothing (locks rotation so they don't flip mid-throw)
        if (isAttacking) return;

        // 2. Face the player BEFORE checking distance/timers
        FacePlayer();

        float distance = Vector2.Distance(transform.position, player.position);

        if (distance > attackRange)
        {
            PlayAnimSafe(idleAnim);
            return;
        }

        timer += Time.deltaTime;

        if (timer >= throwInterval)
        {
            StartCoroutine(PerformThrow());
            timer = 0f;
        }
        else
        {
            PlayAnimSafe(idleAnim);
        }
    }

    // --- NEW METHOD FOR FLIPPING ---
    void FacePlayer()
    {
        // Determine which side the player is on (Left or Right)
        // If player.x > enemy.x, player is to the Right.

        Vector3 currentScale = transform.localScale;

        if (player.position.x > transform.position.x)
        {
            // Face Right: Ensure X scale is positive
            if (currentScale.x < 0)
            {
                transform.localScale = new Vector3(Mathf.Abs(currentScale.x), currentScale.y, currentScale.z);
            }
        }
        else
        {
            // Face Left: Ensure X scale is negative
            if (currentScale.x > 0)
            {
                transform.localScale = new Vector3(-Mathf.Abs(currentScale.x), currentScale.y, currentScale.z);
            }
        }
    }

    // --- LOGIC ---

    IEnumerator PerformThrow()
    {
        isAttacking = true;

        if (animator != null) animator.Play(throwAnim);

        yield return new WaitForSeconds(throwDelay);

        ThrowStone();

        yield return new WaitForSeconds(0.2f);

        isAttacking = false;

        if (animator != null) animator.Play(idleAnim);
    }

    public void ThrowStone()
    {
        if (player == null) return;

        // Calculate direction based on current positions
        Vector2 targetPos = player.position;
        Vector2 direction = (targetPos - (Vector2)throwPoint.position).normalized;

        GameObject stone = Instantiate(stonePrefab, throwPoint.position, Quaternion.identity);

        Rigidbody2D rb = stone.GetComponent<Rigidbody2D>();

        // Use linearVelocity for Unity 6, or .velocity for older versions
        rb.linearVelocity = direction * throwForce;
    }

    void PlayAnimSafe(string animName)
    {
        if (animator != null)
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            if (!stateInfo.IsName(animName))
            {
                animator.Play(animName);
            }
        }
    }
}