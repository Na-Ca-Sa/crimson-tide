using UnityEngine;
using UnityEngine.Rendering.Universal;

public class DayNightCycle : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public static bool isNight;
    public Light2D globalLight;
    public Gradient lightCol;
    public float DayTime = 2f;
    public AnimationCurve globalIntensity;
    float t;
    public Light2D playerLight;
    public Light2D flashLight;

    // Update is called once per frame
    void Update()
    {
        globalLight.color = lightCol.Evaluate(t);
        // Debug.Log("DayNightCycle is running");
        t = (t + Time.deltaTime / DayTime) % 1f;
        float g=globalIntensity.Evaluate(t);
        globalLight.intensity = g;
        isNight = g < 0.6f;
        playerLight.intensity = 2f + g;
        playerLight.shadowIntensity = 1f-g;
        flashLight.intensity = 2f + g;
        flashLight.shadowIntensity = 1f - g;
    }
}
