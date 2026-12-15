using UnityEngine;

public class Boom : MonoBehaviour
{
    private PlayerStats playerInRange;
    [SerializeField, Min(0)] private int damage = 20;

    public void Damage()
    {
        if (playerInRange != null)
            playerInRange.TakeHit(damage, transform.position);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = collision.GetComponentInParent<PlayerStats>();
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = null;
        }
    }
}
