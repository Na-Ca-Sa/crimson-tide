using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(BoxCollider2D))]
public class Bullets : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 30f;
    [SerializeField] private float timeDestroy = 0.5f;
    private const int Damage = 25;

    private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>(8);
    private BoxCollider2D bulletCollider;
    private ContactFilter2D hitFilter;

    private void Start()
    {
        bulletCollider = GetComponent<BoxCollider2D>();
        // Enemy body polygons are triggers on the Ignore Raycast layer.
        hitFilter.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
        hitFilter.useTriggers = true;
        Destroy(gameObject, timeDestroy);
    }

    private void Update()
    {
        Vector2 direction = -transform.up;
        float distance = moveSpeed * Time.deltaTime;
        Vector2 center = transform.TransformPoint(bulletCollider.offset);
        Vector2 size = Vector2.Scale(bulletCollider.size, transform.lossyScale);

        // Sweep the entire step, including static walls without a Rigidbody2D.
        Physics2D.BoxCast(center, size, transform.eulerAngles.z, direction, hitFilter, hits, distance);
        foreach (RaycastHit2D hit in hits)
        {
            Collider2D other = hit.collider;
            if (other.TryGetComponent(out EnemyHealth enemy))
            {
                enemy.TakeDamage(Damage, direction);
            }
            else if (!BlocksBullet(other))
            {
                continue;
            }

            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3)(direction * distance);
    }

    private static bool BlocksBullet(Collider2D other)
    {
        if (other.isTrigger)
            return other is TilemapCollider2D && other.name == "TM_Building";

        return !other.CompareTag("Player") && other.GetComponentInParent<Player>() == null &&
               other.GetComponentInParent<EnemyHealth>() == null;
    }
}
