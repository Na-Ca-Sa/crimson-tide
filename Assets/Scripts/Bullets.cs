using UnityEngine;

public class Bullets : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 30f;
    [SerializeField] private float timeDestroy = 0.5f;
    private int damage = 25;
    private bool hasHit;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Destroy(gameObject, timeDestroy);
    }

    // Update is called once per frame
    void Update()
    {
        moveBullet();
    }
    void moveBullet()
    {
        transform.Translate(Vector2.down * moveSpeed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        EnemyHealth enemy = collision.GetComponentInParent<EnemyHealth>();
        if (!collision.isTrigger && enemy != null && !hasHit)
        {
            hasHit = true;
            enemy.TakeDamage(damage, -transform.up);
            Destroy(gameObject, 0);
        }
    }
}
    
