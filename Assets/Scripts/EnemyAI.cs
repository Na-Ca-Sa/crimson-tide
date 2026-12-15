
using System.Collections;
using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private Animator anim;
    [SerializeField] private LOS detection;
    [SerializeField] private AttackRange attackRange;
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float attackDuration = 0.5f;
    [SerializeField, Min(0)] private int attackDamage = 10;
    [SerializeField] private EnemyAudio sounds = new EnemyAudio();

    private Rigidbody2D rb;
    private Vector2 direction;
    private float nextAttackTime;
    private bool isAttacking;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sounds.Initialize(gameObject);
    }

    void OnDisable() => sounds.Stop();

    void Update()
    {
        if (enemyHealth.currentHealth <= 0)
        {
            sounds.Stop();
            return;
        }
        if (enemyHealth.currentHealth < enemyHealth.health)
        {
            anim.SetTrigger("IsDamaged");
            enemyHealth.health = enemyHealth.currentHealth;
            Debug.Log("Enemy Damaged! Current Health: " + enemyHealth.currentHealth);
        }
        if (isAttacking)
        {
            direction = Vector2.zero;
            return;
        }

        direction = Vector2.zero;

        bool seesPlayer = false;
        if (detection.detected && detection.player != null)
        {
            Vector2 dir = (detection.player.transform.position - transform.position).normalized;
            float distance = Vector2.Distance(transform.position, detection.player.position);
            RaycastHit2D ray = Physics2D.Raycast(transform.position, dir, distance);

            if (ray.collider != null && ray.collider.CompareTag("Player"))
            {
                seesPlayer = true;
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);

                if (!attackRange.Attack)
                {
                    anim.SetBool("IsRun", true);
                    direction = dir;
                }
                else
                {
                    anim.SetBool("IsRun", false);

                    if (!isAttacking && Time.time >= nextAttackTime)
                    {
                        anim.SetBool("IsRun", false);
                        StartCoroutine(Attack(detection.player.GetComponentInParent<PlayerStats>()));
                    }

                
                }
            }
            else
            {
                anim.SetBool("IsRun", false);
            }
        }
        else
        {
            anim.SetBool("IsRun", false);
        }
        sounds.UpdateState(seesPlayer, direction != Vector2.zero, loopAlert: false);
    }

    IEnumerator Attack(PlayerStats target)
    {
        Debug.Log(gameObject.name + " PLAY ATTACK");

        isAttacking = true;
        nextAttackTime = Time.time + attackCooldown;
        
        anim.SetBool("IsRun", false);
        anim.Play("Attack");

        float halfDuration = attackDuration * 0.5f;
        yield return new WaitForSeconds(halfDuration);

        if (isActiveAndEnabled && enemyHealth.currentHealth > 0 && target != null && attackRange.Attack)
            target.TakeHit(attackDamage, transform.position);

        yield return new WaitForSeconds(halfDuration);

        anim.Play("Idle");

        isAttacking = false;
    }

    void FixedUpdate()
    {
        if (enemyHealth.currentHealth <= 0)
        {
            anim.SetTrigger("IsDead");
            enabled = false;
            return;
        }

        rb.MovePosition(rb.position + direction * moveSpeed * Time.fixedDeltaTime);
    }
}
