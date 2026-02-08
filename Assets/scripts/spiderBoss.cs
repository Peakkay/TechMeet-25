using System.Collections;
using UnityEngine;

public class SpiderBoss : MonoBehaviour
{
    [Header("Settings")]
    public float moveSpeed = 5f;
    public float chargeSpeed = 8f;
    public float retreatHeight = 6f; // How high it flies up

    [Header("Prefabs")]
    public GameObject webPrefab;
    public GameObject minionPrefab;

    private Vector3 startPos;
    private Rigidbody2D rb;
    private Transform player;
    private Collider2D col;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        startPos = transform.position;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        StartCoroutine(BossLogic());
    }

    IEnumerator BossLogic()
    {
        while (true)
        {
            yield return new WaitForSeconds(1.5f); // Wait/Idle
            int roll = Random.Range(0, 3);

            if (roll == 0) yield return StartCoroutine(ChaseState());
            else if (roll == 1) yield return StartCoroutine(ShootState());
            else yield return StartCoroutine(RetreatState());
        }
    }

    IEnumerator ChaseState()
    {
        float duration = 2.5f;
        float t = 0;
        while (t < duration && player != null)
        {
            float dir = (player.position.x > transform.position.x) ? 1 : -1;
            rb.linearVelocity = new Vector2(dir * chargeSpeed, rb.linearVelocity.y);
            t += Time.deltaTime;
            yield return null;
        }
        rb.linearVelocity = Vector2.zero;
    }

    IEnumerator ShootState()
    {
        rb.linearVelocity = Vector2.zero;
        for (int i = 0; i < 3; i++)
        {
            Instantiate(webPrefab, transform.position, Quaternion.identity);
            yield return new WaitForSeconds(0.6f);
        }
    }

    IEnumerator RetreatState()
    {
        rb.bodyType = RigidbodyType2D.Kinematic; // Disable physics
        col.isTrigger = true; // Disable collisions
        Vector3 target = new Vector3(startPos.x, startPos.y + retreatHeight, 0);

        // Fly Up
        while (Vector3.Distance(transform.position, target) > 0.1f)
        {
            transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
            yield return null;
        }

        // Spawn & Wait
        Instantiate(minionPrefab, transform.position + Vector3.down, Quaternion.identity);
        yield return new WaitForSeconds(1.5f);

        // Fly Down
        while (Vector3.Distance(transform.position, startPos) > 0.1f)
        {
            transform.position = Vector3.MoveTowards(transform.position, startPos, moveSpeed * Time.deltaTime);
            yield return null;
        }

        rb.bodyType = RigidbodyType2D.Dynamic; // Reset physics
        col.isTrigger = false;
    }
}