using UnityEngine;

public class Stone : MonoBehaviour
{
    [Header("Stats")]
    public int damage = 10;
    public float lifeTime = 5f; // The "set amount of time" before disappearing

    [Header("Collision Settings")]
    public string targetTag = "Player";
    public string obstacleTag = "Ground";

    private Collider2D myCollider;

    void Start()
    {
        myCollider = GetComponent<Collider2D>();

        // 1. Disappear after a set amount of time (Failsafe if it misses everything)
        Destroy(gameObject, lifeTime);

        // 2. (Optional) Ignore collisions with other Enemies/Boss so they don't hit themselves
        IgnoreEnemies();
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        // Case A: Hit the Player
        if (collision.gameObject.CompareTag(targetTag))
        {
            // Look for the Health script you provided
            Health playerHealth = collision.gameObject.GetComponent<Health>();

            if (playerHealth != null)
            {
                // Use the TakeDamage method from your Health script
                playerHealth.TakeDamage(damage);
            }

            // Destroy the stone immediately so it doesn't hit twice
            Destroy(gameObject);
        }
        // Case B: Hit a Wall or Ground
        else if (collision.gameObject.CompareTag(obstacleTag))
        {
            // Just break the stone
            Destroy(gameObject);
        }
    }

    void IgnoreEnemies()
    {
        // Defines the tags we want to ignore (so the stone doesn't hit the thrower)
        string[] tagsToIgnore = { "Enemy", "Boss" };

        foreach (string tag in tagsToIgnore)
        {
            // Finds all objects with the current tag
            GameObject[] objects = GameObject.FindGameObjectsWithTag(tag);

            foreach (GameObject obj in objects)
            {
                Collider2D objCol = obj.GetComponent<Collider2D>();
                if (objCol != null && myCollider != null)
                {
                    Physics2D.IgnoreCollision(myCollider, objCol);
                }
            }
        }
    }
}