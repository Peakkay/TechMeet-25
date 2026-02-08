using UnityEngine;

public class MinionSpider : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 3f;
    public float jumpForce = 6f; // Power to jump over blocks

    [Header("Detection")]
    public float wallCheckDistance = 0.6f; // How far ahead to look for walls
    public LayerMask groundLayer;          // What counts as a "Wall/Ground"

    private Transform player;
    private Rigidbody2D rb;
    private bool isGrounded;

    // Small offset to cast the ray from the "feet" rather than the center
    private Vector2 rayOffset = new Vector2(0, -0.2f);

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        if (player == null) return;

        // 1. Calculate Direction
        float dirX = (player.position.x > transform.position.x) ? 1f : -1f;

        // 2. Move towards player
        rb.linearVelocity = new Vector2(dirX * moveSpeed, rb.linearVelocity.y);

        // 3. Face the player
        if (dirX > 0) transform.localScale = new Vector3(1, 1, 1);
        else transform.localScale = new Vector3(-1, 1, 1);

        // 4. Auto-Jump Logic
        CheckForObstacles(dirX);
    }

    void CheckForObstacles(float direction)
    {
        // Check if we are touching the ground (so we don't infinite jump in air)
        // We cast a small circle at the feet
        isGrounded = Physics2D.OverlapCircle(transform.position + (Vector3)rayOffset, 0.2f, groundLayer);

        if (isGrounded)
        {
            // Cast a Raycast forward to see if there is a wall
            Vector2 origin = transform.position;
            Vector2 dir = (direction > 0) ? Vector2.right : Vector2.left;

            // Debug drawing (Visible in Scene view)
            Debug.DrawRay(origin, dir * wallCheckDistance, Color.red);

            RaycastHit2D hit = Physics2D.Raycast(origin, dir, wallCheckDistance, groundLayer);

            // If we see a wall, JUMP!
            if (hit.collider != null)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            }
        }
    }
}