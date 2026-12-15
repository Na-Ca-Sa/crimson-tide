using UnityEngine;
using UnityEngine.Rendering.Universal;

public class DayNightCycle : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public static bool isNight;
    public Light2D globalLight;
    public Gradient lightCol;
    public float DayTime = 20f;
    public AnimationCurve globalIntensity;
    float t;
    public Light2D playerLight;
    [SerializeField] SpriteMask playerLightMask;
    public Light2D flashLight;

    // Update is called once per frame
    void Update()
    {
        globalLight.color = lightCol.Evaluate(t);
        t = (t + Time.deltaTime / DayTime) % 1f;
        float g = globalIntensity.Evaluate(t);
        // Existing scene curves run from 0.067 at night to 1 at midday.
        float daylight = Mathf.InverseLerp(0.067f, 1f, g);
        globalLight.intensity = Mathf.Lerp(0.04f, 0.5f, daylight);
        isNight = g < 0.6f;
        playerLight.intensity = 2f + g;
        playerLight.shadowIntensity = 1f - g;
        flashLight.intensity = 2f + g;
        flashLight.shadowIntensity = 1f - g;
        if (g > 0.6f)
        {
            playerLightMask.transform.localScale = new Vector3(50f, 50f, 50f);
        }
        else
        {
            playerLightMask.transform.localScale = new Vector3(3.67f, 3.67f, 3.67f);
        }
    }
}