using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform player;

    [Header("Camera Movement")]
    [SerializeField] private float smoothTime = 0.2f;

    [Header("Mouse Look Ahead")]
    [SerializeField] private float mouseDeadZone = 2f;
    [SerializeField] private float mouseFollowStrength = 0.15f;
    [SerializeField] private float maxMouseOffset = 1.5f;

    private Camera cam;
    private Vector3 velocity;
    private float cameraZ;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        cameraZ = transform.position.z;
    }

    private void LateUpdate()
    {
        if (player == null)
            return;

        Vector3 targetPosition = player.position;

        if (Mouse.current != null)
        {
            Vector2 mousePos = Mouse.current.position.ReadValue();

            float depth = cam.WorldToScreenPoint(player.position).z;

            Vector3 mouseWorld = cam.ScreenToWorldPoint(
                new Vector3(mousePos.x, mousePos.y, depth)
            );

            Vector2 mouseDirection = (Vector2)(mouseWorld - player.position);

            float distance = mouseDirection.magnitude;

            // Only move the camera toward the mouse outside the dead zone.
            if (distance > mouseDeadZone)
            {
                float offsetDistance = Mathf.Min(
                    (distance - mouseDeadZone) * mouseFollowStrength,
                    maxMouseOffset
                );

                Vector2 mouseOffset = mouseDirection.normalized * offsetDistance;

                targetPosition += (Vector3)mouseOffset;
            }
        }

        // Keep the camera at its original Z position.
        targetPosition.z = cameraZ;

        // Smooth camera movement.
        transform.position = Vector3.SmoothDamp(
            transform.position,
            targetPosition,
            ref velocity,
            smoothTime
        );
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
