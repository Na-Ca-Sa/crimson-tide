using UnityEngine;

[System.Serializable]
public class EnemyMovement
{
    [SerializeField, Min(0f)] private float wanderRadius = 3f;
    [SerializeField, Range(0f, 1f)] private float wanderSpeedRatio = 0.4f;

    private Vector2 home;
    private Vector2 destination;
    private float nextWalk;
    private float walkDeadline;
    private bool walking;

    public void Initialize(Vector2 position)
    {
        home = position;
        Rest();
    }

    private void Rest()
    {
        walking = false;
        nextWalk = Time.time + Random.Range(0.6f, 1.8f);
    }

    public Vector2 GetDirection(Transform owner, Transform target, bool stop)
    {
        Vector2 position = owner.position;
        Vector2 offset;
        if (target != null)
        {
            walking = false;
            offset = (Vector2)target.position - position;
        }
        else
        {
            if (!walking)
            {
                if (Time.time < nextWalk) return Vector2.zero;
                destination = home + Random.insideUnitCircle * wanderRadius;
                walkDeadline = Time.time + 3f;
                walking = true;
            }

            offset = destination - position;
            // Pick another destination if a wall blocks this walk.
            if (offset.sqrMagnitude < 0.04f || Time.time >= walkDeadline)
            {
                Rest();
                return Vector2.zero;
            }
        }

        if (offset.sqrMagnitude > 0f)
            owner.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg - 90f);

        if (stop) return Vector2.zero;
        return offset.normalized * (target != null ? 1f : wanderSpeedRatio);
    }
}
