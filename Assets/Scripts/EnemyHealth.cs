using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public static EnemyHealth Instance;
    [SerializeField] public int maxHealth = 200;
    public int currentHealth;
    public int health;
    [SerializeField] private Animator anim;
    SpriteRenderer sr;
    Color c;
    private bool dead;
    private Knockback knockback;
    [SerializeField] public float deadTime = 1f;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentHealth = maxHealth;
        health = maxHealth;
    }

    // Update is called once per frame
    void Awake()
    {
        Instance = this;
        if (!TryGetComponent(out knockback))
            knockback = gameObject.AddComponent<Knockback>();

        sr = GetComponent<SpriteRenderer>();
        c = sr.color;
    }

    void Update()
    {
        if (currentHealth <= 0 && !dead)
        {
            dead = true;
            if (TryGetComponent<EnemyAI>(out _))
            {
                EnemyAudio.PlayDeathSound(SfxManager.GetClip("MonsDeath"), transform.position);
                EnemyAudio.PlayDeathSound(SfxManager.GetClip("BodyThud"), transform.position, 1f);
            }

            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;

            Destroy(rb);

            foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
            {
                Destroy(col);
            }

            Destroy(gameObject, deadTime);
        }
    }

    public void TakeDamage(int damage)
    {
        if (dead) return;

        currentHealth -= damage;

        Debug.Log("Enemy HP: " + currentHealth);
    }

    public void TakeDamage(int damage, Vector2 hitDirection)
    {
        if (dead || currentHealth <= 0) return;

        TakeDamage(damage);
        if (damage > 0 && currentHealth > 0)
            knockback.Push(hitDirection);
    }
}
