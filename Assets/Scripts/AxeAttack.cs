using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AxeAttack : MonoBehaviour
{
    [SerializeField] private Collider2D axeCollider;
    [SerializeField] private int damage = 36;
    [SerializeField] private float damageDelay = 0.2f;
    [SerializeField] private float damageDuration = 0.15f;

    private bool isAttacking;
    private readonly HashSet<EnemyHealth> damagedEnemies = new HashSet<EnemyHealth>();

    void Awake()
    {
        if (axeCollider != null)
            axeCollider.enabled = false;
    }

    public void Attack()
    {
        if (!isAttacking)
            StartCoroutine(AttackRoutine());
    }

    IEnumerator AttackRoutine()
    {
        isAttacking = true;
        damagedEnemies.Clear();

        yield return new WaitForSeconds(damageDelay);

        if (axeCollider != null)
        {
            axeCollider.enabled = true;
        }
        else
        {
            // The player faces local down. Check the area in front of the axe.
            Vector2 center = transform.position - transform.up;
            foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, new Vector2(2f, 2f), transform.eulerAngles.z, Physics2D.AllLayers))
            {
                if (!hit.isTrigger)
                    DamageEnemy(hit);
            }
        }

        yield return new WaitForSeconds(damageDuration);

        if (axeCollider != null)
            axeCollider.enabled = false;
        isAttacking = false;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (isAttacking && axeCollider != null && axeCollider.enabled && axeCollider.IsTouching(collision))
            DamageEnemy(collision);
    }

    private void DamageEnemy(Collider2D hit)
    {
        EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
        if (hit.isTrigger || enemy == null || !damagedEnemies.Add(enemy))
            return;

        Vector2 direction = enemy.transform.position - transform.position;
        Vector2 forward = -transform.up;
        enemy.TakeDamage(damage, direction.sqrMagnitude > 0f ? direction : forward);
    }
}
