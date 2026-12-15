using System.Collections;
using UnityEngine;

public class AxeDamage : MonoBehaviour
{
    [SerializeField] private Collider2D axeCollider;
    [SerializeField] private int damage = 36;
    [SerializeField] private float damageDelay = 0.2f;
    [SerializeField] private float damageDuration = 0.15f;

    private bool isAttacking;

    void Start()
    {
        axeCollider.enabled = false;
    }

    public void Attack()
    {
        Debug.Log("AXE ATTACK CALLED!");

        if (!isAttacking)
            StartCoroutine(AttackRoutine());
    }

    IEnumerator AttackRoutine()
    {
        Debug.Log("COROUTINE START");

        isAttacking = true;

        yield return new WaitForSeconds(damageDelay);

        axeCollider.enabled = true;
        Debug.Log("COLLIDER ON");

        yield return new WaitForSeconds(damageDuration);

        axeCollider.enabled = false;
        isAttacking = false;

        Debug.Log("COLLIDER OFF");
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!isAttacking || !axeCollider.enabled)
            return;

        if (collision.CompareTag("Enemy"))
        {
            EnemyHealth enemy = collision.GetComponent<EnemyHealth>();

            if (enemy != null)
            {
                enemy.TakeDamage(damage);
                Debug.Log("ENEMY HIT: " + damage);
            }
        }
    }
}