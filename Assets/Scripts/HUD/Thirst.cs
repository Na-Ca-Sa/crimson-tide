using UnityEngine;
using UnityEngine.UI;

public class Thirst : MonoBehaviour
{
    public Image targetImage;
    public Image BackgroundImage;
    [SerializeField] private bool animateChanges;
    private StatBarMotion motion;

    private void Update() => setScaleByRatio();

    private void OnDisable() => motion?.Reset();

    public void setScaleByRatio()
    {
        StatsManager stats = StatsManager.Instance;
        if (stats == null) return;

        if (animateChanges)
        {
            motion ??= new StatBarMotion(targetImage, BackgroundImage, true, pulseOnDecrease: false);
            motion.Refresh(stats.currentThirst, stats.maxThirst);
            return;
        }

        float ratio = Mathf.Clamp01((float)stats.currentThirst / stats.maxThirst);
        targetImage.transform.localScale = new Vector3(ratio, 1f, 1f);
        BackgroundImage.transform.localScale = new Vector3(1f - ratio, 1f, 1f);
    }
}
