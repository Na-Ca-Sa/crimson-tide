using UnityEngine;
using UnityEngine.UI;

internal sealed class StatBarMotion
{
    private const float Duration = 0.25f;
    private static readonly Color IncreaseColor = new Color(0.2f, 1f, 0.35f);
    private static readonly Color DecreaseColor = new Color(1f, 0.18f, 0.18f);

    private readonly Image fill;
    private readonly Image track;
    private readonly bool shrinkTrack;
    private readonly bool pulseOnDecrease;
    private readonly Color fillColor;
    private readonly Color trackColor;
    private Color pulseColor;
    private bool initialized;
    private float previousValue;
    private float displayedRatio;
    private float startRatio;
    private float targetRatio;
    private float transitionTime;
    private float pulseTime;

    public StatBarMotion(Image fill, Image track, bool shrinkTrack, bool pulseOnDecrease = true)
    {
        this.fill = fill;
        this.track = track;
        this.shrinkTrack = shrinkTrack;
        this.pulseOnDecrease = pulseOnDecrease;
        fillColor = fill.color;
        trackColor = track.color;
    }

    public void Refresh(float value, int maximum, bool continuous = false)
    {
        float ratio = maximum > 0 ? Mathf.Clamp01((float)value / maximum) : 0f;
        float now = Time.unscaledTime;
        if (!initialized)
        {
            initialized = true;
            previousValue = value;
            targetRatio = startRatio = displayedRatio = ratio;
            transitionTime = pulseTime = now - Duration;
        }

        if (targetRatio != ratio)
        {
            startRatio = displayedRatio;
            targetRatio = ratio;
            transitionTime = now;
        }

        if (previousValue != value)
        {
            pulseColor = value > previousValue ? IncreaseColor : DecreaseColor;
            pulseTime = value > previousValue || pulseOnDecrease ? now : now - Duration;
            previousValue = value;
        }

        // A continuously changing bar would restart the transition every frame.
        displayedRatio = continuous ? ratio : Mathf.SmoothStep(startRatio, targetRatio, (now - transitionTime) / Duration);
        SetWidth(fill, displayedRatio);
        if (shrinkTrack)
            SetWidth(track, 1f - displayedRatio);

        float pulse = 0.8f * Mathf.Clamp01(1f - (now - pulseTime) / Duration);
        fill.color = Color.Lerp(fillColor, pulseColor, pulse);
        track.color = Color.Lerp(trackColor, pulseColor, pulse);
    }

    public void Reset()
    {
        initialized = false;
        fill.color = fillColor;
        track.color = trackColor;
    }

    private static void SetWidth(Image image, float ratio)
    {
        Vector3 scale = image.rectTransform.localScale;
        scale.x = ratio;
        image.rectTransform.localScale = scale;
    }
}
