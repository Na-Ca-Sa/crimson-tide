using UnityEngine;
using UnityEngine.InputSystem;

public sealed class RotateTowardMouse : MonoBehaviour
{
    [SerializeField] private Camera aimCamera;
    [SerializeField] private float angleOffset = 90f;

    private Camera cachedCamera;
    private Rigidbody2D rb;
    private float targetAngle;
    private bool hasAimTarget;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        cachedCamera = aimCamera != null ? aimCamera : Camera.main;
    }

    // Sample the mouse in Update, then apply Rigidbody rotation in FixedUpdate.
    private void Update()
    {
        // Update still runs while paused, so explicitly stop sampling mouse aim.
        if (Time.timeScale <= 0f)
        {
            hasAimTarget = false;
            return;
        }

        if (!TryGetMouseWorldPosition(out Vector3 mouseWorldPosition))
        {
            hasAimTarget = false;
            return;
        }

        Vector2 lookDirection = (Vector2)(mouseWorldPosition - transform.position);
        if (lookDirection.sqrMagnitude < 0.0001f)
        {
            hasAimTarget = false;
            return;
        }

        targetAngle = Mathf.Atan2(lookDirection.y, lookDirection.x) * Mathf.Rad2Deg + angleOffset;
        hasAimTarget = true;
    }

    private void FixedUpdate()
    {
        if (rb != null && hasAimTarget)
            rb.MoveRotation(targetAngle);
    }

    // Objects without a Rigidbody2D can be rotated directly for visual aiming.
    private void LateUpdate()
    {
        if (rb == null && hasAimTarget)
            transform.rotation = Quaternion.Euler(0f, 0f, targetAngle);
    }

    private bool TryGetMouseWorldPosition(out Vector3 worldPosition)
    {
        worldPosition = default;

        if (Mouse.current == null)
            return false;

        // Retry Camera.main if no camera was available during Awake.
        if (cachedCamera == null)
            cachedCamera = aimCamera != null ? aimCamera : Camera.main;

        if (cachedCamera == null)
            return false;

        Vector2 mouseScreenPosition = Mouse.current.position.ReadValue();
        float depth = Vector3.Dot(
            transform.position - cachedCamera.transform.position,
            cachedCamera.transform.forward);

        if (depth <= 0f)
            return false;

        worldPosition = cachedCamera.ScreenToWorldPoint(
            new Vector3(mouseScreenPosition.x, mouseScreenPosition.y, depth));
        return true;
    }
}
