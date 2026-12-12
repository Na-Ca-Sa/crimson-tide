using System.Runtime.CompilerServices;
using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private Animator anim;
    [SerializeField] private LOS detection;
    [SerializeField] private AttackRange attackRange;
    Rigidbody2D rb;
    Vector2 direction;
 
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    // Update is called once per frame
    void Update()
    {
        direction = Vector2.zero;

        if (detection.detected && detection.player != null)
        {
            Vector2 dir = (detection.player.transform.position - transform.position).normalized;
            float distance = Vector2.Distance(transform.position, detection.player.position);
            RaycastHit2D ray = Physics2D.Raycast(transform.position, dir, distance);
            
            if (ray.collider != null && ray.collider.CompareTag("Player"))
            {
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
                if (!attackRange.Attack)
                {
                    anim.SetBool("IsRun", true);
                    anim.SetBool("IsAttack", false);
                    direction = dir;
            
                }
                else
                {
                    anim.SetBool("IsRun", false);
                    anim.SetBool("IsAttack", true);
                }
            }
            else
            {
                anim.SetBool("IsRun", false);
                anim.SetBool("IsAttack", false);
            }
        }
        else
        {
            anim.SetBool("IsRun", false);
            anim.SetBool("IsAttack", false);
        }
    }
    void FixedUpdate()
    {
        rb.MovePosition(rb.position + direction * moveSpeed * Time.fixedDeltaTime);
        Debug.Log("RB Position: " + rb.position);

    }
}
