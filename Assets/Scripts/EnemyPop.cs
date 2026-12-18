using UnityEngine;

public class EnemyPop : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private EnemyMovement movement = new EnemyMovement();
    [SerializeField] private Animator anim;
    [SerializeField] private LOS detection;
    [SerializeField] private AttackRange attackRange;
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private Boom boom;
    [SerializeField] private EnemyAudio sounds = new EnemyAudio();
    [SerializeField] private AudioClip explosion;
    private bool explosionPlayed;

    private Rigidbody2D rb;
    private Vector2 direction;
    private bool isAttacking;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sounds.Initialize(gameObject);
        movement.Initialize(rb.position);
        enemyHealth.health = enemyHealth.maxHealth;
    }

    void OnDisable() => sounds.Stop();

    void Update()
    {
        if (isAttacking) return;

        if (attackRange.Attack || enemyHealth.currentHealth <= 0)
        {
            sounds.Stop();
            isAttacking = true;
            direction = Vector2.zero;
            anim.ResetTrigger("IsDamaged");
            anim.SetBool("IsRun", false);
            anim.Play("Attack", 0, 0f);
            return;
        }

        bool damaged = enemyHealth.currentHealth < enemyHealth.health;
        detection.Track(transform.position, damaged);
        if (damaged)
        {
            anim.SetTrigger("IsDamaged");
            enemyHealth.health = enemyHealth.currentHealth;

            Debug.Log("Enemy Damaged! Current Health: "
                      + enemyHealth.currentHealth);
        }

        direction = movement.GetDirection(transform, detection.Target, false);
        anim.SetBool("IsRun", direction != Vector2.zero);
        sounds.UpdateState(detection.Target != null, direction != Vector2.zero, loopAlert: true);
    }

    public void PlayExplosionWarning(AudioClip warning)
    {
        if (!explosionPlayed && enemyHealth.currentHealth > 0)
            sounds.PlayWarning(warning);
    }

    public void ExplodeDamage()
    {
        if (explosionPlayed) return;
        explosionPlayed = true;
        EnemyAudio.PlayDeathSound(explosion, transform.position);
        rb.constraints = RigidbodyConstraints2D.FreezeAll;
        boom.Damage();
        enemyHealth.currentHealth = 0;
        enabled = false;
    }

    void FixedUpdate()
    {
        if (isAttacking) return;

        rb.MovePosition(
            rb.position + direction * moveSpeed * Time.fixedDeltaTime);
    }
}
