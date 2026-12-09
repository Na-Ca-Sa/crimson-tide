using UnityEngine;
using UnityEngine.Rendering.Universal;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField]int maxHealth = 200;
    int currentHealth;
    [SerializeField] private Animator anim;
    [SerializeField] LOS los;
    SpriteRenderer sr;
    Color c;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentHealth = maxHealth;
    }

    // Update is called once per frame
    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        c = sr.color;
    }

    void Update()
    {
        currentHealth -= 10;
        Debug.Log("Enemy Health: " + currentHealth);
        if (currentHealth <= 0)
        {
            anim.SetBool("Dead", true);
            los.enabled = false;
            GetComponent<Rigidbody2D>().simulated = false;
            Destroy(gameObject, 0.67f);
            
        }
    }
}

