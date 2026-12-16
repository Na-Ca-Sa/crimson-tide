using UnityEngine;

public class Boom : MonoBehaviour
{
    [SerializeField, Min(0)] private int damage = 20;
    [SerializeField, Min(0f)] private float radius = 3.03f;

    private float WorldRadius => radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));

    public void Damage()
    {
        // EnemyHealth removes colliders on death, before the explosion frame.
        Vector2 center = transform.position;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, WorldRadius))
        {
            if (hit.isTrigger) continue;
            PlayerStats player = hit.GetComponentInParent<PlayerStats>();
            if (player == null) continue;

            player.TakeHit(damage, center);
            return; // Multiple colliders on the same player count as one hit.
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, WorldRadius);
    }
}
