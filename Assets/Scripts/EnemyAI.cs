
using System.Collections;
using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private EnemyMovement movement = new EnemyMovement();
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
        movement.Initialize(rb.position);
    }

    void OnDisable() => sounds.Stop();

    void Update()
    {
        if (enemyHealth.currentHealth <= 0)
        {
            sounds.Stop();
            return;
        }
        bool damaged = enemyHealth.currentHealth < enemyHealth.health;
        detection.Track(transform.position, damaged);
        if (damaged)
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

        bool canAttack = detection.Visible && attackRange.Attack;
        direction = movement.GetDirection(transform, detection.Target, canAttack);
        anim.SetBool("IsRun", direction != Vector2.zero);
        sounds.UpdateState(detection.Target != null, direction != Vector2.zero, loopAlert: false);

        if (canAttack && Time.time >= nextAttackTime)
            StartCoroutine(Attack(detection.Target.GetComponentInParent<PlayerStats>()));
    }

    IEnumerator Attack(PlayerStats target)
    {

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
