using UnityEngine;

public class BoomerangProjectile : MonoBehaviour
{
    [Header("Settings")]
    public float speed = 10f;
    public float maxDistance = 15f;
    public int damage = 10;

    private Transform thrower;
    private Vector2 startPos;
    private bool isReturning = false;
    private Rigidbody2D rb;
    private Collider2D boomerangCollider;
    private Collider2D throwerCollider;

    // Called when enemy animation event triggers boomerang spawn
    public void Initialize(Transform enemyTransform, Vector2 direction)
    {
        thrower = enemyTransform;
        startPos = transform.position;

        // Get components
        rb = GetComponent<Rigidbody2D>();
        boomerangCollider = GetComponent<Collider2D>();

        if (thrower != null)
        {
            throwerCollider = thrower.GetComponent<Collider2D>();

            // Ignore collision with thrower while moving forward
            if (boomerangCollider != null && throwerCollider != null)
            {
                Physics2D.IgnoreCollision(boomerangCollider, throwerCollider, true);
            }
        }

        // Rotate sprite to match forward direction
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
    }

    void Update()
    {
        if (!isReturning)
        {
            MoveForward();
            CheckMaxDistance();
        }
        else
        {
            ReturnToSender();
        }
    }

    void MoveForward()
    {
        transform.Translate(Vector2.right * speed * Time.deltaTime);
    }

    void ReturnToSender()
    {
        if (thrower == null)
        {
            Destroy(gameObject);
            return;
        }

        // Move toward the thrower
        transform.position = Vector2.MoveTowards(
            transform.position,
            thrower.position,
            speed * Time.deltaTime
        );

        // Rotate to face thrower
        Vector2 dir = (Vector2)thrower.position - (Vector2)transform.position;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);

        // Check if caught
        if (Vector2.Distance(transform.position, thrower.position) < 0.4f)
        {
            Debug.Log("Boomerang caught by thrower!");
            Destroy(gameObject);
        }
    }

    void CheckMaxDistance()
    {
        if (Vector2.Distance(startPos, transform.position) >= maxDistance)
        {
            isReturning = true;

            // DISABLE COLLIDER while returning - prevents pushing the boss
            if (boomerangCollider != null)
            {
                boomerangCollider.enabled = false;
                Debug.Log("Boomerang returning - collider disabled");
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Ignore hitting thrower while moving forward
        if (collision.transform == thrower)
            return;

        if (!isReturning)
        {
            // Hit player or other obstacle
            if (collision.CompareTag("Player"))
            {
                Debug.Log("Boomerang hit player!");
                isReturning = true;

                // DISABLE COLLIDER immediately when returning
                if (boomerangCollider != null)
                {
                    boomerangCollider.enabled = false;
                }
            }
        }
    }
}