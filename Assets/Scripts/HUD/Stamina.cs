using UnityEngine;
using UnityEngine.UI;

public class Stamina : MonoBehaviour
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
        if (stats == null || targetImage == null || BackgroundImage == null) return;

        if (animateChanges)
        {
            motion ??= new StatBarMotion(targetImage, BackgroundImage, true);
            motion.Refresh(stats.currentStamina, stats.maxStamina, continuous: true);
            return;
        }

        float ratio = stats.maxStamina > 0
            ? Mathf.Clamp01(stats.currentStamina / stats.maxStamina)
            : 0f;
        targetImage.transform.localScale = new Vector3(ratio, 1f, 1f);
        BackgroundImage.transform.localScale = new Vector3(1f - ratio, 1f, 1f);
    }
}
