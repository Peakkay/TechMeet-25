using UnityEngine;
using System.Collections;

public class EnemyAttack : MonoBehaviour
{
    [Header("Setup")]
    public Transform attackPoint;
    public float attackRadius = 0.5f;
    public string targetTag = "Player";

    [Header("Combat Stats")]
    public int damage = 15;
    public float knockbackForce = 10f;
    public float stunDuration = 0.5f;

    [Header("Melee Cooldown")]
    [Tooltip("Minimum time between melee attacks.")]
    public float attackCooldown = 1.0f;

    [Header("Animation")]
    [Tooltip("Animator on this enemy.")]
    public Animator animator;

    [Tooltip("Trigger parameter name used to start the attack.")]
    public string attackTriggerName = "Attack";

    [Tooltip("Bool parameter name used to indicate walking/moving state.")]
    public string walkingBoolName = "IsWalking";

    [Tooltip("Approx attack animation duration in seconds (fallback if no animation event is used).")]
    public float attackAnimDuration = 0.6f;

    [Tooltip("Optional: prevent movement while attacking.")]
    public bool lockDuringAttack = true;

    // internals
    private float nextAttackAllowedTime = 0f;
    private bool isAttacking = false;
    private int _attackTriggerHash;
    private int _walkingBoolHash;
    private Coroutine attackCoroutine;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        _attackTriggerHash = Animator.StringToHash(attackTriggerName);
        _walkingBoolHash = Animator.StringToHash(walkingBoolName);

        // Basic validation logs to help diagnose
        if (animator == null)
        {
            Debug.LogWarning($"{name}: EnemyAttack has no Animator assigned or found. No animation will play.");
        }
        else if (animator.runtimeAnimatorController == null)
        {
            Debug.LogWarning($"{name}: Animator has no RuntimeAnimatorController. Assign a controller in the Inspector.");
        }
        else
        {
            // Log parameters present in controller to catch mismatches
            bool hasAttack = false, hasWalk = false;
            foreach (var p in animator.parameters)
            {
                if (p.type == AnimatorControllerParameterType.Trigger && p.name == attackTriggerName) hasAttack = true;
                if (p.type == AnimatorControllerParameterType.Bool && p.name == walkingBoolName) hasWalk = true;
            }
            if (!hasAttack)
                Debug.LogWarning($"{name}: Animator missing Trigger '{attackTriggerName}'. Update attackTriggerName or add parameter.");
            if (!hasWalk)
                Debug.LogWarning($"{name}: Animator missing Bool '{walkingBoolName}'. Update walkingBoolName or add parameter.");

            // Ensure base layer weight is non-zero
            if (animator.layerCount > 0 && Mathf.Approximately(animator.GetLayerWeight(0), 0f))
                animator.SetLayerWeight(0, 1f);
        }
    }

    // Call this from AI when you want to attempt a melee attack
    public void EnemyMelee()
    {
        // Hard gate: do nothing if still attacking or cooldown not elapsed
        if (isAttacking || Time.time < nextAttackAllowedTime)
        {
            Debug.Log($"{name}: Attack blocked. isAttacking={isAttacking}, cooldown active={Time.time < nextAttackAllowedTime}");
            return;
        }

        if (attackPoint == null)
            return;

        // Detect player in range
        Collider2D[] hitObjects = Physics2D.OverlapCircleAll(attackPoint.position, attackRadius);
        for (int i = 0; i < hitObjects.Length; i++)
        {
            var hit = hitObjects[i];
            if (!hit.CompareTag(targetTag)) continue;

            // Enter attack state
            isAttacking = true;
            nextAttackAllowedTime = Time.time + attackCooldown;

            // Fire attack animation
            if (animator != null)
            {
                animator.SetBool(_walkingBoolHash, false);
                animator.ResetTrigger(_attackTriggerHash);
                animator.SetTrigger(_attackTriggerHash);
                Debug.Log($"{name}: Attack triggered. Next attack allowed at {nextAttackAllowedTime:F2}");
            }
            else
            {
                Debug.LogWarning($"{name}: No Animator; skipping animation triggers.");
            }

            // Optionally lock movement
            if (lockDuringAttack)
            {
                // Example: disable a movement component
                // var move = GetComponent<EnemyMovement>();
                // if (move != null) move.enabled = false;
            }

            // Apply effects (damage/knockback) once per attack
            AttemptAttack(hit);

            // Cancel previous coroutine if somehow running
            if (attackCoroutine != null)
                StopCoroutine(attackCoroutine);

            // Start new window timer
            attackCoroutine = StartCoroutine(AttackWindowCoroutine());

            // Only attack one target
            return;
        }

        // If no valid target found in range, reset attacking state
        isAttacking = false;
    }

    private IEnumerator AttackWindowCoroutine()
    {
        // Wait for attack animation to complete
        yield return new WaitForSeconds(attackAnimDuration);
        ReturnToWalk();
    }

    // Optional: hook this via an Animation Event at the end of the attack clip
    public void OnAttackAnimationEnd()
    {
        Debug.Log($"{name}: Animation event called - ending attack");
        ReturnToWalk();
    }

    private void ReturnToWalk()
    {
        if (!isAttacking) return; // already returned

        isAttacking = false;

        if (animator != null)
        {
            animator.SetBool(_walkingBoolHash, true);
            Debug.Log($"{name}: Returned to walk. isAttacking is now FALSE.");
        }

        if (lockDuringAttack)
        {
            // Example: re-enable movement
            // var move = GetComponent<EnemyMovement>();
            // if (move != null) move.enabled = true;
        }
    }

    private void AttemptAttack(Collider2D hitTarget)
    {
        var playerHealth = hitTarget.GetComponent<Health>();
        bool wasDamaged = playerHealth != null && playerHealth.TakeDamage(damage);

        if (wasDamaged)
        {
            var playerRb = hitTarget.GetComponent<Rigidbody2D>();
            if (playerRb != null)
            {
                Vector2 knockbackDir = (hitTarget.transform.position - transform.position).normalized;
                knockbackDir.y = 0.2f;
                playerRb.AddForce(knockbackDir * knockbackForce, ForceMode2D.Impulse);
            }

            var playerMove = hitTarget.GetComponent<PlayerMovement2D>();
            if (playerMove != null && stunDuration > 0)
            {
                playerMove.StunPlayer(stunDuration);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
    }
}