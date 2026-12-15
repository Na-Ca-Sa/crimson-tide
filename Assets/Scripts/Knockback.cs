using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public class Knockback : MonoBehaviour
{
    [SerializeField, Min(0f)] private float distance = 0.75f;
    [SerializeField, Min(0.01f)] private float duration = 0.15f;

    private Rigidbody2D body;
    private Vector2 velocity;
    private float remainingTime;
    private RigidbodyConstraints2D savedConstraints;
    private bool pushing;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    public void Push(Vector2 direction)
    {
        if (!isActiveAndEnabled || body == null || duration <= 0f) return;

        if (!pushing)
        {
            savedConstraints = body.constraints;
            body.constraints &= ~RigidbodyConstraints2D.FreezePosition;
            pushing = true;
        }

        velocity = direction.normalized * (distance / duration);
        remainingTime = duration;
    }

    // Apply the push after the enemy AI requests its normal movement.
    private void FixedUpdate()
    {
        if (!pushing || body == null) return;
        if (remainingTime <= 0f)
        {
            EndPush();
            return;
        }

        float step = Mathf.Min(Time.fixedDeltaTime, remainingTime);
        body.MovePosition(body.position + velocity * step);
        remainingTime -= step;
    }

    private void OnDisable()
    {
        EndPush();
    }

    private void EndPush()
    {
        if (pushing && body != null)
            body.constraints = savedConstraints;
        pushing = false;
    }
}
