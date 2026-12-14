using System.Collections;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] int maxHealth = 100;
    int currentHealth;
    bool isDead;
    [SerializeField] private Animator anim;
    [SerializeField] LOS los;
    SpriteRenderer sr;
    Color c;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        c = sr.color;
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        if (isDead) return;

        currentHealth -= damage;
        Debug.Log(name + " Health: " + currentHealth);

        if (currentHealth <= 0)
            Die();
        else
            StartCoroutine(Flash());
    }

    private IEnumerator Flash()
    {
        sr.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        sr.color = c;
    }

    private void Die()
    {
        isDead = true;
        sr.color = c;

        if (anim != null) anim.SetBool("Dead", true);
        if (los != null) los.enabled = false;
        if (TryGetComponent(out EnemyAI ai)) ai.enabled = false;
        if (TryGetComponent(out Rigidbody2D body)) body.simulated = false;

        Destroy(gameObject, 0.67f);
    }
}
