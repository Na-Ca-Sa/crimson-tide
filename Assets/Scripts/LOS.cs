using UnityEngine;

public class LOS : MonoBehaviour
{
    [SerializeField, Min(0f)] private float sightMultiplier = 1.2f;
    [SerializeField, Min(0f)] private float pursuitSeconds = 2f;
    [SerializeField, Min(0f)] private float damagePursuitSeconds = 4f;

    public Transform Target { get; private set; }
    public bool Visible { get; private set; }

    private Transform nearbyPlayer;
    private float pursueUntil;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[1];
    private ContactFilter2D sightFilter;

    private void Awake()
    {
        if (TryGetComponent(out CircleCollider2D sensor))
            sensor.radius *= sightMultiplier;

        sightFilter.SetLayerMask(Physics2D.DefaultRaycastLayers);
        sightFilter.useTriggers = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            nearbyPlayer = other.transform;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.transform == nearbyPlayer)
            nearbyPlayer = null;
    }

    public void Track(Vector2 origin, bool damaged)
    {
        Visible = false;
        if (nearbyPlayer != null)
        {
            Vector2 offset = (Vector2)nearbyPlayer.position - origin;
            Visible = Physics2D.Raycast(origin, offset, sightFilter, hits, offset.magnitude) > 0
                && hits[0].collider.CompareTag("Player");
        }

        if (Visible)
        {
            Target = nearbyPlayer;
            pursueUntil = Time.time + pursuitSeconds;
        }
        else if (damaged)
        {
            if (Target == null)
                Target = GameObject.FindGameObjectWithTag("Player")?.transform;
            pursueUntil = Time.time + damagePursuitSeconds;
        }
        else if (Time.time >= pursueUntil || (Target != null && !Target.gameObject.activeInHierarchy))
        {
            Target = null;
        }
    }
}
