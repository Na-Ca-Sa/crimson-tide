using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEditor.PlayerSettings;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] public int maxHealth = 200;
    public int currentHealth;
    public int health;
    [SerializeField] private Animator anim;
    SpriteRenderer sr;
    Color c;
    private bool dead;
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
        sr = GetComponent<SpriteRenderer>();
        c = sr.color;
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        if (currentHealth <= 0 && !dead)
        {
            dead = true;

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
