using UnityEngine;

public class AttackRange : MonoBehaviour
{
    public bool Attack;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            Attack = true;
        }

    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            Attack = false;
        }

    }
}
