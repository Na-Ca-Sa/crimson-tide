using System.Collections;
using UnityEngine;

public class EnemyPop : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private Animator anim;
    [SerializeField] private LOS detection;
    [SerializeField] private AttackRange attackRange;
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private float attackDuration = 0.5f;
    [SerializeField] private Boom boom;

    private Rigidbody2D rb;
    private Vector2 direction;
    private bool isAttacking;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        enemyHealth.health = enemyHealth.maxHealth;
    }

    void Update()
    {
        if (isAttacking)
        {
            direction = Vector2.zero;
            return;
        }

        if (attackRange.Attack || enemyHealth.currentHealth <= 0)
        {
            StartCoroutine(Attack());
            return;
        }

        if (enemyHealth.currentHealth < enemyHealth.health)
        {
            anim.SetTrigger("IsDamaged");
            enemyHealth.health = enemyHealth.currentHealth;

            Debug.Log("Enemy Damaged! Current Health: "
                      + enemyHealth.currentHealth);
        }

        direction = Vector2.zero;

        if (detection.detected && detection.player != null)
        {
            Vector2 dir = (detection.player.transform.position
                           - transform.position).normalized;

            float distance = Vector2.Distance(
                transform.position, detection.player.position);

            RaycastHit2D ray = Physics2D.Raycast(
                transform.position, dir, distance);

            if (ray.collider != null && ray.collider.CompareTag("Player"))
            {
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

                transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);

                anim.SetBool("IsRun", true);
                direction = dir;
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
    }

    IEnumerator Attack()
    {
        isAttacking = true;
        direction = Vector2.zero;

        anim.SetBool("IsRun", false);
        anim.Play("Attack");
  
        yield return new WaitForSeconds(attackDuration);

    }

    public void ExplodeDamage()
    {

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