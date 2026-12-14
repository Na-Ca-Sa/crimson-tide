using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public sealed class FlashlightController : MonoBehaviour
{
    [SerializeField] private Camera aimCamera;
    [SerializeField] private float angleOffset = 90f;

    [SerializeField] private SpriteMask flashlightMask;
    [SerializeField] private Light2D flashlight;


    private void Update()
    {
        if (Keyboard.current.fKey.wasPressedThisFrame && flashlight.enabled == true && flashlightMask.enabled == true)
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

}

    