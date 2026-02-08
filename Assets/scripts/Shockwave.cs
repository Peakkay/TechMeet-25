//Shockwave
using UnityEngine;

public class ShockwaveProjectile : MonoBehaviour
{
    public float speed = 8f;
    public float lifeTime = 2f;

    void Start()
    {
        // 1. Auto-destroy after 2 seconds so game doesn't lag
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        // 2. Move to the right relative to rotation
        transform.Translate(Vector2.right * speed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // 3. Ignore the Enemy who cast it
        if (collision.CompareTag("Enemy")) return;

        // 4. Hit Player Logic
        if (collision.CompareTag("Player"))
        {
            Debug.Log("PLAYER HIT BY SHOCKWAVE!");
            // collision.GetComponent<PlayerHealth>().TakeDamage(10);
            Destroy(gameObject); // Disappear on hit
        }
    }
}