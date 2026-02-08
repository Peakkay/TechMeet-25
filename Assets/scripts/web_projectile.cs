using UnityEngine;

public class WebProjectile : MonoBehaviour
{
    public float speed = 12f;
    public float stunTime = 2f;

    private Vector2 direction;

    void Start()
    {
        // Find player and calculate direction once
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            direction = (player.transform.position - transform.position).normalized;
        }
        else
        {
            direction = Vector2.left; // Default if no player found
        }

        Destroy(gameObject, 5f); // Cleanup after 5 seconds
    }

    void Update()
    {
        transform.Translate(direction * speed * Time.deltaTime);
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            // Call the stun function we made in Step 1
            PlayerMovement2D playerScript = collision.GetComponent<PlayerMovement2D>();
            if (playerScript != null)
            {
                playerScript.StunPlayer(stunTime);
            }
            Destroy(gameObject); // Destroy web on impact
        }
        else if (collision.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            Destroy(gameObject); // Destroy if it hits a wall/floor
        }
    }
}