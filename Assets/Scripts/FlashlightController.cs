using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public sealed class FlashlightController : MonoBehaviour
{
    [SerializeField] private Camera aimCamera;
    [SerializeField] private float angleOffset = 90f;

    [SerializeField] private SpriteMask flashlightMask;
    [SerializeField] private Light2D flashlight;

    private Camera cachedCamera;

    private void Awake()
    {
        cachedCamera = aimCamera != null ? aimCamera : Camera.main;
    }

    private void Update()
    {
        if(Keyboard.current.fKey.wasPressedThisFrame && flashlight.enabled==true && flashlightMask.enabled==true)
        {
            flashlight.enabled = false;
            flashlightMask.enabled = false;

        }
        else if (Keyboard.current.fKey.wasPressedThisFrame && flashlight.enabled == false && flashlightMask.enabled == false)
        {
            flashlight.enabled = true;
            flashlightMask.enabled = true;
        }
    }

    private void LateUpdate()
    {
        // Update/LateUpdate still run when Time.timeScale is 0.
        // Skip aiming so the flashlight keeps its last rotation while paused.
        if (Time.timeScale <= 0f)
            return;

        if (!TryGetMouseWorldPosition(out Vector3 mouseWorldPosition))
            return;

        Vector2 direction = (Vector2)(mouseWorldPosition - transform.position);
        if (direction.sqrMagnitude < 0.0001f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle + angleOffset);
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
