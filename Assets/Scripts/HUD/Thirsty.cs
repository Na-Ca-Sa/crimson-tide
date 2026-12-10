using UnityEngine;
using UnityEngine.UI;

public class Thirsty : MonoBehaviour
{
    public Image targetImage;
    public Image BackgroundImage;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        setScaleByRatio();
    }

    public void setScaleByRatio()
    {
        // Debug.Log(StatsManager.Instance.currentHunger + " " + StatsManager.Instance.maxHunger);
        float ratio = Mathf.Clamp01((float)StatsManager.Instance.currentThirsty / (float)StatsManager.Instance.maxThirsty);
        targetImage.transform.localScale = new Vector3(ratio, 1f, 1f);
        BackgroundImage.transform.localScale = new Vector3(1f - ratio, 1f, 1f);
    }
}
